using System.Collections.Generic;
using NUnit.Framework;
using ThirtyDays.Core;
using ThirtyDays.Shop;
using UnityEngine;

namespace ThirtyDays.Tests
{
    public class ShelfLayoutTests
    {
        private static Stack Item(string id, int count) => new Stack { id = id, count = count };

        [Test]
        public void ItemsAreDealtOutOneUnitAtATime()
        {
            var layout = ShelfLayout.Distribute(new List<Stack> { Item("a", 2), Item("b", 3) }, 3, 12);

            Assert.AreEqual(new[] { "a", "b" }, layout[0]);
            Assert.AreEqual(new[] { "a", "b" }, layout[1]);
            Assert.AreEqual(new[] { "b" }, layout[2]);
        }

        [Test]
        public void ASingleUnitHoldsEverythingInOrder()
        {
            var layout = ShelfLayout.Distribute(new List<Stack> { Item("a", 1), Item("b", 2) }, 1, 12);
            Assert.AreEqual(new[] { "a", "b", "b" }, layout[0]);
        }

        [Test]
        public void ItemsBeyondTheSlotsAreNotShown()
        {
            var layout = ShelfLayout.Distribute(new List<Stack> { Item("a", 30) }, 2, 12);

            Assert.AreEqual(12, layout[0].Count);
            Assert.AreEqual(12, layout[1].Count);
        }

        [Test]
        public void EmptyAndBrokenShelvesGiveEmptyUnits()
        {
            Assert.AreEqual(0, ShelfLayout.Distribute(new List<Stack>(), 0, 12).Length);
            Assert.AreEqual(0, ShelfLayout.Distribute(null, -1, 12).Length);

            var layout = ShelfLayout.Distribute(
                new List<Stack> { null, Item("", 3), Item("a", 0), Item("b", -2) }, 2, 12);
            Assert.AreEqual(0, layout[0].Count);
            Assert.AreEqual(0, layout[1].Count);
        }
    }
}
