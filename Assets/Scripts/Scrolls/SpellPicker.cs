using System;
using UnityEngine;

namespace Scrolls
{
    /// <summary>
    /// Remembers which spell the player is drawing, and shows it on the guide.
    /// A spell is one type and one element.
    /// </summary>
    public class SpellPicker : MonoBehaviour
    {
        [Header("Spell")]
        [Tooltip("The type that is picked at the start.")]
        [SerializeField] private SpellType type;
        [Tooltip("The element that is picked at the start.")]
        [SerializeField] private SpellElement element;

        [Header("Parts of the prefab")]
        [SerializeField] private ScrollGuide guide;
        [SerializeField] private ScrollDrawer drawer;

        /// <summary>The player picked another type or element.</summary>
        public event Action SpellChanged;

        public SpellType Type => type;
        public SpellElement Element => element;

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
            ShowSpell();
        }

        public void PickElement(SpellElement newElement)
        {
            if (newElement == element)
                return;

            element = newElement;
            ShowSpell();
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
