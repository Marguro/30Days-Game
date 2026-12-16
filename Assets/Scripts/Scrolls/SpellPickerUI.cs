using System;
using System.Collections.Generic;
using UnityEngine;

namespace Scrolls
{
    /// <summary>The buttons to pick the type and the element of the spell.</summary>
    public class SpellPickerUI : MonoBehaviour
    {
        [Serializable]
        private class TypeButton
        {
            public SpellType type;
            public SpellButtonUI button;
        }

        [Serializable]
        private class ElementButton
        {
            public SpellElement element;
            public SpellButtonUI button;
        }

        [Tooltip("The Spell object inside ScrollPaper.")]
        [SerializeField] private SpellPicker picker;
        [Tooltip("The Party object inside ScrollPaper.")]
        [SerializeField] private ScrollParty party;

        [Header("Parts of the prefab")]
        [SerializeField] private List<TypeButton> typeButtons = new List<TypeButton>();
        [SerializeField] private List<ElementButton> elementButtons = new List<ElementButton>();

        private void Awake()
        {
            foreach (TypeButton item in typeButtons)
            {
                item.button.SetName(item.type.displayName);
                item.button.Clicked += () => picker.PickType(item.type);
            }

            foreach (ElementButton item in elementButtons)
            {
                item.button.SetName(item.element.displayName);
                item.button.Clicked += () => picker.PickElement(item.element);
            }
        }

        private void OnEnable()
        {
            picker.SpellChanged += ShowPicked;
            party.Changed += ShowUsable;
        }

        private void OnDisable()
        {
            picker.SpellChanged -= ShowPicked;
            party.Changed -= ShowUsable;
        }

        private void Start()
        {
            ShowPicked();
            ShowUsable();
        }

        private void ShowPicked()
        {
            foreach (TypeButton item in typeButtons)
                item.button.SetPicked(item.type == picker.Type);

            foreach (ElementButton item in elementButtons)
                item.button.SetPicked(item.element == picker.Element);
        }

        // Some types can't be on the same scroll, for example Heal and Damage.
        private void ShowUsable()
        {
            foreach (TypeButton item in typeButtons)
                item.button.SetUsable(party.Current.CanMix(item.type));
        }
    }
}
