using System.IO;
using NUnit.Framework;
using ThirtyDays.Core;
using ThirtyDays.Save;
using UnityEngine;

namespace ThirtyDays.Tests
{
    public class SaveTests
    {
        private GameConfig config;
        private string folder;
        private SaveManager saves;

        private string RunPath => Path.Combine(folder, "run.json");

        [SetUp]
        public void SetUp()
        {
            config = ScriptableObject.CreateInstance<GameConfig>();
            config.customersBase = 0; // these tests walk through Opening without serving anyone
            config.customersRandomExtra = 0;
            config.reputationPerExtraCustomer = 100000;
            folder = Path.Combine(Path.GetTempPath(), "thirtydays-tests", Path.GetRandomFileName());
            saves = new SaveManager(folder, config);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(config);
            if (Directory.Exists(folder))
                Directory.Delete(folder, true);
        }

        // Puts a value in every section.
        private RunState FullRun()
        {
            var session = new GameSession(RunState.CreateNew(config), config);
            session.Economy.AddMoney(1234);
            session.Economy.ChangeReputation(50);
            session.Economy.ChangeReputation(-20);
            session.Energy.TryUpgradeKitchen(session.Economy);
            for (int i = 0; i < 9; i++)
                session.Days.TryCompletePhase(session.Days.Phase, out _);
            session.Energy.TrySpend(5);

            RunState run = session.State;
            run.shopLevel = 2;
            run.inventory.materials.Add(new Stack { id = "meat", count = 3 });
            run.inventory.warehouse.Add(new Stack { id = "stew", count = 2 });
            run.inventory.shelf.Add(new Stack { id = "bread", count = 1 });
            run.inventory.ink.Add(new Stack { id = "rare", count = 4 });
            run.spellbook.ownedTomes.Add("dmg_1");
            run.spellbook.studyingTome = "shield_2";
            run.spellbook.studyNightsLeft = 1;
            run.spellbook.learnedSpells.Add("heal_1");
            run.spellbook.customNames.Add(new SpellName { spellId = "dmg_fire", name = "ลูกไฟของฉัน" });
            run.spellbook.mastery.Add(new SpellMastery { key = "dmg_fire", bestAccuracy = 0.875f });
            run.records.knownRecipes.Add("stew");
            run.records.experiments.Add(new Experiment { ingredients = { "meat", "water" }, result = "mush", times = 2 });
            run.records.lastPot.Add("meat");
            run.records.seenMonsters.Add("harpy");
            run.vendors.Add(new VendorRelation { vendorId = "food", affinity = 4, purchases = 17, talkedToday = true });
            run.party.active = true;
            run.party.fightDay = 3;
            run.party.boss = true;
            run.party.mainParty = true;
            run.party.accepted = true;
            run.party.hint = "ตัวใหญ่สีแดง";
            run.party.monsterIds.Add("dragon");
            run.party.members.Add(new PartyMember
            {
                name = "บอร์ก",
                spells = { new ScrollSpell { type = "dmg", element = "water", tier = 1, ink = 2, accuracy = 0.66f, name = "คลื่น" } }
            });
            run.battles.wins = 5;
            run.battles.losses = 2;
            run.battles.mainPartyWins = 1;
            run.battles.mainPartyLosses = 1;
            run.flags.Add("evt001_seen");
            return run;
        }

        [Test]
        public void EverythingSurvivesASaveAndLoad()
        {
            RunState run = FullRun();
            Assert.AreEqual(DayPhase.Night, run.Phase);
            Assert.IsTrue(saves.SaveRun(run));

            Assert.AreEqual(LoadStatus.Ok, new SaveManager(folder, config).LoadRun(out RunState loaded));
            Assert.AreEqual(JsonUtility.ToJson(run), JsonUtility.ToJson(loaded));
            Assert.AreEqual(2, loaded.Day);
            Assert.AreEqual(DayPhase.Night, loaded.Phase);
            Assert.AreEqual(4, loaded.Energy, "loading must not refill energy");
            Assert.AreEqual("คลื่น", loaded.party.members[0].spells[0].name);
        }

        [Test]
        public void MissingFileIsReported()
        {
            Assert.AreEqual(LoadStatus.Missing, saves.LoadRun(out RunState run));
            Assert.IsNull(run);
            Assert.IsFalse(saves.CanContinue());
            Assert.IsNull(saves.LoadBest());
        }

        [TestCase("not json at all")]
        [TestCase("")]
        [TestCase("{}")]
        [TestCase("{\"version\":1}")]
        [TestCase("{\"version\":1,\"run\":{\"day\":3,\"phase\":9}}")]
        [TestCase("{\"version\":1,\"run\":{\"day\":3,\"money\":-5}}")]
        [TestCase("{\"version\":1,\"run\":{\"day\":")]
        public void BadFilesAreReportedNotThrown(string content)
        {
            Directory.CreateDirectory(folder);
            File.WriteAllText(RunPath, content);

            Assert.AreEqual(LoadStatus.Corrupted, saves.LoadRun(out RunState run));
            Assert.IsNull(run);
        }

        [Test]
        public void BackupIsUsedWhenTheMainFileBreaks()
        {
            RunState run = FullRun();
            saves.SaveRun(run);
            saves.SaveRun(run);
            File.WriteAllText(RunPath, "garbage");

            Assert.AreEqual(LoadStatus.Recovered, saves.LoadRun(out RunState loaded));
            Assert.AreEqual(run.Money, loaded.Money);
        }

        [Test]
        public void NewerFileIsNotReplacedByTheBackup()
        {
            saves.SaveRun(FullRun());
            saves.SaveRun(FullRun());
            File.WriteAllText(RunPath, "{\"version\":99,\"run\":{\"day\":1}}");

            Assert.AreEqual(LoadStatus.Incompatible, saves.LoadRun(out RunState run));
            Assert.IsNull(run);
        }

        [Test]
        public void MissingFieldsGetDefaultsAndRangesAreRepaired()
        {
            Directory.CreateDirectory(folder);
            File.WriteAllText(RunPath, "{\"version\":1,\"run\":{\"day\":7,\"active\":true,\"reputation\":900,\"energy\":99}}");

            Assert.AreEqual(LoadStatus.Ok, saves.LoadRun(out RunState run));
            Assert.AreEqual(100, run.Reputation);
            Assert.AreEqual(6, run.Energy);
            Assert.AreEqual(1, run.KitchenLevel);
            Assert.IsNotNull(run.inventory.shelf);
            Assert.IsNotNull(run.party.members);
        }

        [Test]
        public void RecordsKeepOnlyTheBestAndSurviveDeletingTheRun()
        {
            var good = new GameResult { outcome = GameOutcome.Lose, score = 80, daysPlayed = 12, grade = "C", shopLevel = 2 };
            Assert.IsTrue(saves.SubmitResult(good));
            Assert.IsFalse(saves.SubmitResult(new GameResult { score = 10, daysPlayed = 2 }));

            saves.SaveRun(FullRun());
            saves.DeleteRun();

            Assert.AreEqual(LoadStatus.Missing, saves.LoadRun(out _));
            Assert.AreEqual(80f, saves.LoadBest().score);
        }
    }
}
