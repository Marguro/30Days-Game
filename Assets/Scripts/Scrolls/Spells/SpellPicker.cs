using System;
using UnityEngine;

namespace Scrolls
{
    /// <summary>
    /// Remembers which spell the player is drawing, and shows it on the guide.
    /// A spell is one type, one element and one level.
    /// </summary>
    public class SpellPicker : MonoBehaviour
    {
        /// <summary>The longest name the player can give a spell.</summary>
        public const int MaxNameLength = 16;

        [Header("Spell")]
        [Tooltip("The type that is picked at the start.")]
        [SerializeField] private SpellType type;
        [Tooltip("The element that is picked at the start.")]
        [SerializeField] private SpellElement element;

        [Header("Parts of the prefab")]
        [SerializeField] private ScrollGuide guide;
        [SerializeField] private ScrollDrawer drawer;
        [SerializeField] private TomeShelf tomes;

        /// <summary>The player picked another type, element or level.</summary>
        public event Action SpellChanged;

        public SpellType Type => type;
        public SpellElement Element => element;

        /// <summary>1 is the first level.</summary>
        public int Level { get; private set; } = 1;

        /// <summary>The name the spell gets when the player doesn't give it one, for example Fire Bolt.</summary>
        public string DefaultName => type.levels[Level - 1].GetName(element);

        /// <summary>The name the player typed. Empty when they didn't type one.</summary>
        public string CustomName { get; private set; } = "";

        private void Start()
        {
            ShowSpell();
        }

        public void PickType(SpellType newType)
        {
            // Pressing the same button again must not erase the drawing.
            if (newType == type)
                return;

            type = newType;

            // Every type has its own tomes, so this level can be locked for the new type.
            if (!tomes.IsOpen(type, Level))
                Level = 1;

            ShowSpell();
        }

        public void PickElement(SpellElement newElement)
        {
            if (newElement == element)
                return;

            element = newElement;
            ShowSpell();
        }

        public void SetCustomName(string newName)
        {
            // Spaces at the start or the end don't count, so only spaces is no name.
            CustomName = newName.Trim();
        }

        // Every level has the same shape, so the drawing can stay.
        public void PickLevel(int newLevel)
        {
            if (!tomes.IsOpen(type, newLevel))
                return;

            Level = newLevel;
            SpellChanged?.Invoke();
        }

        private void ShowSpell()
        {
            guide.Show(type, element);

            // The old drawing doesn't fit the new guide.
            drawer.Clear();

            SpellChanged?.Invoke();
        }
    }
}
