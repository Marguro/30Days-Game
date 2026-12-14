using System.Collections;
using System.IO;
using NUnit.Framework;
using ThirtyDays.Core;
using ThirtyDays.Flow;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace ThirtyDays.Tests
{
    /// <summary>Plays the Main scene through its real buttons.</summary>
    public class MainSceneTests
    {
        private string folder;
        private GameManager game;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            folder = Path.Combine(Path.GetTempPath(), "thirtydays-tests", Path.GetRandomFileName());
            GameManager.SaveDirectoryOverride = folder;
            yield return Reopen();
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            yield return SceneManager.LoadSceneAsync("Main");
            GameManager.SaveDirectoryOverride = null;
            if (Directory.Exists(folder))
                Directory.Delete(folder, true);
        }

        // The same as closing the game and opening it again.
        private IEnumerator Reopen()
        {
            yield return SceneManager.LoadSceneAsync("Main");
            yield return null;
            game = Object.FindAnyObjectByType<GameManager>();
        }

        private static Transform Find(string path)
        {
            Transform found = GameObject.Find("UI").transform.Find(path);
            Assert.IsNotNull(found, path);
            return found;
        }

        private static string Text(string path) => Find(path).GetComponent<TMP_Text>().text;

        private static Button ButtonAt(string path) => Find(path).GetComponent<Button>();

        private static void Click(string path)
        {
            Button button = ButtonAt(path);
            Assert.IsTrue(button.gameObject.activeInHierarchy && button.interactable, path + " can't be pressed");
            button.onClick.Invoke();
        }

        private IEnumerator PressPhaseButton()
        {
            Click("PhaseAction/Content/PhaseButton");
            yield return new WaitForSecondsRealtime(game.Config.advanceCooldownSeconds + 0.05f);
        }

        [UnityTest]
        public IEnumerator FirstLaunchShowsTheMenuWithoutASaveOrRecord()
        {
            Assert.AreEqual(GameState.MainMenu, game.State);
            Assert.IsFalse(ButtonAt("MainMenu/Content/ContinueButton").interactable);
            Assert.AreEqual("ยังไม่มีสถิติ", Text("MainMenu/Content/Best"));
            Assert.IsFalse(Find("HUD/Content").gameObject.activeSelf);
            yield return null;
        }

        [UnityTest]
        public IEnumerator FiveDaysThroughTheButtons()
        {
            Click("MainMenu/Content/NewGameButton");
            Assert.AreEqual("วันที่ 1", Text("HUD/Content/Bar/Day"));
            Assert.AreEqual("ส่งมอบ", Text("HUD/Content/Bar/Phase"));
            Assert.AreEqual("พลังงาน 6/6", Text("HUD/Content/Bar/Energy"));

            string[] phases = { "ส่งมอบ", "เตรียมร้าน", "เปิดร้าน", "ปลายวัน", "ค่ำ" };
            for (int day = 1; day <= 5; day++)
            {
                for (int phase = 0; phase < phases.Length; phase++)
                {
                    Assert.AreEqual($"วันที่ {day}", Text("HUD/Content/Bar/Day"));
                    Assert.AreEqual(phases[phase], Text("HUD/Content/Bar/Phase"));
                    Assert.AreEqual(game.Config.phases[phase].actionLabel, Text("PhaseAction/Content/PhaseButton/Label"));
                    Assert.AreEqual(phase == 4, ButtonAt("Activities/Content/Area/write_scroll").interactable);

                    if (phase == 1)
                    {
                        Click("Activities/Content/Area/cook");
                        Assert.AreEqual("พลังงาน 5/6", Text("HUD/Content/Bar/Energy"));
                    }

                    yield return PressPhaseButton();
                }
            }

            Assert.AreEqual("วันที่ 6", Text("HUD/Content/Bar/Day"));
            Assert.AreEqual("พลังงาน 6/6", Text("HUD/Content/Bar/Energy"));
        }

        [UnityTest]
        public IEnumerator DoublePressAdvancesOnce()
        {
            game.NewGame();
            Button button = ButtonAt("PhaseAction/Content/PhaseButton");
            button.onClick.Invoke();
            button.onClick.Invoke();
            button.onClick.Invoke();
            Assert.AreEqual(DayPhase.Preparation, game.Session.Days.Phase);
            yield return null;
        }

        [UnityTest]
        public IEnumerator BlockedActivityExplainsWhy()
        {
            game.NewGame();
            Assert.IsFalse(game.PerformActivity("write_scroll"));
            yield return null;
            Assert.AreEqual("ยังไม่สามารถเขียนคัมภีร์ได้ในช่วงเช้า", Text("Message/Content/Text"));
        }

        [UnityTest]
        public IEnumerator ContinueRestoresANightWithScrolls()
        {
            game.NewGame();
            for (int i = 0; i < 4; i++)
            {
                if (game.Session.Days.Phase == DayPhase.Preparation)
                    game.PerformActivity("cook");
                yield return PressPhaseButton();
            }

            game.Session.State.party.active = true;
            game.Session.State.party.members.Add(new PartyMember { name = "อาเรน", spells = { new ScrollSpell { name = "X" } } });
            game.Session.Economy.AddMoney(7);
            yield return null;

            yield return Reopen();
            Assert.IsTrue(ButtonAt("MainMenu/Content/ContinueButton").interactable);
            Click("MainMenu/Content/ContinueButton");

            Assert.AreEqual(GameState.Playing, game.State);
            Assert.AreEqual(DayPhase.Night, game.Session.Days.Phase);
            Assert.AreEqual(5, game.Session.Energy.Current);
            Assert.AreEqual(157, game.Session.Economy.Money);
            Assert.AreEqual("X", game.Session.State.party.members[0].spells[0].name);
        }

        [UnityTest]
        public IEnumerator LosingAllReputationShowsTheResultAtOnce()
        {
            game.NewGame();
            int overs = 0;
            game.StateChanged += state => overs += state == GameState.GameOver ? 1 : 0;

            game.Session.Economy.ChangeReputation(-30);
            game.Session.Economy.ChangeReputation(-30);

            Assert.AreEqual(GameState.GameOver, game.State);
            Assert.AreEqual(1, overs);
            Assert.IsTrue(Find("GameResult/Content").gameObject.activeSelf);
            Assert.IsFalse(Find("PhaseAction/Content").gameObject.activeSelf);
            Assert.IsFalse(game.AdvancePhase(DayPhase.Delivery));
            Assert.IsFalse(game.PerformActivity("town"));
            Assert.IsFalse(game.RequestEnding("x"));
            StringAssert.Contains("วันที่เล่น: 1", Text("GameResult/Content/Stats"));
            StringAssert.Contains("ผล: แพ้", Text("GameResult/Content/Stats"));
            StringAssert.Contains("ระดับร้าน: 1", Text("GameResult/Content/Stats"));
            StringAssert.Contains("เกรดร้าน: C", Text("GameResult/Content/Stats"));

            Click("GameResult/Content/MenuButton");
            Assert.AreEqual(GameState.MainMenu, game.State);
            Assert.IsFalse(ButtonAt("MainMenu/Content/ContinueButton").interactable, "a lost run can't be continued");
            StringAssert.Contains("สถิติดีที่สุด", Text("MainMenu/Content/Best"));
            yield return null;
        }

        [UnityTest]
        public IEnumerator NewGameAfterAResultStartsCleanAndKeepsTheRecord()
        {
            game.NewGame();
            game.Session.Economy.AddMoney(5000);
            game.Session.State.records.knownRecipes.Add("stew");
            game.Session.Energy.TryUpgradeKitchen(game.Session.Economy);
            Assert.IsTrue(game.RequestEnding("test"));
            Assert.AreEqual(GameState.Ending, game.State);

            Click("GameResult/Content/NewGameButton");

            Assert.AreEqual(GameState.Playing, game.State);
            Assert.AreEqual(150, game.Session.Economy.Money);
            Assert.AreEqual(1, game.Session.State.KitchenLevel);
            Assert.AreEqual(0, game.Session.State.records.knownRecipes.Count);
            Assert.AreEqual(GameOutcome.Win, game.Best.outcome);
            yield return null;
        }

        [UnityTest]
        public IEnumerator AConfiguredEventCanWinTheRun()
        {
            var gameEvent = ScriptableObject.CreateInstance<Events.GameEvent>();
            gameEvent.id = "test_win";
            gameEvent.endsRunAsWin = true;
            gameEvent.timing = Events.EventTiming.ValueChanged;
            gameEvent.conditions.groups.Add(new Events.ConditionGroup
            {
                conditions = { new Events.Condition { type = Events.ConditionType.Money, value = 1000 } }
            });

            game.Config.events.Add(gameEvent);
            try
            {
                game.NewGame();
                yield return null;
                Assert.AreEqual(GameState.Playing, game.State);

                game.Session.Economy.AddMoney(5000);
                yield return null;

                Assert.AreEqual(GameState.Ending, game.State);
                Assert.AreEqual("test_win", game.Result.endingId);
                Assert.IsTrue(Find("GameResult/Content").gameObject.activeSelf);
            }
            finally
            {
                game.Config.events.Remove(gameEvent);
                Object.Destroy(gameEvent);
            }
        }

        [UnityTest]
        public IEnumerator HudCountsDownToAnEvent()
        {
            var gameEvent = ScriptableObject.CreateInstance<Events.GameEvent>();
            gameEvent.id = "test_countdown";
            gameEvent.countdownDays = 2;
            gameEvent.countdownLabel = "บอสจะมา";
            gameEvent.conditions.groups.Add(new Events.ConditionGroup
            {
                conditions = { new Events.Condition { type = Events.ConditionType.Day, value = 1 } }
            });

            game.Config.events.Add(gameEvent);
            try
            {
                game.NewGame();
                yield return null;
                Assert.AreEqual("บอสจะมาในอีก 2 วัน", Text("HUD/Content/Countdown"));

                string[] expected = { "บอสจะมาในอีก 1 วัน", "บอสจะมาวันนี้", "" };
                foreach (string text in expected)
                {
                    for (int i = 0; i < DayPhases.Count; i++)
                        yield return PressPhaseButton();
                    Assert.AreEqual(text, Text("HUD/Content/Countdown"));
                }
            }
            finally
            {
                game.Config.events.Remove(gameEvent);
                Object.Destroy(gameEvent);
            }
        }

        [UnityTest]
        public IEnumerator CorruptedSaveStaysInTheMenuAndNewGameKeepsACopy()
        {
            Directory.CreateDirectory(folder);
            File.WriteAllText(Path.Combine(folder, "run.json"), "broken");
            yield return Reopen();

            Assert.IsFalse(ButtonAt("MainMenu/Content/ContinueButton").interactable);
            Assert.IsFalse(game.ContinueGame());
            Assert.AreEqual(GameState.MainMenu, game.State);

            Click("MainMenu/Content/NewGameButton");
            Assert.AreEqual(GameState.Playing, game.State);
            Assert.IsTrue(File.Exists(Path.Combine(folder, "run.json.unreadable")));
        }
    }
}
