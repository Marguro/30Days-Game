using DG.Tweening;
using UnityEngine;

namespace ThirtyDays.Presentation
{
    /// <summary>
    /// Opens and closes a window: it fades, and its <see cref="moving"/> part zooms or slides into place. A closing
    /// window stops taking clicks at once and switches itself off when the fade ends. With animations off both are
    /// instant. Ask <see cref="IsShown"/>, not activeSelf, whether the window counts as open.
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public class PanelTransition : MonoBehaviour
    {
        [SerializeField] private AnimationConfig config;
        [Tooltip("The part that zooms or slides. Empty only fades.")]
        [SerializeField] private RectTransform moving;
        [Tooltip("On: slides up into place. Off: zooms.")]
        [SerializeField] private bool slides;

        private CanvasGroup group;
        private Sequence sequence;
        private Vector2 restPosition;
        private bool prepared;

        public bool IsShown { get; private set; }

        public void Show(bool show, bool instant = false)
        {
            Prepare();

            if (show)
            {
                if (IsShown && gameObject.activeSelf)
                    return;

                IsShown = true;
                gameObject.SetActive(true);
                group.blocksRaycasts = true;
                if (instant)
                    Stop();
                else
                    Enter();
                return;
            }

            bool wasShown = IsShown;
            IsShown = false;
            if (!gameObject.activeSelf)
                return;

            // Asked again while it is already fading out: let it finish.
            if (!wasShown && !instant && sequence != null && sequence.IsActive())
                return;

            group.blocksRaycasts = false;
            if (!wasShown || instant || !Animates)
            {
                Stop();
                gameObject.SetActive(false);
            }
            else
            {
                Leave();
            }
        }

        /// <summary>Plays the entrance again, for a window whose text has just changed.</summary>
        public void Replay()
        {
            if (IsShown && gameObject.activeInHierarchy)
                Enter();
        }

        private bool Animates => config != null && gameObject.activeInHierarchy && AnimationSettings.Allows(MotionKind.Ui);

        private void Prepare()
        {
            if (prepared)
                return;

            prepared = true;
            group = GetComponent<CanvasGroup>();
            if (moving != null)
                restPosition = moving.anchoredPosition;
        }

        private void OnDisable() => Stop();

        private void Enter()
        {
            Stop();
            if (!Animates)
                return;

            group.alpha = 0f;
            sequence = Start(config.panelDuration);
            sequence.Join(group.DOFade(1f, config.panelDuration));

            if (moving == null || !AnimationSettings.AllowsUiMovement)
                return;

            if (slides)
            {
                moving.anchoredPosition = restPosition + Vector2.down * config.slideDistance;
                sequence.Join(moving.DOAnchorPos(restPosition, config.panelDuration).SetEase(config.panelEase));
            }
            else
            {
                moving.localScale = Vector3.one * config.panelStartScale;
                sequence.Join(moving.DOScale(1f, config.panelDuration).SetEase(config.panelEase));
            }
        }

        private void Leave()
        {
            sequence?.Kill();
            float seconds = config.closeDuration;
            sequence = Start(seconds);
            sequence.Join(group.DOFade(0f, seconds));
            if (moving != null && AnimationSettings.AllowsUiMovement)
            {
                if (slides)
                    sequence.Join(moving.DOAnchorPos(restPosition + Vector2.down * config.slideDistance, seconds));
                else
                    sequence.Join(moving.DOScale(config.panelStartScale, seconds));
            }

            sequence.OnComplete(() => gameObject.SetActive(false));
        }

        // Its own clock, so windows move while the game is paused.
        private Sequence Start(float seconds) => DOTween.Sequence().SetUpdate(true).SetLink(gameObject);

        private void Stop()
        {
            sequence?.Kill();
            sequence = null;
            if (!prepared)
                return;

            group.alpha = 1f;
            if (moving != null)
            {
                moving.localScale = Vector3.one;
                moving.anchoredPosition = restPosition;
            }
        }
    }
}
