using System;
using System.Collections.Generic;
using UnityEngine;

namespace Scrolls
{
    /// <summary>One level of a spell type, for example Fireball is level 2 of Damage. It is part of a SpellType.</summary>
    [Serializable]
    public class SpellLevel
    {
        [Serializable]
        private class ElementName
        {
            public SpellElement element;
            public string name;
        }

        [Tooltip("The name the player sees.")]
        [SerializeField] private string name;

        [Tooltip("The small text under the name.")]
        [SerializeField] private string info;

        [Tooltip("Only for a level with a different name for every element. An element that isn't here uses the name above.")]
        [SerializeField] private List<ElementName> elementNames = new List<ElementName>();

        public string Info => info;

        public string GetName(SpellElement element)
        {
            foreach (ElementName item in elementNames)
            {
                if (item.element == element)
                    return item.name;
            }

            return name;
        }
    }
}
