using System;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;

namespace ThirtyDays.Presentation
{
    /// <summary>
    /// Brings the rows of a list in one after another. It changes only see-through amount and size, so the list's
    /// layout is left alone. Put it on the object that holds the rows.
    /// </summary>
    public class RowEntrance : MonoBehaviour
    {
        [SerializeField] private AnimationConfig config;

        private readonly List<CanvasGroup> rows = new List<CanvasGroup>();
        private Func<bool> wait;
        private float time;
        private bool playing;

        /// <summary>Hides the rows now and brings them in, once <paramref name="holdWhile"/> is no longer true.</summary>
        public void Play(Func<bool> holdWhile = null)
        {
            Finish();
            if (config == null || !isActiveAndEnabled || !AnimationSettings.Allows(MotionKind.Ui))
                return;

            foreach (Transform child in transform)
            {
                if (!child.gameObject.activeSelf)
                    continue;

                if (!child.TryGetComponent(out CanvasGroup group))
                    group = child.gameObject.AddComponent<CanvasGroup>();

                rows.Add(group);
            }

            wait = holdWhile;
            time = 0f;
            playing = rows.Count > 0;
            Pose();
        }

        private void Update()
        {
            if (!playing || wait != null && wait())
                return;

            time += Mathf.Min(Time.unscaledDeltaTime, 1f / 30f);
            Pose();
            if (time >= config.rowSeconds + config.rowStagger * (rows.Count - 1))
                Finish();
        }

        private void OnDisable() => Finish();

        private void Pose()
        {
            bool move = AnimationSettings.AllowsUiMovement;
            for (int i = 0; i < rows.Count; i++)
            {
                if (rows[i] == null)
                    continue;

                float part = DOVirtual.EasedValue(0f, 1f, Mathf.Clamp01((time - i * config.rowStagger) / config.rowSeconds), Ease.OutCubic);
                rows[i].alpha = part;
                rows[i].transform.localScale = Vector3.one * (move ? Mathf.Lerp(config.rowStartScale, 1f, part) : 1f);
            }
        }

        private void Finish()
        {
            foreach (CanvasGroup row in rows)
            {
                if (row == null)
                    continue;

                row.alpha = 1f;
                row.transform.localScale = Vector3.one;
            }

            rows.Clear();
            playing = false;
        }
    }
}
