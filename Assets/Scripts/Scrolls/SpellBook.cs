using System;
using System.Collections.Generic;
using UnityEngine;

namespace Scrolls
{
    /// <summary>
    /// Remembers the best accuracy for every type and element pair, for example Fire Damage.
    /// Only spells that were sealed count. Failed drawings don't.
    /// </summary>
    public class SpellBook : MonoBehaviour
    {
        [Tooltip("The order of the rows in the book.")]
        [SerializeField] private List<SpellType> types = new List<SpellType>();
        [Tooltip("The order of the columns in the book.")]
        [SerializeField] private List<SpellElement> elements = new List<SpellElement>();

        [Header("Parts of the prefab")]
        [SerializeField] private ScrollParty party;

        // The key is the type id and the element id, for example "damage_fire".
        private readonly Dictionary<string, int> bestAccuracy = new Dictionary<string, int>();

        /// <summary>A new best accuracy was written in the book.</summary>
        public event Action Changed;

        public IReadOnlyList<SpellType> Types => types;
        public IReadOnlyList<SpellElement> Elements => elements;

        /// <summary>How many pairs were sealed at least once.</summary>
        public int WrittenCount => bestAccuracy.Count;

        /// <summary>How many pairs there are, for example 4 types × 4 elements = 16.</summary>
        public int TotalCount => types.Count * elements.Count;

        private void OnEnable()
        {
            party.SpellSealed += Remember;
        }

        private void OnDisable()
        {
            party.SpellSealed -= Remember;
        }

        /// <summary>The best accuracy, or -1 when this pair was never sealed.</summary>
        public int GetBest(SpellType type, SpellElement element)
        {
            string key = GetKey(type, element);
            return bestAccuracy.ContainsKey(key) ? bestAccuracy[key] : -1;
        }

        private void Remember(SealedSpell spell)
        {
            if (spell.Accuracy <= GetBest(spell.Type, spell.Element))
                return;

            bestAccuracy[GetKey(spell.Type, spell.Element)] = spell.Accuracy;
            Changed?.Invoke();
        }

        private static string GetKey(SpellType type, SpellElement element)
        {
            return $"{type.id}_{element.id}";
        }
    }
}
