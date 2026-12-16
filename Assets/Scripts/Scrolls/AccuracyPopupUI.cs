using TMPro;
using UnityEngine;

namespace Scrolls
{
    /// <summary>Shows the accuracy for a short time after a spell is sealed.</summary>
    public class AccuracyPopupUI : MonoBehaviour
    {
        [Tooltip("The Party object inside ScrollPaper.")]
        [SerializeField] private ScrollParty party;

        [Tooltip("How many seconds the popup stays on the screen.")]
        [SerializeField, Min(0.1f)] private float showTime = 3f;

        [Header("Parts of the prefab")]
        [Tooltip("The part that appears and disappears.")]
        [SerializeField] private GameObject box;
        [SerializeField] private TMP_Text accuracyText;

        private float timeLeft;

        private void OnEnable()
        {
            box.SetActive(false);
            party.SpellSealed += Show;
        }

        private void OnDisable()
        {
            party.SpellSealed -= Show;
        }

        private void Update()
        {
            if (!box.activeSelf)
                return;

            timeLeft -= Time.deltaTime;
            if (timeLeft <= 0f)
                box.SetActive(false);
        }

        // Sealing again while the popup is open shows the new number and starts the time again.
        private void Show(SealedSpell spell)
        {
            accuracyText.text = $"Accuracy {spell.Accuracy}%";
            timeLeft = showTime;
            box.SetActive(true);
        }
    }
}
