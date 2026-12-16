using System;
using System.Collections.Generic;
using UnityEngine;

namespace Scrolls
{
    /// <summary>The spell tomes. Level 1 is always open, and the other levels need a tome that the player has learned.</summary>
    public class TomeShelf : MonoBehaviour
    {
        [Serializable]
        private class Tome
        {
            public SpellType type;
            [Min(2)] public int level = 2;
            [Tooltip("Turn it on before you press Play to unlock this level.")]
            public bool isLearned;
        }

        [SerializeField] private List<Tome> tomes = new List<Tome>();

        public bool IsOpen(SpellType type, int level)
        {
            if (level == 1)
                return true;

            foreach (Tome tome in tomes)
            {
                if (tome.type == type && tome.level == level)
                    return tome.isLearned;
            }

            return false;
        }
    }
}
