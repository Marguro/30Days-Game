using ThirtyDays.Flow;
using ThirtyDays.Presentation;
using TMPro;
using UnityEngine;

namespace ThirtyDays.UI
{
    /// <summary>Short messages that go away by themselves. A new one replaces the old one.</summary>
    public class MessageView : MonoBehaviour
    {
        [SerializeField] private GameManager game;
        [SerializeField] private GameObject content;
        [SerializeField] private TMP_Text text;
        [SerializeField, Min(0.5f)] private float seconds = 2.4f;
        [Tooltip("Optional: how the message comes and goes.")]
        [SerializeField] private PanelTransition transition;

        private float timeLeft;

        private void Awake() => Hide(instant: true);

        private void OnEnable()
        {
            game.Message += Show;
            game.StateChanged += Clear;
        }

        private void OnDisable()
        {
            game.Message -= Show;
            game.StateChanged -= Clear;
        }

        // A message about the screen just left would cover the new one.
        private void Clear(GameState state)
        {
            timeLeft = 0f;
            Hide(instant: true);
        }

        private void Update()
        {
            if (timeLeft <= 0f)
                return;

            timeLeft -= Time.unscaledDeltaTime;
            if (timeLeft <= 0f)
                Hide(instant: false);
        }

        private void Show(string message)
        {
            text.text = message;
            timeLeft = seconds;
            if (transition == null)
                content.SetActive(true);
            else if (transition.IsShown)
                transition.Replay();
            else
                transition.Show(true);
        }

        private void Hide(bool instant)
        {
            if (transition == null)
                content.SetActive(false);
            else
                transition.Show(false, instant);
        }
    }
}
