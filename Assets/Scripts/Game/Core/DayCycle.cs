using System;
using System.Collections.Generic;

namespace ThirtyDays.Core
{
    /// <summary>
    /// The only writer of the day and the phase. Phases move one step forward, in order, with no last day.
    /// </summary>
    public class DayCycle
    {
        private readonly RunState state;
        private readonly EnergySystem energy;
        private readonly List<Func<string>> blockers = new List<Func<string>>();
        private bool isTransitioning;

        public DayCycle(RunState state, EnergySystem energy)
        {
            this.state = state;
            this.energy = energy;
        }

        public event Action<DayPhase> PhaseExited;
        public event Action<DayPhase> PhaseEntered;
        /// <summary>A new day began. Energy is already refilled.</summary>
        public event Action<int> DayStarted;

        public int Day => state.day;
        public DayPhase Phase => state.phase;

        public bool IsAllowed(PhaseMask mask) => state.active && mask.Contains(state.phase);

        /// <summary>
        /// A gameplay system that must finish before the phase can end adds a check here.
        /// The check returns the reason to show, or null when it doesn't object.
        /// </summary>
        public void AddBlocker(Func<string> blocker) => blockers.Add(blocker);

        public void RemoveBlocker(Func<string> blocker) => blockers.Remove(blocker);

        /// <summary>
        /// Ends <paramref name="expected"/> and starts the next phase. The caller says which phase it means to end,
        /// so a stale or repeated request is rejected instead of skipping a phase.
        /// </summary>
        public bool TryCompletePhase(DayPhase expected, out string reason)
        {
            reason = null;

            // A listener that asks to advance while we are advancing would skip a phase.
            if (!state.active || isTransitioning || expected != state.phase)
                return false;

            foreach (Func<string> blocker in blockers)
            {
                reason = blocker();
                if (reason != null)
                    return false;
            }

            isTransitioning = true;
            try
            {
                PhaseExited?.Invoke(expected);

                bool isNewDay = expected == DayPhase.Night;
                state.phase = DayPhases.Next(expected);

                if (isNewDay)
                {
                    state.day++;
                    energy.RefillForNewDay();
                    DayStarted?.Invoke(state.day);
                }

                PhaseEntered?.Invoke(state.phase);
            }
            finally
            {
                isTransitioning = false;
            }

            return true;
        }
    }
}
