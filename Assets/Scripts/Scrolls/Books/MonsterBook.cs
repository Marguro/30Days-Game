using System;
using System.Collections.Generic;
using UnityEngine;

namespace Scrolls
{
    /// <summary>
    /// All the monsters, and which ones the player has seen.
    /// A monster is seen after a party fights it. Until then the book shows ???.
    /// </summary>
    public class MonsterBook : MonoBehaviour
    {
        [Serializable]
        private class Entry
        {
            public MonsterInfo monster;
            [Tooltip("For testing: turn it on before you press Play to show this monster in the book.")]
            public bool isSeen;
        }

        [Tooltip("The order of the monsters in the book.")]
        [SerializeField] private List<Entry> entries = new List<Entry>();

        /// <summary>A monster was seen for the first time.</summary>
        public event Action Changed;

        public int Count => entries.Count;

        public int SeenCount
        {
            get
            {
                int count = 0;
                foreach (Entry entry in entries)
                {
                    if (entry.isSeen)
                        count++;
                }

                return count;
            }
        }

        public MonsterInfo GetMonster(int index)
        {
            return entries[index].monster;
        }

        public bool IsSeen(int index)
        {
            return entries[index].isSeen;
        }

        /// <summary>The battle will call this after a party fights the monster.</summary>
        public void MarkSeen(MonsterInfo monster)
        {
            foreach (Entry entry in entries)
            {
                if (entry.monster == monster && !entry.isSeen)
                {
                    entry.isSeen = true;
                    Changed?.Invoke();
                }
            }
        }
    }
}
