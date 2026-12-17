using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ThirtyDays.Presentation
{
    /// <summary>
    /// Sends a copy of an item's picture or emoji on an arc from one place to another, above the UI. It only looks:
    /// the item has already moved in the game. Lives on the effects layer.
    /// </summary>
    public class ItemFlyer : MonoBehaviour
    {
        [SerializeField] private AnimationConfig config;
        [SerializeField] private VfxPlayer vfx;

        // More than this at once would only be noise.
        private const int Most = 8;

        private readonly List<GameObject> flying = new List<GameObject>();

        /// <summary>Items on their way now.</summary>
        public int Count => flying.Count;

        private void OnEnable() => AnimationSettings.Changed += Clear;

        private void OnDisable()
        {
            AnimationSettings.Changed -= Clear;
            Clear();
        }

        /// <param name="look">The picture to copy: an Image with a sprite, or a text with an emoji.</param>
        public void Fly(Graphic look, RectTransform from, RectTransform to)
        {
            if (config == null || !isActiveAndEnabled || look == null || flying.Count >= Most
                || !AnimationSettings.AllowsUiMovement)
                return;

            var item = Copy(look);
            var rect = (RectTransform)item.transform;
            Vector3 start = Middle(from), end = Middle(to);
            Vector3 bend = (start + end) / 2f + transform.TransformVector(Vector3.up * config.flyArc);
            rect.position = start;
            flying.Add(item);

            float part = 0f;
            DOTween.To(() => part, value =>
                {
                    part = value;
                    float left = 1f - value;
                    rect.position = left * left * start + 2f * left * value * bend + value * value * end;
                    rect.localScale = Vector3.one * Mathf.Lerp(1.15f, 0.7f, value);
                }, 1f, config.flySeconds)
                .SetEase(Ease.InOutSine)
                .SetUpdate(true)
                .SetTarget(item)
                .SetLink(item)
                .OnComplete(() =>
                {
                    flying.Remove(item);
                    Destroy(item);
                    Pop.On(to, config);
                    if (vfx != null && to != null)
                        vfx.Play(config.buttonClickEffect, to);
                });
        }

        private static Vector3 Middle(RectTransform rect) => rect.TransformPoint(rect.rect.center);

        private GameObject Copy(Graphic look)
        {
            var item = new GameObject("Item", typeof(RectTransform));
            item.layer = gameObject.layer;
            var rect = (RectTransform)item.transform;
            rect.SetParent(transform, false);
            rect.sizeDelta = new Vector2(80f, 80f);

            if (look is Image image)
            {
                var picture = item.AddComponent<Image>();
                picture.sprite = image.sprite;
                picture.preserveAspect = true;
                picture.raycastTarget = false;
            }
            else
            {
                var source = (TMP_Text)look;
                var text = item.AddComponent<TextMeshProUGUI>();
                text.font = source.font;
                text.text = source.text;
                text.color = source.color;
                text.fontSize = 64f;
                text.alignment = TextAlignmentOptions.Center;
                text.raycastTarget = false;
            }

            return item;
        }

        private void Clear()
        {
            foreach (GameObject item in flying)
            {
                if (item == null)
                    continue;

                DOTween.Kill(item);
                Destroy(item);
            }

            flying.Clear();
        }
    }
}
