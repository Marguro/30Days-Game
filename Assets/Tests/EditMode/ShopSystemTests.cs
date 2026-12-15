using NUnit.Framework;
using ThirtyDays.Core;
using UnityEngine;

namespace ThirtyDays.Tests
{
    public class ShopSystemTests
    {
        private GameConfig config;
        private RunState run;
        private GameSession session;
        private ShopSystem shop;

        [SetUp]
        public void SetUp()
        {
            config = ScriptableObject.CreateInstance<GameConfig>();
            config.customersBase = 0; // these tests walk through Opening without serving anyone
            config.customersRandomExtra = 0;
            config.reputationPerExtraCustomer = 100000;
            config.startPhase = DayPhase.Preparation;
            foreach (string id in new[] { "a", "b", "c" })
            {
                var product = ScriptableObject.CreateInstance<ProductDefinition>();
                product.id = id;
                product.displayName = id;
                config.products.Add(product);
            }

            run = RunState.CreateNew(config);
            session = new GameSession(run, config);
            shop = session.Shop;
        }

        [TearDown]
        public void TearDown()
        {
            foreach (ProductDefinition product in config.products)
                Object.DestroyImmediate(product);

            Object.DestroyImmediate(config);
        }

        private void Store(string id, int count) => Stacks.Add(run.inventory.warehouse, id, count);

        [Test]
        public void CapacityFollowsTheShopLevel()
        {
            Assert.AreEqual(1, shop.Level);
            Assert.AreEqual(10, shop.Capacity);

            run.shopLevel = 2;
            Assert.AreEqual(16, shop.Capacity);
            run.shopLevel = 3;
            Assert.AreEqual(24, shop.Capacity);
        }

        [Test]
        public void StockingMovesGoodsFromTheWarehouseToTheShelf()
        {
            Store("a", 5);

            Assert.IsTrue(shop.TryStock("a", 3, out string message));
            Assert.IsNull(message);
            Assert.AreEqual(3, shop.OnShelf("a"));
            Assert.AreEqual(2, shop.InStorage("a"));
            Assert.AreEqual(3, shop.Used);
        }

        [Test]
        public void StockingIsLimitedByWhatTheWarehouseHolds()
        {
            Store("a", 2);

            Assert.IsTrue(shop.TryStock("a", 5, out _));
            Assert.AreEqual(2, shop.OnShelf("a"));
            Assert.AreEqual(0, shop.InStorage("a"));
            Assert.AreEqual(0, run.inventory.warehouse.Count, "empty stacks are removed");
        }

        [Test]
        public void StockingIsLimitedByTheCapacity()
        {
            Store("a", 12);

            Assert.IsTrue(shop.TryStock("a", 12, out _));
            Assert.AreEqual(10, shop.OnShelf("a"));
            Assert.AreEqual(2, shop.InStorage("a"));

            Assert.IsFalse(shop.TryStock("a", 1, out string message));
            Assert.AreEqual("ชั้นวางเต็ม", message);
        }

        [Test]
        public void StockingWithNothingToStockExplains()
        {
            Assert.IsFalse(shop.TryStock("a", 1, out string message));
            Assert.AreEqual("ไม่มีของในคลัง", message);

            Assert.IsFalse(shop.TryStock("nope", 1, out message));
            Assert.AreEqual("ไม่พบสินค้า", message);
        }

        [Test]
        public void UnstockingReturnsGoodsToTheWarehouse()
        {
            Store("a", 4);
            shop.TryStock("a", 4, out _);

            Assert.IsTrue(shop.TryUnstock("a", 3, out _));
            Assert.AreEqual(1, shop.OnShelf("a"));
            Assert.AreEqual(3, shop.InStorage("a"));

            Assert.IsFalse(shop.TryUnstock("b", 1, out string message));
            Assert.AreEqual("ไม่มีของบนชั้น", message);
        }

        [Test]
        public void FillAllStocksInProductOrderUntilFull()
        {
            Store("b", 8);
            Store("a", 4);
            Store("c", 5);

            Assert.IsTrue(shop.StockAll(out string message));
            Assert.AreEqual("เติมชั้น +10", message);
            Assert.AreEqual(4, shop.OnShelf("a"));
            Assert.AreEqual(6, shop.OnShelf("b"));
            Assert.AreEqual(0, shop.OnShelf("c"));
            Assert.AreEqual(2, shop.InStorage("b"));

            Assert.IsFalse(shop.StockAll(out message));
            Assert.AreEqual("ชั้นวางเต็ม", message);
        }

        [Test]
        public void FillAllWithAnEmptyWarehouseExplains()
        {
            Assert.IsFalse(shop.StockAll(out string message));
            Assert.AreEqual("ไม่มีของในคลัง", message);
        }

        [Test]
        public void TheShelfCanOnlyBeChangedInTheAllowedPhases()
        {
            Store("a", 3);
            Assert.IsTrue(shop.CanStock(out _), "Preparation");

            session.Days.TryCompletePhase(DayPhase.Preparation, out _);
            Assert.IsTrue(shop.CanStock(out _), "Opening");

            session.Days.TryCompletePhase(DayPhase.Opening, out _);
            Assert.IsFalse(shop.TryStock("a", 1, out string message), "End of day");
            Assert.AreEqual("ยังไม่สามารถจัดชั้นวางได้ในช่วงปลายวัน", message);
            Assert.AreEqual(0, shop.OnShelf("a"));
        }

        [Test]
        public void UpgradingCostsMoneyAndRaisesTheCapacity()
        {
            session.Economy.AddMoney(400);
            Assert.AreEqual(550, session.Economy.Money);
            Assert.AreEqual(250, shop.UpgradeCost);

            Assert.IsTrue(shop.TryUpgrade(out string message));
            Assert.AreEqual("ขยายร้านแล้ว!", message);
            Assert.AreEqual(2, shop.Level);
            Assert.AreEqual(16, shop.Capacity);
            Assert.AreEqual(300, session.Economy.Money);
            Assert.AreEqual(600, shop.UpgradeCost);
        }

        [Test]
        public void UpgradingWithTooLittleMoneyChangesNothing()
        {
            Assert.AreEqual(150, session.Economy.Money);

            Assert.IsFalse(shop.TryUpgrade(out string message));
            Assert.AreEqual("เงินไม่พอสำหรับขยายร้าน", message);
            Assert.AreEqual(1, shop.Level);
            Assert.AreEqual(150, session.Economy.Money);
        }

        [Test]
        public void TheHighestLevelCannotBeUpgraded()
        {
            session.Economy.AddMoney(5000);
            run.shopLevel = 3;

            Assert.IsTrue(shop.IsMaxLevel);
            Assert.AreEqual(0, shop.UpgradeCost);
            Assert.IsFalse(shop.TryUpgrade(out string message));
            Assert.AreEqual("ร้านอยู่ระดับสูงสุดแล้ว", message);
            Assert.AreEqual(5150, session.Economy.Money);
        }

        [Test]
        public void UpgradingIsOnlyAllowedInPreparation()
        {
            session.Economy.AddMoney(1000);
            session.Days.TryCompletePhase(DayPhase.Preparation, out _);

            Assert.IsFalse(shop.TryUpgrade(out string message));
            Assert.AreEqual("ยังไม่สามารถขยายร้านได้ในช่วงเปิดร้าน", message);
            Assert.AreEqual(1, shop.Level);
            Assert.AreEqual(1150, session.Economy.Money);
        }

        [Test]
        public void ChangesTellTheSession()
        {
            int changes = 0;
            session.Changed += () => changes++;
            Store("a", 2);

            shop.TryStock("a", 1, out _);
            Assert.Greater(changes, 0);

            changes = 0;
            shop.TryStock("a", 1, out _);
            shop.TryUnstock("a", 1, out _);
            Assert.AreEqual(2, changes);
        }

        [Test]
        public void NothingChangesAfterTheRunEnded()
        {
            Store("a", 2);
            run.active = false;

            Assert.IsFalse(shop.TryStock("a", 1, out _));
            Assert.IsFalse(shop.TryUpgrade(out _));
            Assert.AreEqual(2, shop.InStorage("a"));
        }
    }
}
