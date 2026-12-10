using System;
using System.Collections.Generic;
using UnityEngine;

namespace MeldingPot
{
    /// <summary>One row of the score table: reach this score to get this much of the food.</summary>
    [Serializable]
    public class ScoreTier
    {
        public string name;

        [Tooltip("The lowest score that still gets this tier.")]
        [Range(0, 100)] public int minScore;

        [Tooltip("How much of the Pot Yield the player gets.")]
        [Range(0, 100)] public int yieldPercent;

        public ScoreTier(string name, int minScore, int yieldPercent)
        {
            this.name = name;
            this.minScore = minScore;
            this.yieldPercent = yieldPercent;
        }
    }

    /// <summary>What the player gets at the end of a round.</summary>
    public class MeldResult
    {
        public MeldResult(int score, string tierName, int amount, int potYield)
        {
            Score = score;
            TierName = tierName;
            Amount = amount;
            PotYield = potYield;
        }

        /// <summary>0 to 100.</summary>
        public int Score { get; }
        public string TierName { get; }

        /// <summary>How much food the player gets.</summary>
        public int Amount { get; }

        /// <summary>The most food they could have got.</summary>
        public int PotYield { get; }
    }

    /// <summary>Turns a score into an amount of food. Plain C#, only math.</summary>
    public static class YieldCalculator
    {
        public static MeldResult GetResult(int score, int potYield, IReadOnlyList<ScoreTier> tiers)
        {
            // Use the highest tier the score reaches, so the order in the Inspector doesn't matter.
            ScoreTier best = null;
            foreach (ScoreTier tier in tiers)
            {
                if (score >= tier.minScore && (best == null || tier.minScore > best.minScore))
                    best = tier;
            }

            // The score is below every tier: no food.
            if (best == null)
                return new MeldResult(score, "", 0, potYield);

            // Round to the nearest whole number. A half goes up, so 2.5 gives 3.
            int amount = Mathf.FloorToInt(potYield * best.yieldPercent / 100f + 0.5f);
            return new MeldResult(score, best.name, amount, potYield);
        }
    }
}
