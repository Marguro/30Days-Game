using System;

namespace ThirtyDays.Core
{
    /// <summary>The five phases of a day, in play order. Saved as a number: only add at the end.</summary>
    public enum DayPhase
    {
        Delivery,
        Preparation,
        Opening,
        EndOfDay,
        Night
    }

    /// <summary>A set of phases, for saying when something is allowed.</summary>
    [Flags]
    public enum PhaseMask
    {
        None = 0,
        Delivery = 1 << DayPhase.Delivery,
        Preparation = 1 << DayPhase.Preparation,
        Opening = 1 << DayPhase.Opening,
        EndOfDay = 1 << DayPhase.EndOfDay,
        Night = 1 << DayPhase.Night
    }

    public static class DayPhases
    {
        public const int Count = 5;

        public static DayPhase Next(DayPhase phase) => (DayPhase)(((int)phase + 1) % Count);

        public static bool Contains(this PhaseMask mask, DayPhase phase) => (mask & (PhaseMask)(1 << (int)phase)) != 0;
    }
}
