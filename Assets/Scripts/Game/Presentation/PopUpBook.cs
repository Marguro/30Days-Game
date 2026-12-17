using System;
using System.Collections.Generic;
using DG.Tweening;
using ThirtyDays.Flow;
using TMPro;
using UnityEngine;

namespace ThirtyDays.Presentation
{
    /// <summary>One place that can fold like a page of a pop-up book.</summary>
    [Serializable]
    public class PopUpSet
    {
        [Tooltip("Things that fold as one piece each, with everything under them.")]
        public Transform[] pieces = Array.Empty<Transform>();
        [Tooltip("Each active child of these is a piece, including ones made during play, such as customers.")]
        public Transform[] groups = Array.Empty<Transform>();
        [Tooltip("The sorting layer the paper page behind this place is drawn on.")]
        public string sortingLayer = "Default";
    }

    /// <summary>
    /// Changes place, between the shop, the town and a town shop, like a pop-up book: the things in the old place fold flat on their own bottom edge, front ones
    /// first, then the things of the new place stand up, back ones first. The UI fades out meanwhile. Callers say
    /// only where they are going: <c>book.EnterStall(() => stall.Open(vendor))</c>. With the switch off the change
    /// happens at once. It only moves pictures and puts each back exactly where it was.
    /// </summary>
    [DefaultExecutionOrder(1000)] // after the scripts that move characters, so a walking one still folds
    public class PopUpBook : MonoBehaviour
    {
        [SerializeField] private GameManager game;
        [SerializeField] private AnimationConfig config;
        [SerializeField] private VfxPlayer vfx;
        [SerializeField] private Camera view;
        [Tooltip("All the UI, faded out while the scene folds.")]
        [SerializeField] private CanvasGroup ui;
        [Tooltip("The paper seen behind the folded pieces.")]
        [SerializeField] private SpriteRenderer page;
        [SerializeField] private UiTheme theme;
        [SerializeField] private PopUpSet shop;
        [SerializeField] private PopUpSet town;
        [SerializeField] private PopUpSet stall;

        private class Piece
        {
            public Transform transform;
            public float hinge;
            public int order;
            // Where its owner wants it, and where the fold last put it.
            public Vector3 restPosition, restScale, writtenPosition, writtenScale;
        }

        private readonly List<Piece> pieces = new List<Piece>();
        private Action pending;
        private Action whenDone;
        private float length;
        private PopUpSet arriving;
        private bool standing;
        private float time;

        // A hitch, such as a new place loading its letters, must not make the things jump into place.
        private const float LongestStep = 1f / 30f;

        /// <summary>The scene is folding: ignore keys until it has settled.</summary>
        public bool IsTurning { get; private set; }

        /// <summary>The place is being swapped, so windows should open and close without their own animation.</summary>
        public bool IsSwapping { get; private set; }

        private void Awake() => page.gameObject.SetActive(false);

        private void OnEnable()
        {
            game.StateChanged += OnStateChanged;
            game.SessionChanged += Cancel;
            AnimationSettings.Changed += OnSettingsChanged;
        }

        private void OnDisable()
        {
            game.StateChanged -= OnStateChanged;
            game.SessionChanged -= Cancel;
            AnimationSettings.Changed -= OnSettingsChanged;
            Cancel();
        }

        public void EnterTown(Action change) => Play(change, shop, town);

        public void LeaveTown(Action change) => Play(change, town, shop);

        public void EnterStall(Action change) => Play(change, town, stall);

        public void LeaveStall(Action change) => Play(change, stall, town);

        private void Play(Action change, PopUpSet from, PopUpSet to)
        {
            if (IsSwapping)
            {
                change();
                return;
            }

            if (IsTurning)
                Finish();

            if (config == null || !isActiveAndEnabled || !AnimationSettings.Allows(MotionKind.Pages))
            {
                change();
                return;
            }

            IsTurning = true;
            pending = change;
            arriving = to;
            standing = false;
            ui.blocksRaycasts = false;
            Gather(from);
            ShowPage(from.sortingLayer);
            Run(config.popFoldSeconds, Swap);
        }

        // Folding and standing are the same clock; each piece starts a little after the one before.
        private void Run(float seconds, Action done)
        {
            length = seconds + config.popStagger * Mathf.Max(0, pieces.Count - 1);
            time = 0f;
            whenDone = done;
            Pose();
        }

        private void LateUpdate()
        {
            if (!IsTurning || whenDone == null)
                return;

            // Unscaled: the fold runs while the game is paused.
            time = Mathf.Min(length, time + Mathf.Min(Time.unscaledDeltaTime, LongestStep));
            Pose();
            if (time >= length)
            {
                Action done = whenDone;
                whenDone = null;
                done();
            }
        }

        private void Pose()
        {
            float fade = Mathf.Max(0.01f, config.popUiFadeSeconds);
            // Out as the old place starts to fold, back in as the new one finishes standing.
            ui.alpha = standing
                ? Mathf.Clamp01((time - (length - fade)) / fade)
                : 1f - Mathf.Clamp01(time / fade);

            float seconds = standing ? config.popStandSeconds : config.popFoldSeconds;
            for (int i = 0; i < pieces.Count; i++)
            {
                float part = Mathf.Clamp01((time - i * config.popStagger) / seconds);
                float upright = standing
                    ? DOVirtual.EasedValue(0f, 1f, part, config.popStandEase)
                    : 1f - DOVirtual.EasedValue(0f, 1f, part, config.popFoldEase);
                Apply(pieces[i], upright);
            }
        }

        private void Apply(Piece piece, float upright)
        {
            Transform t = piece.transform;
            if (t == null)
                return;

            // Someone else moved it since the last frame, such as a walking customer: that is its new resting place.
            if (t.position != piece.writtenPosition)
                piece.restPosition = t.position;
            if (t.localScale != piece.writtenScale)
                piece.restScale = t.localScale;

            Vector3 position = piece.restPosition;
            position.y = piece.hinge + (position.y - piece.hinge) * upright;
            Vector3 scale = piece.restScale;
            scale.x *= 1f + config.popWidthSqueeze * (1f - Mathf.Clamp01(upright));
            scale.y *= Mathf.Max(0.001f, upright);

            t.position = position;
            t.localScale = scale;
            piece.writtenPosition = t.position;
            piece.writtenScale = t.localScale;
        }

        // Collects what is there now, front first for folding; Stand reverses it.
        private void Gather(PopUpSet set)
        {
            pieces.Clear();
            foreach (Transform each in set.pieces)
                Add(each);

            foreach (Transform group in set.groups)
            {
                foreach (Transform child in group)
                    Add(child);
            }

            pieces.Sort((a, b) => b.order.CompareTo(a.order));
        }

        private void Add(Transform t)
        {
            if (t == null || !t.gameObject.activeInHierarchy)
                return;

            var bounds = new Bounds();
            int order = 0;
            bool any = false;
            foreach (Renderer each in t.GetComponentsInChildren<Renderer>())
            {
                if (each.TryGetComponent(out TMP_Text text))
                {
                    if (string.IsNullOrEmpty(text.text))
                        continue;

                    text.ForceMeshUpdate();
                }

                if (each.bounds.size.y <= 0f)
                    continue;

                if (!any)
                    bounds = each.bounds;
                else
                    bounds.Encapsulate(each.bounds);

                order = any ? Mathf.Max(order, each.sortingOrder) : each.sortingOrder;
                any = true;
            }

            if (!any)
                return;

            pieces.Add(new Piece
            {
                transform = t,
                hinge = bounds.min.y,
                order = order,
                restPosition = t.position,
                restScale = t.localScale,
                writtenPosition = t.position,
                writtenScale = t.localScale
            });
        }

        private void Swap()
        {
            Restore();

            Action change = pending;
            pending = null;
            Change(change);

            // The change may have left this screen, which cancels everything.
            if (!IsTurning)
                return;

            standing = true;
            Gather(arriving);
            pieces.Reverse();
            ShowPage(arriving.sortingLayer);
            Run(config.popStandSeconds, Land);
        }

        private void Change(Action change)
        {
            if (change == null)
                return;

            IsSwapping = true;
            try
            {
                change();
            }
            finally
            {
                IsSwapping = false;
            }
        }

        private void Land()
        {
            if (vfx != null && view != null)
                vfx.PlayAtScreen(config.popEffect, new Vector2(Screen.width * 0.5f, Screen.height * 0.45f), null);

            End();
        }

        /// <summary>Settles everything now, making the change if it has not been made yet.</summary>
        public void Finish()
        {
            Action change = pending;
            pending = null;
            End();
            Change(change);
        }

        // Another run or screen: whatever was waiting belongs to the one just left.
        private void Cancel()
        {
            pending = null;
            End();
        }

        private void OnStateChanged(GameState state) => Cancel();

        private void OnSettingsChanged()
        {
            if (IsTurning && !AnimationSettings.Allows(MotionKind.Pages))
                Finish();
        }

        private void End()
        {
            whenDone = null;
            Restore();
            IsTurning = false;

            if (ui != null)
            {
                ui.alpha = 1f;
                ui.blocksRaycasts = true;
            }

            if (page != null)
                page.gameObject.SetActive(false);
        }

        private void Restore()
        {
            foreach (Piece piece in pieces)
            {
                if (piece.transform == null)
                    continue;

                if (piece.transform.position == piece.writtenPosition)
                    piece.transform.position = piece.restPosition;
                if (piece.transform.localScale == piece.writtenScale)
                    piece.transform.localScale = piece.restScale;
            }

            pieces.Clear();
        }

        // Behind everything on that layer, so it covers the other place but nothing of this one.
        private void ShowPage(string sortingLayer)
        {
            UiStyle style = theme != null ? theme.Style(UiRole.Window) : null;
            if (style != null && style.sprite != null)
                page.sprite = style.sprite;

            page.sortingLayerName = sortingLayer;
            float height = view.orthographicSize * 2f;
            page.drawMode = SpriteDrawMode.Sliced;
            page.size = new Vector2(height * view.aspect, height);
            Vector3 centre = view.transform.position;
            page.transform.position = new Vector3(centre.x, centre.y, 0f);
            page.gameObject.SetActive(true);
        }
    }
}
