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
            [Tooltip("The shop sells the tome after the player's reputation reaches this.")]
            [Min(0)] public int requiredReputation;
            [Tooltip("Turn it on before you press Play to unlock this level.")]
            public bool isLearned;
        }

        [SerializeField] private List<Tome> tomes = new List<Tome>();

        /// <summary>The reputation needed to buy the tome. 0 for level 1, which needs no tome.</summary>
        public int GetRequiredReputation(SpellType type, int level)
        {
            Tome tome = FindTome(type, level);
            return tome != null ? tome.requiredReputation : 0;
        }

        public bool IsOpen(SpellType type, int level)
        {
            if (level == 1)
                return true;

            Tome tome = FindTome(type, level);
            return tome != null && tome.isLearned;
        }

        // The tome for this level, or null when there is none.
        private Tome FindTome(SpellType type, int level)
        {
            foreach (Tome tome in tomes)
            {
                if (tome.type == type && tome.level == level)
                    return tome;
            }

            return null;
        }
    }
}
