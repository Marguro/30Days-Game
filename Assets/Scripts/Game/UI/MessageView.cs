using ThirtyDays.Flow;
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

        private float timeLeft;

        private void Awake() => content.SetActive(false);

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
            content.SetActive(false);
        }

        private void Update()
        {
            if (timeLeft <= 0f)
                return;

            timeLeft -= Time.unscaledDeltaTime;
            if (timeLeft <= 0f)
                content.SetActive(false);
        }

        private void Show(string message)
        {
            text.text = message;
            content.SetActive(true);
            timeLeft = seconds;
        }
    }
}
