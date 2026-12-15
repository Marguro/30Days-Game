using System.Collections.Generic;
using NUnit.Framework;
using ThirtyDays.Core;
using ThirtyDays.Events;
using ThirtyDays.Flow;
using UnityEngine;

namespace ThirtyDays.Tests
{
    public class EventTests : IEndingSink
    {
        private GameConfig config;
        private GameSession session;
        private readonly List<GameEvent> events = new List<GameEvent>();
        private readonly List<string> fired = new List<string>();
        private readonly List<string> shown = new List<string>();
        private readonly List<string> endings = new List<string>();

        public bool RequestEnding(string endingId)
        {
            endings.Add(endingId);
            return true;
        }

        [SetUp]
        public void SetUp()
        {
            config = ScriptableObject.CreateInstance<GameConfig>();
            config.customersBase = 0; // these tests walk through Opening without serving anyone
            config.customersRandomExtra = 0;
            config.reputationPerExtraCustomer = 100000;
            session = new GameSession(RunState.CreateNew(config), config);
            events.Clear();
            fired.Clear();
            shown.Clear();
            endings.Clear();
        }

        [TearDown]
        public void TearDown()
        {
            events.ForEach(Object.DestroyImmediate);
            Object.DestroyImmediate(config);
        }

        private static Condition If(ConditionType type, int value, Comparison comparison = Comparison.AtLeast) =>
            new Condition { type = type, value = value, comparison = comparison };

        private static ConditionGroup Group(Match match, params Condition[] conditions) =>
            new ConditionGroup { match = match, conditions = new List<Condition>(conditions) };

        private GameEvent Event(string id, params Condition[] conditions)
        {
            var gameEvent = ScriptableObject.CreateInstance<GameEvent>();
            gameEvent.id = id;
            gameEvent.conditions.groups.Add(Group(Match.All, conditions));
            events.Add(gameEvent);
            return gameEvent;
        }

        private EventRunner Run(bool isNewRun = true)
        {
            var runner = new EventRunner(session, events, this, shown.Add, isNewRun);
            runner.Fired += gameEvent => fired.Add(gameEvent.id);
            return runner;
        }

        private void Advance(int phases = 1)
        {
            for (int i = 0; i < phases; i++)
                Assert.IsTrue(session.Days.TryCompletePhase(session.Days.Phase, out _));
        }

        [Test]
        public void GroupsCombineWithAndAndOr()
        {
            var set = new ConditionSet { match = Match.All };
            set.groups.Add(Group(Match.All, If(ConditionType.Day, 2)));
            set.groups.Add(Group(Match.Any, If(ConditionType.Money, 500), If(ConditionType.Reputation, 60)));

            Assert.IsFalse(set.IsMet(session.State));
            session.Economy.AddMoney(1000);
            Assert.IsFalse(set.IsMet(session.State), "day is still 1");
            Advance(DayPhases.Count);
            Assert.IsTrue(set.IsMet(session.State));

            set.match = Match.Any;
            session.Economy.TrySpendMoney(1150);
            Assert.IsTrue(set.IsMet(session.State), "the day group is enough on its own");
        }

        [Test]
        public void ComparisonsNotAndYesNoConditions()
        {
            RunState state = session.State;
            Assert.IsTrue(If(ConditionType.Money, 150, Comparison.Equal).IsMet(state));
            Assert.IsTrue(If(ConditionType.Money, 150, Comparison.AtMost).IsMet(state));
            Assert.IsFalse(If(ConditionType.Money, 150, Comparison.MoreThan).IsMet(state));
            Assert.IsFalse(If(ConditionType.Money, 150, Comparison.LessThan).IsMet(state));

            var flag = new Condition { type = ConditionType.FlagSet, id = "met" };
            Assert.IsFalse(flag.IsMet(state));
            flag.not = true;
            Assert.IsTrue(flag.IsMet(state));

            state.vendors.Add(new VendorRelation { vendorId = "ink", affinity = 10 });
            Assert.IsTrue(new Condition { type = ConditionType.VendorAffinity, id = "ink", value = 10 }.IsMet(state));
        }

        [Test]
        public void AnEventWithoutConditionsNeverFires()
        {
            var empty = Event("empty");
            EventRunner runner = Run();
            Assert.IsFalse(runner.Process());
            empty.conditions.groups.Clear();
            session.Economy.AddMoney(1);
            Assert.IsFalse(runner.Process());
        }

        [Test]
        public void FiresOnceAppliesEffectsAndWaitsForProcess()
        {
            GameEvent gameEvent = Event("e", If(ConditionType.Day, 1));
            gameEvent.message = "hello";
            gameEvent.moneyChange = 25;
            gameEvent.reputationChange = -5;
            gameEvent.flagsToSet.Add("seen");

            EventRunner runner = Run();
            Assert.AreEqual(150, session.Economy.Money, "nothing happens before Process");
            Assert.IsTrue(runner.Process());
            Advance();
            runner.Process();

            CollectionAssert.AreEqual(new[] { "e" }, fired);
            CollectionAssert.AreEqual(new[] { "hello" }, shown);
            Assert.AreEqual(175, session.Economy.Money);
            Assert.AreEqual(25, session.Economy.Reputation);
            CollectionAssert.Contains(session.State.flags, "seen");
        }

        [Test]
        public void HigherPriorityGoesFirstAndCanUnlockTheNext()
        {
            GameEvent low = Event("a_low", If(ConditionType.Day, 1));
            low.priority = 1;
            Event("z_high", If(ConditionType.Day, 1)).flagsToSet.Add("first");
            var next = Event("next", new Condition { type = ConditionType.FlagSet, id = "first" });
            next.timing = EventTiming.ValueChanged;

            EventRunner runner = Run();
            runner.Process();
            runner.Process();

            CollectionAssert.AreEqual(new[] { "z_high", "a_low", "next" }, fired);
        }

        [Test]
        public void RepeatableWaitsForItsCooldown()
        {
            GameEvent gameEvent = Event("again", If(ConditionType.Money, 0));
            gameEvent.repeatable = true;
            gameEvent.timing = EventTiming.ValueChanged;
            gameEvent.cooldownDays = 2;

            EventRunner runner = Run();
            runner.Process();
            runner.Process();
            Assert.AreEqual(1, fired.Count, "never twice in one day");

            Advance(DayPhases.Count);
            runner.Process();
            Assert.AreEqual(1, fired.Count);

            Advance(DayPhases.Count);
            runner.Process();
            Assert.AreEqual(2, fired.Count);
        }

        [Test]
        public void TimingPhasesLastDayAndEnabledAreRespected()
        {
            Event("day", If(ConditionType.Day, 1)).timing = EventTiming.DayStart;
            Event("night", If(ConditionType.Day, 1)).phases = PhaseMask.Night;
            Event("expired", If(ConditionType.Day, 2)).lastDay = 1;
            Event("off", If(ConditionType.Day, 1)).enabled = false;

            EventRunner runner = Run(isNewRun: false);
            runner.Process();
            Assert.IsEmpty(fired, "a loaded run only checks value changes");

            Advance(4);
            runner.Process();
            CollectionAssert.AreEqual(new[] { "night" }, fired);

            Advance();
            runner.Process();
            CollectionAssert.AreEqual(new[] { "night", "day" }, fired);
        }

        [Test]
        public void HoldDelaysWithoutLosingTheEvent()
        {
            Event("e", If(ConditionType.Day, 1));
            EventRunner runner = Run();
            bool busy = true;
            runner.AddHold(() => busy);

            Assert.IsFalse(runner.Process());
            busy = false;
            Assert.IsTrue(runner.Process());
        }

        [Test]
        public void VictoryGoesThroughTheEndingSink()
        {
            GameEvent gameEvent = Event("win", If(ConditionType.Day, 1));
            gameEvent.endsRunAsWin = true;
            gameEvent.endingId = "good";

            Run().Process();
            CollectionAssert.AreEqual(new[] { "good" }, endings);
        }

        [Test]
        public void CountdownRunsForItsDaysThenUnlocksTheNextEvent()
        {
            GameEvent start = Event("start", If(ConditionType.Day, 1));
            start.countdownDays = 2;
            var end = Event("end", new Condition { type = ConditionType.CountdownEnded, id = "start" });
            end.timing = EventTiming.DayStart;

            EventRunner runner = Run();
            runner.Process();
            Assert.AreEqual(3, session.State.countdowns[0].targetDay);

            Advance(DayPhases.Count);
            runner.Process();
            CollectionAssert.AreEqual(new[] { "start" }, fired);

            Advance(DayPhases.Count);
            runner.Process();
            CollectionAssert.AreEqual(new[] { "start", "end" }, fired);

            var copy = JsonUtility.FromJson<RunState>(JsonUtility.ToJson(session.State));
            Assert.AreEqual(3, copy.countdowns[0].targetDay);
        }

        [Test]
        public void HistoryStopsItFiringAgainAfterLoading()
        {
            Event("e", If(ConditionType.Day, 1));
            Run().Process();

            var copy = JsonUtility.FromJson<RunState>(JsonUtility.ToJson(session.State));
            session = new GameSession(copy, config);
            fired.Clear();
            Run(isNewRun: false).Process();

            Assert.IsEmpty(fired);
            Assert.AreEqual(1, copy.firedEvents[0].count);
        }
    }
}
