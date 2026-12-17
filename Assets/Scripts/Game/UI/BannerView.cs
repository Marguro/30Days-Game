using ThirtyDays.Flow;
using ThirtyDays.Presentation;
using TMPro;
using UnityEngine;

namespace ThirtyDays.UI
{
    /// <summary>
    /// A wide ribbon that announces a new day, a new phase or a bigger shop, then leaves. It takes no clicks and
    /// nothing waits for it.
    /// </summary>
    public class BannerView : MonoBehaviour
    {
        [SerializeField] private GameManager game;
        [SerializeField] private PanelTransition ribbon;
        [SerializeField] private TMP_Text text;
        [SerializeField] private AnimationConfig config;

        private float timeLeft;

        private void Awake() => ribbon.Show(false, instant: true);

        private void OnEnable()
        {
            game.StateChanged += Clear;
            game.SessionChanged += Drop;
        }

        private void OnDisable()
        {
            game.StateChanged -= Clear;
            game.SessionChanged -= Drop;
        }

        public void Show(string announcement)
        {
            text.text = announcement;
            timeLeft = config.bannerSeconds;
            if (ribbon.IsShown)
                ribbon.Replay();
            else
                ribbon.Show(true);
        }

        private void Update()
        {
            if (timeLeft <= 0f)
                return;

            timeLeft -= Time.unscaledDeltaTime;
            if (timeLeft <= 0f)
                ribbon.Show(false);
        }

        private void Clear(GameState state) => Drop();

        private void Drop()
        {
            timeLeft = 0f;
            ribbon.Show(false, instant: true);
        }
    }
}
