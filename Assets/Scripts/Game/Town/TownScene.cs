using System.Collections.Generic;
using DG.Tweening;
using ThirtyDays.Core;
using ThirtyDays.Presentation;
using UnityEngine;

namespace ThirtyDays.Town
{
    /// <summary>
    /// The town seen while the map is open, as world objects in front of the shop: sky, hills, ground, a building for
    /// each vendor and some decoration. TownMapView shows and hides it and puts the vendor buttons on top.
    /// Put real art into the picture fields; it is fitted to the same space.
    /// </summary>
    public class TownScene : MonoBehaviour
    {
        [SerializeField] private Camera view;
        [SerializeField] private AnimationConfig config;
        [Tooltip("Holds every part. It is hidden until the map is open.")]
        [SerializeField] private GameObject parts;

        [Header("Pieces")]
        [SerializeField] private StallPart sky;
        [SerializeField] private StallPart hills;
        [SerializeField] private StallPart ground;
        [SerializeField] private StallPart fountain;
        [SerializeField] private StallPart leftTree;
        [SerializeField] private StallPart rightTree;

        [Header("Pictures")]
        [SerializeField] private Sprite skyArt;
        [SerializeField] private Sprite hillsArt;
        [SerializeField] private Sprite groundArt;
        [SerializeField] private Sprite fountainArt;
        [SerializeField] private Sprite treeArt;

        [Header("Buildings")]
        [SerializeField] private Transform houses;
        [SerializeField] private TownHouse houseTemplate;
        [Tooltip("The part of the screen the vendors' map positions are measured in, from 0 to 1. The buttons use the same.")]
        [SerializeField] private Vector2 areaMin = new Vector2(0.06f, 0.1f);
        [SerializeField] private Vector2 areaMax = new Vector2(0.94f, 0.74f);
        [Tooltip("How far above its button a building's middle is, as a part of the screen height.")]
        [SerializeField] private float buildingLift = 0.145f;

        private readonly List<TownHouse> built = new List<TownHouse>();
        private IReadOnlyList<VendorDefinition> shown;
        private float shownAspect;
        private Tween fade;

        private void Awake()
        {
            houseTemplate.gameObject.SetActive(false);
            parts.SetActive(false);
        }

        private void LateUpdate()
        {
            // The window can change shape while the map is open.
            if (shown != null && !Mathf.Approximately(view.aspect, shownAspect))
                Arrange(shown);
        }

        public void Show(IReadOnlyList<VendorDefinition> vendors, bool instant)
        {
            if (shown != null)
            {
                Arrange(vendors);
                return;
            }

            shown = vendors;
            parts.SetActive(true);
            Arrange(vendors);
            Fade(1f, instant, from: 0f);
        }

        public void Hide(bool instant)
        {
            bool wasShown = shown != null;
            shown = null;
            if (!parts.activeSelf)
                return;

            if (instant || !wasShown)
            {
                fade?.Kill();
                SetAlpha(1f);
                parts.SetActive(false);
            }
            else
            {
                Fade(0f, false, from: 1f);
            }
        }

        private void Arrange(IReadOnlyList<VendorDefinition> vendors)
        {
            shown = vendors;
            shownAspect = view.aspect;

            // The wide pieces reach across the screen, whatever its shape.
            float width = view.orthographicSize * 2f * shownAspect;
            sky.Size = new Vector2(width, sky.Size.y);
            hills.Size = new Vector2(width, hills.Size.y);
            ground.Size = new Vector2(width, ground.Size.y);

            sky.Show(skyArt, Color.white);
            hills.Show(hillsArt, Color.white);
            ground.Show(groundArt, Color.white);
            fountain.Show(fountainArt, Color.white);
            leftTree.Show(treeArt, Color.white);
            rightTree.Show(treeArt, Color.white);

            for (int i = 0; i < vendors.Count; i++)
            {
                if (i == built.Count)
                    built.Add(Instantiate(houseTemplate, houses));

                TownHouse house = built[i];
                house.gameObject.name = vendors[i].id;
                house.gameObject.SetActive(true);
                Vector2 at = areaMin + Vector2.Scale(areaMax - areaMin, vendors[i].mapPosition);
                at.y += buildingLift;
                Vector3 world = view.ViewportToWorldPoint(new Vector3(at.x, at.y, -view.transform.position.z));
                house.transform.position = new Vector3(world.x, world.y, 0f);
                house.Show(vendors[i]);
            }
        }

        private void Fade(float to, bool instant, float from)
        {
            fade?.Kill();
            if (instant || config == null || !AnimationSettings.Allows(MotionKind.Ui))
            {
                SetAlpha(1f);
                parts.SetActive(to > 0f);
                return;
            }

            float alpha = from;
            SetAlpha(alpha);
            fade = DOTween.To(() => alpha, value => SetAlpha(alpha = value), to, config.panelDuration)
                .SetUpdate(true)
                .SetLink(gameObject)
                .OnComplete(() =>
                {
                    if (to <= 0f)
                    {
                        parts.SetActive(false);
                        SetAlpha(1f);
                    }
                });
        }

        private void SetAlpha(float alpha)
        {
            foreach (SpriteRenderer each in parts.GetComponentsInChildren<SpriteRenderer>(true))
            {
                Color colour = each.color;
                colour.a = alpha;
                each.color = colour;
            }
        }
    }
}
