using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ThirtyDays.Presentation
{
    /// <summary>
    /// Makes a button grow a little under the pointer, sink when pressed and sparkle when clicked. It only looks:
    /// the Button still does the work. A disabled button stays still.
    /// </summary>
    [RequireComponent(typeof(Button))]
    public class ButtonFeel : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler,
        IPointerUpHandler, IPointerClickHandler
    {
        [SerializeField] private AnimationConfig config;
        [SerializeField] private VfxPlayer vfx;

        private Button button;
        private Vector3 restScale;
        private Tween tween;
        private bool hovered, held, pressedWhileUsable;

        private void Awake()
        {
            button = GetComponent<Button>();
            restScale = transform.localScale;
        }

        private void OnEnable() => AnimationSettings.Changed += Rest;

        private void OnDisable()
        {
            AnimationSettings.Changed -= Rest;
            hovered = held = false;
            Rest();
        }

        public void OnPointerEnter(PointerEventData data)
        {
            hovered = true;
            Animate();
        }

        public void OnPointerExit(PointerEventData data)
        {
            hovered = false;
            Animate();
        }

        public void OnPointerDown(PointerEventData data)
        {
            if (data.button != PointerEventData.InputButton.Left)
                return;

            held = true;
            pressedWhileUsable = button.IsInteractable();
            Animate();
        }

        public void OnPointerUp(PointerEventData data)
        {
            held = false;
            Animate();
        }

        // The button has done its work by now and may have switched itself off, so ask how it was when pressed.
        public void OnPointerClick(PointerEventData data)
        {
            if (vfx != null && config != null && pressedWhileUsable && data.button == PointerEventData.InputButton.Left)
                vfx.PlayAtScreen(config.buttonClickEffect, data.position, data.pressEventCamera);
        }

        private void Animate()
        {
            tween?.Kill();
            if (config == null || !isActiveAndEnabled || !AnimationSettings.AllowsUiMovement || !button.IsInteractable())
            {
                transform.localScale = restScale;
                return;
            }

            float scale = held ? config.buttonPressScale : hovered ? config.buttonHoverScale : 1f;
            tween = transform.DOScale(restScale * scale, config.buttonDuration)
                .SetEase(config.buttonEase)
                .SetUpdate(true)
                .SetLink(gameObject);
        }

        private void Rest()
        {
            tween?.Kill();
            tween = null;
            transform.localScale = restScale;
        }
    }
}
