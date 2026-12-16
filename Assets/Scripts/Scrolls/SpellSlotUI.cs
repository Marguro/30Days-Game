using TMPro;
using UnityEngine;

namespace Scrolls
{
    /// <summary>One place for a spell on the scroll. It is empty, or it shows a sealed spell.</summary>
    public class SpellSlotUI : MonoBehaviour
    {
        [Tooltip("Visible when there is no spell.")]
        [SerializeField] private GameObject emptyPart;
        [Tooltip("Visible when there is a spell.")]
        [SerializeField] private GameObject filledPart;
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private TMP_Text accuracyText;

        /// <summary>Use null for an empty slot.</summary>
        public void Show(SealedSpell spell)
        {
            emptyPart.SetActive(spell == null);
            filledPart.SetActive(spell != null);
            if (spell == null)
                return;

            nameText.text = $"{spell.Element.displayName}\n{spell.Type.displayName}";
            accuracyText.text = $"{spell.Accuracy}%";
        }
    }
}
