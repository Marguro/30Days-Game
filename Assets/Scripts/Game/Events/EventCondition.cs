using System;
using System.Collections.Generic;
using ThirtyDays.Core;

namespace ThirtyDays.Events
{
    /// <summary>What a condition looks at. Saved in event assets as a number: only add at the end.</summary>
    public enum ConditionType
    {
        Money,
        Reputation,
        PeakReputation,
        ShopLevel,
        Day,
        BattlesWon,
        MainPartyWins,
        KitchenLevel,
        KnownRecipes,
        MonstersSeen,
        /// <summary>Uses <see cref="Condition.id"/> as the vendor.</summary>
        VendorAffinity,
        /// <summary>Yes or no: <see cref="Condition.id"/> is the spell.</summary>
        SpellLearned,
        /// <summary>Yes or no: <see cref="Condition.id"/> is the flag.</summary>
        FlagSet,
        /// <summary>Yes or no: <see cref="Condition.id"/> is the event.</summary>
        EventFired,
        /// <summary>Yes or no: the countdown started by event <see cref="Condition.id"/> has reached its day.</summary>
        CountdownEnded
    }

    public enum Comparison
    {
        AtLeast,
        AtMost,
        Equal,
        MoreThan,
        LessThan
    }

    public enum Match
    {
        /// <summary>AND</summary>
        All,
        /// <summary>OR</summary>
        Any
    }

    /// <summary>One thing to check, for example "day at least 10".</summary>
    [Serializable]
    public class Condition
    {
        public ConditionType type;
        public Comparison comparison;
        /// <summary>Not used by the yes-or-no types.</summary>
        public int value;
        public string id;
        /// <summary>Turns the answer around.</summary>
        public bool not;

        public bool IsMet(RunState state) => Check(state) != not;

        private bool Check(RunState state)
        {
            switch (type)
            {
                case ConditionType.SpellLearned: return state.spellbook.learnedSpells.Contains(id);
                case ConditionType.FlagSet: return state.flags.Contains(id);
                case ConditionType.EventFired: return state.firedEvents.Exists(record => record.id == id);
                case ConditionType.CountdownEnded:
                    return state.countdowns.Exists(countdown => countdown.id == id && state.Day >= countdown.targetDay);
            }

            int actual = Read(state);
            switch (comparison)
            {
                case Comparison.AtLeast: return actual >= value;
                case Comparison.AtMost: return actual <= value;
                case Comparison.Equal: return actual == value;
                case Comparison.MoreThan: return actual > value;
                default: return actual < value;
            }
        }

        private int Read(RunState state)
        {
            switch (type)
            {
                case ConditionType.Money: return state.Money;
                case ConditionType.Reputation: return state.Reputation;
                case ConditionType.PeakReputation: return state.PeakReputation;
                case ConditionType.ShopLevel: return state.ShopLevel;
                case ConditionType.Day: return state.Day;
                case ConditionType.BattlesWon: return state.battles.wins;
                case ConditionType.MainPartyWins: return state.battles.mainPartyWins;
                case ConditionType.KitchenLevel: return state.KitchenLevel;
                case ConditionType.KnownRecipes: return state.records.knownRecipes.Count;
                case ConditionType.MonstersSeen: return state.records.seenMonsters.Count;
                case ConditionType.VendorAffinity:
                    VendorRelation vendor = state.vendors.Find(relation => relation.vendorId == id);
                    return vendor?.affinity ?? 0;
                default: return 0;
            }
        }
    }

    /// <summary>Some conditions joined by AND or by OR.</summary>
    [Serializable]
    public class ConditionGroup
    {
        public Match match;
        public List<Condition> conditions = new List<Condition>();

        public bool IsMet(RunState state) => match == Match.All
            ? conditions.TrueForAll(condition => condition.IsMet(state))
            : conditions.Exists(condition => condition.IsMet(state));
    }

    /// <summary>
    /// Groups joined by AND or by OR, which can express any mix: "day ≥ 10 AND (money ≥ 500 OR reputation ≥ 60)"
    /// is two groups joined by All, the second one matching Any.
    /// </summary>
    [Serializable]
    public class ConditionSet
    {
        public Match match;
        public List<ConditionGroup> groups = new List<ConditionGroup>();

        /// <summary>A set with nothing to check is never met, so an unfinished event can't fire.</summary>
        public bool IsMet(RunState state)
        {
            bool any = false;
            foreach (ConditionGroup group in groups)
            {
                if (group.conditions.Count == 0)
                    continue;

                any = true;
                bool met = group.IsMet(state);
                if (match == Match.Any && met)
                    return true;
                if (match == Match.All && !met)
                    return false;
            }

            return any && match == Match.All;
        }
    }
}
