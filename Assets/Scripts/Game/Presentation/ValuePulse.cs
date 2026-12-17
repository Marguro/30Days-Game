using System;
using DG.Tweening;
using TMPro;
using UnityEngine;

namespace ThirtyDays.Presentation
{
    /// <summary>
    /// A number that shows how it changed: it counts to the new value, swells, turns green or red for a moment and
    /// lets a "+5" or "-5" drift away. The view still decides what the text says, through a format function.
    /// </summary>
    [RequireComponent(typeof(TMP_Text))]
    public class ValuePulse : MonoBehaviour
    {
        [SerializeField] private AnimationConfig config;
        [Tooltip("A small text under this one for the change. Optional.")]
        [SerializeField] private TMP_Text delta;

        private TMP_Text text;
        private Func<int, string> format;
        private Sequence sequence;
        private Color restColour;
        private Vector2 deltaRest;
        private int target;
        private float shown;
        private bool known;

        private void Awake()
        {
            Prepare();
            if (delta != null)
                delta.gameObject.SetActive(false);
        }

        private void Prepare()
        {
            if (text != null)
                return;

            text = GetComponent<TMP_Text>();
            if (delta != null)
                deltaRest = delta.rectTransform.anchoredPosition;
        }

        private void OnDisable() => Settle();

        /// <summary>The next value is a new start, such as a loaded save: show it without any effect.</summary>
        public void Forget()
        {
            Settle();
            known = false;
        }

        public void Show(int value, Func<int, string> formatter)
        {
            Prepare();
            format = formatter;

            bool animate = known && config != null && isActiveAndEnabled && AnimationSettings.Allows(MotionKind.Ui);
            int change = value - target;

            if (known && change == 0)
            {
                text.text = format(Mathf.RoundToInt(shown));
                return;
            }

            float from = shown;
            Settle();
            target = value;
            known = true;

            if (!animate)
            {
                shown = value;
                text.text = format(value);
                return;
            }

            shown = from;
            text.text = format(Mathf.RoundToInt(shown));
            Animate(change);
        }

        private void Animate(int change)
        {
            Color flash = change > 0 ? config.gainColor : config.lossColor;
            restColour = text.color;
            text.color = flash;

            sequence = DOTween.Sequence().SetUpdate(true).SetLink(gameObject);
            sequence.Join(DOTween.To(() => shown, value =>
            {
                shown = value;
                text.text = format(Mathf.RoundToInt(value));
            }, target, config.countSeconds).SetEase(Ease.OutCubic));
            sequence.Join(DOTween.To(() => 0f, t => text.color = Color.Lerp(flash, restColour, t), 1f, config.countSeconds)
                .SetEase(Ease.InQuad));

            bool move = AnimationSettings.AllowsUiMovement;
            if (move)
                sequence.Join(transform.DOPunchScale(Vector3.one * config.pulseScale, config.countSeconds, 1, 0.3f));

            if (delta == null)
                return;

            delta.gameObject.SetActive(true);
            delta.text = change > 0 ? $"+{change}" : change.ToString();
            delta.color = flash;
            delta.rectTransform.anchoredPosition = deltaRest;
            float linger = config.countSeconds * 2f;
            sequence.Join(DOTween.To(() => 1f, a => delta.alpha = a, 0f, linger).SetEase(Ease.InQuad));
            if (move)
                sequence.Join(delta.rectTransform.DOAnchorPos(deltaRest + Vector2.down * 30f, linger));
            sequence.OnComplete(Settle);
        }

        private void Settle()
        {
            if (text == null)
                return;

            bool running = sequence != null;
            sequence?.Kill();
            sequence = null;
            transform.localScale = Vector3.one;
            if (delta != null)
            {
                delta.gameObject.SetActive(false);
                delta.rectTransform.anchoredPosition = deltaRest;
            }

            if (!running)
                return;

            text.color = restColour;
            shown = target;
            if (format != null)
                text.text = format(target);
        }
    }
}
