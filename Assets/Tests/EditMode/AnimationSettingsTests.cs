using System.Collections.Generic;
using NUnit.Framework;
using ThirtyDays.Presentation;

namespace ThirtyDays.Tests
{
    public class AnimationSettingsTests
    {
        private sealed class Memory : AnimationSettings.IStore
        {
            public readonly Dictionary<string, bool> values = new Dictionary<string, bool>();

            public bool Read(string key, bool fallback) => values.TryGetValue(key, out bool value) ? value : fallback;

            public void Write(string key, bool value) => values[key] = value;
        }

        private Memory memory;

        [SetUp]
        public void SetUp()
        {
            memory = new Memory();
            AnimationSettings.UseStore(memory);
        }

        [TearDown]
        public void TearDown() => AnimationSettings.UseStore(null);

        [Test]
        public void EverythingIsOnAtFirst()
        {
            Assert.IsTrue(AnimationSettings.Master);
            Assert.IsFalse(AnimationSettings.ReducedMotion);
            foreach (MotionKind kind in System.Enum.GetValues(typeof(MotionKind)))
                Assert.IsTrue(AnimationSettings.Allows(kind), kind.ToString());
        }

        [Test]
        public void TheMasterSwitchStopsEveryGroupAndKeepsTheirOwnChoices()
        {
            AnimationSettings.Set(MotionKind.Shake, false);
            AnimationSettings.Master = false;

            foreach (MotionKind kind in System.Enum.GetValues(typeof(MotionKind)))
                Assert.IsFalse(AnimationSettings.Allows(kind), kind.ToString());

            Assert.IsFalse(AnimationSettings.AllowsUiMovement);
            AnimationSettings.Master = true;
            Assert.IsTrue(AnimationSettings.Allows(MotionKind.Particles));
            Assert.IsFalse(AnimationSettings.Allows(MotionKind.Shake));
        }

        [Test]
        public void ReducedMotionKeepsOnlyUiFades()
        {
            AnimationSettings.ReducedMotion = true;

            Assert.IsTrue(AnimationSettings.Allows(MotionKind.Ui));
            Assert.IsFalse(AnimationSettings.AllowsUiMovement);
            Assert.IsFalse(AnimationSettings.Allows(MotionKind.Pages));
            Assert.IsFalse(AnimationSettings.Allows(MotionKind.Particles));
            Assert.IsFalse(AnimationSettings.Allows(MotionKind.Environment));
        }

        [Test]
        public void ChoicesAreWrittenToTheStoreAndAnnounced()
        {
            int changes = 0;
            void Count() => changes++;
            AnimationSettings.Changed += Count;

            AnimationSettings.Set(MotionKind.Pages, false);
            AnimationSettings.Changed -= Count;

            Assert.AreEqual(1, changes);
            Assert.IsFalse(memory.values["animation.1"]);
        }
    }
}
