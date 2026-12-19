using TMPro;
using UnityEngine;

namespace Scrolls
{
    /// <summary>Shows for a short time which spell the player just learned from a tome.</summary>
    public class LearnedPopupUI : MonoBehaviour
    {
        [Tooltip("The Tomes object inside ScrollPaper.")]
        [SerializeField] private TomeShelf tomes;

        [Tooltip("How many seconds the popup stays on the screen.")]
        [SerializeField, Min(0.1f)] private float showTime = 3f;
        [Tooltip("{0} becomes the name of the spell.")]
        [SerializeField] private string message = "You learned {0}!";

        [Header("Parts of the prefab")]
        [Tooltip("The part that appears and disappears.")]
        [SerializeField] private GameObject box;
        [SerializeField] private TMP_Text messageText;

        private float timeLeft;

        private void OnEnable()
        {
            box.SetActive(false);
            tomes.Learned += Show;
        }

        private void OnDisable()
        {
            tomes.Learned -= Show;
        }

        private void Update()
        {
            if (!box.activeSelf)
                return;

            timeLeft -= Time.deltaTime;
            if (timeLeft <= 0f)
                box.SetActive(false);
        }

        private void Show(TomeShelf.Tome tome)
        {
            messageText.text = string.Format(message, tome.type.levels[tome.level - 1].Name);
            timeLeft = showTime;
            box.SetActive(true);
        }
    }
}
