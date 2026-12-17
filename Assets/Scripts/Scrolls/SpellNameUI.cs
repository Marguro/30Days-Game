using TMPro;
using UnityEngine;

namespace Scrolls
{
    /// <summary>
    /// The box where the player can give the spell their own name.
    /// When it is empty, the grey text shows the name the spell gets.
    /// </summary>
    public class SpellNameUI : MonoBehaviour
    {
        [Tooltip("The Spell object inside ScrollPaper.")]
        [SerializeField] private SpellPicker picker;
        [Tooltip("The Party object inside ScrollPaper.")]
        [SerializeField] private ScrollParty party;

        [Header("Parts of the prefab")]
        [SerializeField] private TMP_InputField nameInput;
        [Tooltip("The grey text that is shown while the box is empty.")]
        [SerializeField] private TMP_Text placeholder;

        private void Awake()
        {
            nameInput.characterLimit = SpellPicker.MaxNameLength;
            nameInput.onValueChanged.AddListener(picker.SetCustomName);
        }

        private void OnEnable()
        {
            picker.SpellChanged += ShowDefaultName;
            party.SpellSealed += EmptyBox;
        }

        private void OnDisable()
        {
            picker.SpellChanged -= ShowDefaultName;
            party.SpellSealed -= EmptyBox;
        }

        private void Start()
        {
            ShowDefaultName();
        }

        private void ShowDefaultName()
        {
            placeholder.text = picker.DefaultName;
        }

        // The next spell starts without a name.
        private void EmptyBox(SealedSpell spell)
        {
            nameInput.text = "";
        }
    }
}
