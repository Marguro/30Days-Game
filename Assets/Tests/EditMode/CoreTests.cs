using NUnit.Framework;
using ThirtyDays.Core;
using UnityEngine;

namespace ThirtyDays.Tests
{
    public class CoreTests
    {
        private GameConfig config;
        private GameSession session;

        [SetUp]
        public void SetUp()
        {
            config = ScriptableObject.CreateInstance<GameConfig>();
            config.customersBase = 0; // these tests walk through Opening without serving anyone
            config.customersRandomExtra = 0;
            config.reputationPerExtraCustomer = 100000;
            session = new GameSession(RunState.CreateNew(config), config);
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(config);

        private bool Advance() => session.Days.TryCompletePhase(session.Days.Phase, out _);

        private void AdvanceTo(DayPhase phase)
        {
            while (session.Days.Phase != phase)
                Assert.IsTrue(Advance());
        }

        [Test]
        public void NewRunStartsAtDayOneDelivery()
        {
            Assert.AreEqual(1, session.Days.Day);
            Assert.AreEqual(DayPhase.Delivery, session.Days.Phase);
            Assert.AreEqual(6, session.Energy.Current);
            Assert.AreEqual(150, session.Economy.Money);
            Assert.AreEqual(30, session.Economy.Reputation);
            Assert.IsTrue(session.State.Active);
        }

        [Test]
        public void PhasesRunInOrderAndNightStartsTheNextDay()
        {
            var expected = new[] { DayPhase.Preparation, DayPhase.Opening, DayPhase.EndOfDay, DayPhase.Night, DayPhase.Delivery };
            foreach (DayPhase phase in expected)
            {
                Assert.IsTrue(Advance());
                Assert.AreEqual(phase, session.Days.Phase);
            }

            Assert.AreEqual(2, session.Days.Day);
        }

        [Test]
        public void OnlyTheCurrentPhaseCanBeCompleted()
        {
            foreach (DayPhase wrong in new[] { DayPhase.Preparation, DayPhase.Opening, DayPhase.EndOfDay, DayPhase.Night })
                Assert.IsFalse(session.Days.TryCompletePhase(wrong, out _));

            Assert.IsTrue(session.Days.TryCompletePhase(DayPhase.Delivery, out _));
            Assert.IsFalse(session.Days.TryCompletePhase(DayPhase.Delivery, out _), "a repeated request must not skip");
            Assert.AreEqual(DayPhase.Preparation, session.Days.Phase);
        }

        [Test]
        public void ListenerCannotAdvanceDuringATransition()
        {
            session.Days.PhaseEntered += phase => Assert.IsFalse(session.Days.TryCompletePhase(phase, out _));
            Assert.IsTrue(Advance());
            Assert.AreEqual(DayPhase.Preparation, session.Days.Phase);
        }

        [Test]
        public void DaysHaveNoLimitAndEachStartsExactlyOnce()
        {
            int started = 0;
            session.Days.DayStarted += _ => started++;

            for (int i = 0; i < 100 * DayPhases.Count; i++)
                Assert.IsTrue(Advance());

            Assert.AreEqual(101, session.Days.Day);
            Assert.AreEqual(100, started);
            Assert.IsTrue(session.State.Active);
        }

        [Test]
        public void BlockerStopsThePhaseWithAReason()
        {
            System.Func<string> blocker = () => "ยังมีลูกค้า";
            session.Days.AddBlocker(blocker);
            Assert.IsFalse(session.Days.TryCompletePhase(DayPhase.Delivery, out string reason));
            Assert.AreEqual("ยังมีลูกค้า", reason);

            session.Days.RemoveBlocker(blocker);
            Assert.IsTrue(Advance());
        }

        [Test]
        public void ActivitiesAreRejectedOutsideTheirPhaseWithAMessage()
        {
            Assert.IsFalse(session.TryPerform("write_scroll", out string message));
            Assert.AreEqual("ยังไม่สามารถเขียนคัมภีร์ได้ในช่วงเช้า", message);
            Assert.IsFalse(session.TryPerform("cook", out _));
            Assert.AreEqual(6, session.Energy.Current);

            AdvanceTo(DayPhase.Night);
            Assert.IsTrue(session.TryPerform("write_scroll", out _));
        }

        [Test]
        public void ActivitiesSpendEnergyAndStopWhenItRunsOut()
        {
            AdvanceTo(DayPhase.Preparation);
            for (int i = 0; i < 6; i++)
                Assert.IsTrue(session.TryPerform("cook", out _));

            Assert.IsFalse(session.TryPerform("cook", out string message));
            Assert.AreEqual("พลังงานไม่พอสำหรับต้มหม้อ", message);
            Assert.AreEqual(0, session.Energy.Current);
            Assert.IsFalse(session.Energy.TrySpend(-1));
        }

        [Test]
        public void EnergyRefillsOnlyAtTheNewDayAndDoesNotAccumulate()
        {
            AdvanceTo(DayPhase.Preparation);
            session.Energy.TrySpend(4);
            AdvanceTo(DayPhase.Night);
            Assert.AreEqual(2, session.Energy.Current);

            Advance();
            Assert.AreEqual(6, session.Energy.Current);

            AdvanceTo(DayPhase.Night);
            Advance();
            Assert.AreEqual(6, session.Energy.Current);
        }

        [Test]
        public void KitchenUpgradesRaiseTheMaximum()
        {
            Assert.IsFalse(session.Energy.TryUpgradeKitchen(session.Economy), "150 money is not enough");

            session.Economy.AddMoney(10000);
            session.Energy.TrySpend(2);
            Assert.IsTrue(session.Energy.TryUpgradeKitchen(session.Economy));
            Assert.AreEqual(9, session.Energy.Max);
            Assert.AreEqual(7, session.Energy.Current);
            Assert.AreEqual(9950, session.Economy.Money);

            Assert.IsTrue(session.Energy.TryUpgradeKitchen(session.Economy));
            Assert.IsTrue(session.Energy.TryUpgradeKitchen(session.Economy));
            Assert.AreEqual(16, session.Energy.Max);
            Assert.IsFalse(session.Energy.TryUpgradeKitchen(session.Economy));

            session.Energy.TrySpend(10);
            AdvanceTo(DayPhase.Night);
            Advance();
            Assert.AreEqual(16, session.Energy.Current);
        }

        [Test]
        public void ReputationZeroIsReportedOnce()
        {
            int reported = 0;
            session.Economy.ReputationDepleted += () => reported++;

            session.Economy.ChangeReputation(500);
            Assert.AreEqual(100, session.Economy.Reputation);
            session.Economy.ChangeReputation(-500);
            session.Economy.ChangeReputation(-1);

            Assert.AreEqual(0, session.Economy.Reputation);
            Assert.AreEqual(100, session.Economy.PeakReputation);
            Assert.AreEqual(1, reported);
        }

        [Test]
        public void GradeUsesThePrototypeFormula()
        {
            session.Economy.ChangeReputation(70);
            session.State.battles.wins = 10;
            session.Economy.AddMoney(100000);

            GameResult result = GameResult.From(session.State, config, GameOutcome.Win);
            Assert.AreEqual(180f, result.score);
            Assert.AreEqual("S", result.grade);
        }

        [Test]
        public void RecordRankingIsWinThenScoreThenDays()
        {
            var loss = new GameResult { outcome = GameOutcome.Lose, score = 150, daysPlayed = 90 };
            var win = new GameResult { outcome = GameOutcome.Win, score = 50, daysPlayed = 10 };

            Assert.IsTrue(win.IsBetterThan(loss));
            Assert.IsFalse(loss.IsBetterThan(win));
            Assert.IsTrue(new GameResult { score = 151, daysPlayed = 1 }.IsBetterThan(loss));
            Assert.IsTrue(new GameResult { score = 150, daysPlayed = 91 }.IsBetterThan(loss));
            Assert.IsFalse(new GameResult { score = 150, daysPlayed = 90 }.IsBetterThan(loss));
            Assert.IsTrue(loss.IsBetterThan(null));
        }
    }
}
