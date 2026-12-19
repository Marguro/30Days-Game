using System;
using System.Collections.Generic;
using UnityEngine;

namespace Scrolls
{
    /// <summary>Auto spells are cast by the party by themselves. Active spells wait for the player to press them.</summary>
    public enum SpellMode
    {
        Auto,
        Active
    }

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

        [SerializeField] private SpellMode mode;
        [Tooltip("Seconds before the spell can be cast again.")]
        [SerializeField, Min(0)] private float cooldown = 3f;
        [Tooltip("What the spell does, for the spell book.")]
        [SerializeField] private string description;

        [Tooltip("Only for a level with a different name for every element. An element that isn't here uses the name above.")]
        [SerializeField] private List<ElementName> elementNames = new List<ElementName>();

        public string Name => name;

        /// <summary>For when no element is picked. "Meteor..." means that the other elements have their own names.</summary>
        public string ShortName => elementNames.Count > 0 ? name + "..." : name;

        public SpellMode Mode => mode;
        public float Cooldown => cooldown;
        public string Description => description;

        /// <summary>AUTO or ACTIVE.</summary>
        public string ModeTag => mode.ToString().ToUpper();

        /// <summary>For example "CD 2.5s".</summary>
        public string CooldownText => $"CD {cooldown:0.#}s";

        /// <summary>The small text under the name, for example "AUTO · CD 2.5s".</summary>
        public string Info => $"{ModeTag} · {CooldownText}";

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
