using System.IO;
using NUnit.Framework;
using ThirtyDays.Core;
using ThirtyDays.Save;
using UnityEngine;

namespace ThirtyDays.Tests
{
    public class SaveSlotTests
    {
        private GameConfig config;
        private string folder;
        private SaveManager saves;

        [SetUp]
        public void SetUp()
        {
            config = ScriptableObject.CreateInstance<GameConfig>();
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

        private RunState Run(int money)
        {
            var session = new GameSession(RunState.CreateNew(config), config);
            session.Economy.AddMoney(money - session.Economy.Money);
            return session.State;
        }

        private string SlotPath(int slot) => Path.Combine(folder, $"slot{slot}.json");

        [Test]
        public void SlotsAreSeparate()
        {
            saves.Save(1, Run(200));
            saves.Save(2, Run(300));
            saves.SaveRun(Run(400));

            Assert.AreEqual(200, saves.Info(1).money);
            Assert.AreEqual(300, saves.Info(2).money);
            Assert.AreEqual(400, saves.Info(SaveManager.AutoSlot).money);
            Assert.IsTrue(saves.Info(3).IsEmpty);
            Assert.AreEqual(LoadStatus.Ok, saves.Load(2, out RunState loaded));
            Assert.AreEqual(300, loaded.Money);
        }

        [Test]
        public void TheSlotListFollowsEverySaveAndDelete()
        {
            Assert.IsTrue(saves.Info(1).IsEmpty);
            saves.Save(1, Run(200));
            Assert.AreEqual(200, saves.Info(1).money);
            Assert.AreEqual(1, saves.Info(1).day);
            Assert.IsTrue(saves.Info(1).savedAt.HasValue);

            saves.Save(1, Run(250));
            Assert.AreEqual(250, saves.Info(1).money);

            saves.Delete(1);
            Assert.IsTrue(saves.Info(1).IsEmpty);
        }

        [Test]
        public void ABrokenSlotDoesNotAffectTheOthersAndIsKeptWhenWrittenOver()
        {
            saves.Save(2, Run(300));
            File.WriteAllText(SlotPath(1), "garbage");
            var fresh = new SaveManager(folder, config);

            Assert.AreEqual(LoadStatus.Corrupted, fresh.Info(1).status);
            Assert.IsTrue(fresh.Info(2).CanLoad);

            fresh.Save(1, Run(200));
            Assert.AreEqual("garbage", File.ReadAllText(SlotPath(1) + ".unreadable"));
            Assert.AreEqual(200, fresh.Info(1).money);
        }

        [Test]
        public void ASaveFromBeforeSlotsHasNoTimeButLoads()
        {
            Directory.CreateDirectory(folder);
            File.WriteAllText(Path.Combine(folder, "run.json"),
                "{\"version\":1,\"run\":{\"day\":4,\"active\":true,\"reputation\":20}}");

            SaveSlotInfo info = saves.Info(SaveManager.AutoSlot);
            Assert.IsTrue(info.CanLoad);
            Assert.AreEqual(4, info.day);
            Assert.IsNull(info.savedAt);
        }

        [Test]
        public void FilesAreWrittenWithoutPadding()
        {
            saves.Save(1, Run(200));

            StringAssert.DoesNotContain("\n", File.ReadAllText(SlotPath(1)));
        }
    }
}
