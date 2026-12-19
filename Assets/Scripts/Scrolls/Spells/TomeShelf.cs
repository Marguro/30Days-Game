using System;
using System.Collections.Generic;
using UnityEngine;

namespace Scrolls
{
    /// <summary>What the player still has to do before a level can be used.</summary>
    public enum TomeState
    {
        NotOwned,
        NotStudied,
        Studying,
        Learned
    }

    /// <summary>The spell tomes. Level 1 is always open, and the other levels need a tome that the player has learned.</summary>
    public class TomeShelf : MonoBehaviour
    {
        [Serializable]
        public class Tome
        {
            public SpellType type;
            [Min(2)] public int level = 2;
            [Tooltip("The shop sells the tome after the player's reputation reaches this.")]
            [Min(0)] public int requiredReputation;
            [Tooltip("How many nights the player has to study the tome.")]
            [Min(1)] public int studyNights = 1;
            [Tooltip("The player bought the tome. For testing: turn it on to see the tome in the study window.")]
            public bool isOwned;
            [Tooltip("Turn it on before you press Play to unlock this level.")]
            public bool isLearned;
        }

        [SerializeField] private List<Tome> tomes = new List<Tome>();

        /// <summary>The player started a tome, or a night passed.</summary>
        public event Action Changed;

        /// <summary>The player finished a tome, so its level can be used now.</summary>
        public event Action<Tome> Learned;

        public IReadOnlyList<Tome> Tomes => tomes;

        /// <summary>The tome the player is studying, or null.</summary>
        public Tome Studying { get; private set; }

        /// <summary>How many more nights the player has to study this tome.</summary>
        public int NightsLeft { get; private set; }

        /// <summary>For example "1 night" or "2 nights".</summary>
        public static string GetNightsText(int nights)
        {
            return nights == 1 ? "1 night" : $"{nights} nights";
        }

        /// <summary>The player owns the tome but hasn't learned it, and isn't studying another one.</summary>
        public bool CanStudy(Tome tome)
        {
            return Studying == null && tome.isOwned && !tome.isLearned;
        }

        public void Study(Tome tome)
        {
            if (!CanStudy(tome))
                return;

            Studying = tome;
            NightsLeft = tome.studyNights;
            Changed?.Invoke();
        }

        /// <summary>Call this once for every night. After the last night, the player learns the tome.</summary>
        public void PassNight()
        {
            if (Studying == null)
                return;

            NightsLeft--;
            if (NightsLeft > 0)
            {
                Changed?.Invoke();
                return;
            }

            Tome learned = Studying;
            learned.isLearned = true;
            Studying = null;
            Changed?.Invoke();
            Learned?.Invoke(learned);
        }

        /// <summary>The reputation needed to buy the tome. 0 for level 1, which needs no tome.</summary>
        public int GetRequiredReputation(SpellType type, int level)
        {
            Tome tome = FindTome(type, level);
            return tome != null ? tome.requiredReputation : 0;
        }

        public bool IsOpen(SpellType type, int level)
        {
            return GetState(type, level) == TomeState.Learned;
        }

        public TomeState GetState(SpellType type, int level)
        {
            // Level 1 needs no tome.
            if (level == 1)
                return TomeState.Learned;

            Tome tome = FindTome(type, level);
            if (tome == null)
                return TomeState.NotOwned;

            if (tome.isLearned)
                return TomeState.Learned;

            if (tome == Studying)
                return TomeState.Studying;

            return tome.isOwned ? TomeState.NotStudied : TomeState.NotOwned;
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
