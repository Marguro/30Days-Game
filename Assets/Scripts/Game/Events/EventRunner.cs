using System;
using System.Collections.Generic;
using System.Linq;
using ThirtyDays.Core;
using ThirtyDays.Flow;

namespace ThirtyDays.Events
{
    /// <summary>
    /// Watches one run and makes its events happen. It only notes that something changed; the checking and the
    /// effects wait for <see cref="Process"/>, so an event never interrupts the middle of a transition.
    /// </summary>
    public class EventRunner
    {
        private readonly GameSession session;
        private readonly IReadOnlyList<GameEvent> events;
        private readonly IEndingSink ending;
        private readonly Action<string> show;
        private readonly List<Func<bool>> holds = new List<Func<bool>>();
        private EventTiming pending;

        public EventRunner(GameSession session, IReadOnlyList<GameEvent> events, IEndingSink ending,
            Action<string> show, bool isNewRun)
        {
            this.session = session;
            this.events = events;
            this.ending = ending;
            this.show = show;

            // A loaded run is already in the middle of its day, so only its values are checked again.
            pending = isNewRun
                ? EventTiming.DayStart | EventTiming.PhaseEntry | EventTiming.ValueChanged
                : EventTiming.ValueChanged;

            session.Days.DayStarted += _ => pending |= EventTiming.DayStart;
            session.Days.PhaseEntered += _ => pending |= EventTiming.PhaseEntry;
            session.Economy.Changed += () => pending |= EventTiming.ValueChanged;
            session.Energy.Changed += () => pending |= EventTiming.ValueChanged;
        }

        public event Action<GameEvent> Fired;

        /// <summary>Gameplay that must not be interrupted (drawing, a battle) returns true while it runs.</summary>
        public void AddHold(Func<bool> hold) => holds.Add(hold);

        public void RemoveHold(Func<bool> hold) => holds.Remove(hold);

        /// <summary>Runs the events that are due. True if at least one happened.</summary>
        public bool Process()
        {
            if (pending == EventTiming.None || !session.State.Active || holds.Exists(hold => hold()))
                return false;

            EventTiming triggers = pending;
            pending = EventTiming.None;

            List<GameEvent> due = events
                .Where(e => e != null && (e.timing & triggers) != 0 && CanFire(e))
                .OrderByDescending(e => e.priority)
                .ThenBy(e => e.id, StringComparer.Ordinal)
                .ToList();

            var messages = new List<string>();
            bool fired = false;
            foreach (GameEvent gameEvent in due)
            {
                // An earlier event may have ended the run or changed what this one needs.
                if (!session.State.Active)
                    break;
                if (!CanFire(gameEvent))
                    continue;

                fired = true;
                Fire(gameEvent, messages);
            }

            if (fired)
            {
                // Flags and history raise no change of their own, and other events may depend on them.
                pending |= EventTiming.ValueChanged;
                session.MarkChanged();
                if (session.State.Active && messages.Count > 0)
                    show?.Invoke(string.Join("\n", messages));
            }

            return fired;
        }

        public bool CanFire(GameEvent gameEvent)
        {
            RunState state = session.State;
            if (!gameEvent.enabled || string.IsNullOrEmpty(gameEvent.id) || !gameEvent.phases.Contains(state.Phase))
                return false;

            if (gameEvent.lastDay > 0 && state.Day > gameEvent.lastDay)
                return false;

            EventRecord record = Find(gameEvent.id);
            if (record != null && (!gameEvent.repeatable || state.Day - record.lastDay < Math.Max(1, gameEvent.cooldownDays)))
                return false;

            return gameEvent.conditions.IsMet(state);
        }

        private EventRecord Find(string id) => session.State.firedEvents.Find(record => record.id == id);

        // A countdown that is still running is left alone, so a repeating event can't push it back forever.
        private void StartCountdown(GameEvent gameEvent)
        {
            RunState state = session.State;
            if (state.countdowns.Exists(c => c.id == gameEvent.id && c.targetDay > state.Day))
                return;

            state.countdowns.RemoveAll(c => c.id == gameEvent.id);
            state.countdowns.Add(new Countdown
            {
                id = gameEvent.id,
                label = gameEvent.countdownLabel,
                targetDay = state.Day + gameEvent.countdownDays
            });
        }

        private void Fire(GameEvent gameEvent, List<string> messages)
        {
            RunState state = session.State;

            // Recorded first, so nothing an effect causes can fire it again.
            EventRecord record = Find(gameEvent.id);
            if (record == null)
                state.firedEvents.Add(record = new EventRecord { id = gameEvent.id });
            record.count++;
            record.lastDay = state.Day;

            foreach (string flag in gameEvent.flagsToSet)
            {
                if (!string.IsNullOrEmpty(flag) && !state.flags.Contains(flag))
                    state.flags.Add(flag);
            }

            if (gameEvent.countdownDays > 0)
                StartCountdown(gameEvent);

            if (!string.IsNullOrEmpty(gameEvent.message))
                messages.Add(gameEvent.message);

            if (gameEvent.moneyChange > 0)
                session.Economy.AddMoney(gameEvent.moneyChange);
            else if (gameEvent.moneyChange < 0)
                session.Economy.TrySpendMoney(Math.Min(-gameEvent.moneyChange, state.Money));

            // Reaching 0 here ends the run before the victory below can be asked for.
            session.Economy.ChangeReputation(gameEvent.reputationChange);

            if (gameEvent.endsRunAsWin && state.Active)
                ending.RequestEnding(string.IsNullOrEmpty(gameEvent.endingId) ? gameEvent.id : gameEvent.endingId);

            Fired?.Invoke(gameEvent);
        }
    }
}
