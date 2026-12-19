using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Scrolls
{
    /// <summary>The character buttons, the spells on the scroll, and the Seal button.</summary>
    public class ScrollPartyUI : MonoBehaviour
    {
        [Tooltip("The Party object inside ScrollPaper.")]
        [SerializeField] private ScrollParty party;

        [Header("Parts of the prefab")]
        [Tooltip("One for each character. Buttons without a character are hidden.")]
        [SerializeField] private List<SpellButtonUI> characterButtons = new List<SpellButtonUI>();
        [SerializeField] private TMP_Text scrollTitle;
        [SerializeField] private List<SpellSlotUI> slots = new List<SpellSlotUI>();
        [SerializeField] private Button sealButton;
        [Tooltip("The small text on the Seal button. It says why you can't seal yet.")]
        [SerializeField] private TMP_Text sealInfo;

        private void OnEnable()
        {
            party.Changed += ShowParty;
        }

        private void OnDisable()
        {
            party.Changed -= ShowParty;
        }

        private void Start()
        {
            for (int i = 0; i < characterButtons.Count; i++)
            {
                bool isUsed = i < party.Characters.Count;
                characterButtons[i].gameObject.SetActive(isUsed);
                if (!isUsed)
                    continue;

                ScrollCharacter character = party.Characters[i];
                characterButtons[i].Clicked += () => party.PickCharacter(character);
            }

            sealButton.onClick.AddListener(party.Seal);
            ShowParty();
        }

        private void ShowParty()
        {
            ShowCharacters();
            ShowScroll();
            ShowSealButton();
        }

        private void ShowCharacters()
        {
            for (int i = 0; i < characterButtons.Count && i < party.Characters.Count; i++)
            {
                ScrollCharacter character = party.Characters[i];
                string info = character.Spells.Count == 0 ? "Empty" : $"{character.Spells.Count}/{party.SpellsPerScroll}";
                characterButtons[i].SetName($"{character.Name}\n<size=75%>{info}</size>");
                characterButtons[i].SetPicked(character == party.Current);
            }
        }

        private void ShowScroll()
        {
            IReadOnlyList<SealedSpell> spells = party.Current.Spells;
            scrollTitle.text = $"{party.Current.Name}'s scroll ({spells.Count}/{party.SpellsPerScroll})";

            for (int i = 0; i < slots.Count; i++)
            {
                slots[i].gameObject.SetActive(i < party.SpellsPerScroll);
                slots[i].Show(i < spells.Count ? spells[i] : null);
            }
        }

        private void ShowSealButton()
        {
            SealState state = party.GetSealState();
            // With an empty paper the button still works, and a popup says what to do.
            sealButton.interactable = state == SealState.Ready || state == SealState.NothingDrawn;
            sealInfo.text = GetSealText(state);
        }

        private string GetSealText(SealState state)
        {
            switch (state)
            {
                case SealState.NothingDrawn:
                    return "Draw first";
                case SealState.ScrollFull:
                    return "Scroll is full";
                case SealState.CantMix:
                    return "Pick another type";
                case SealState.NoInk:
                    return "No ink";
                default:
                    return "Uses 1 ink";
            }
        }
    }
}
