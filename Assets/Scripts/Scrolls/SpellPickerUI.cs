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
            ShowPicked();
        }

        private void OnDisable()
        {
            picker.SpellChanged -= ShowPicked;
        }

        private void ShowPicked()
        {
            foreach (TypeButton item in typeButtons)
                item.button.SetPicked(item.type == picker.Type);

            foreach (ElementButton item in elementButtons)
                item.button.SetPicked(item.element == picker.Element);
        }
    }
}
