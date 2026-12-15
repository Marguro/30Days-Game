using System;
using System.Collections.Generic;
using NUnit.Framework;
using ThirtyDays.Core;
using UnityEngine;

namespace ThirtyDays.Tests
{
    public class CustomerQueueTests
    {
        private GameConfig config;
        private readonly List<ProductDefinition> made = new List<ProductDefinition>();
        private RunState run;
        private GameSession session;
        private CustomerQueue customers;
        private ShopSummary? summary;

        [SetUp]
        public void SetUp()
        {
            config = ScriptableObject.CreateInstance<GameConfig>();
            config.startPhase = DayPhase.Preparation;
            config.customersRandomExtra = 0;
            config.foodChance = 1f;
            config.minQuantity = config.maxQuantity = 1;

            config.products.Add(Product("stew", ProductCategory.Food, 34));
            config.products.Add(Product("porridge", ProductCategory.Food, 30));
            config.products.Add(Product("heal", ProductCategory.Potion, 44));

            Start(RunState.CreateNew(config));
        }

        [TearDown]
        public void TearDown()
        {
            foreach (ProductDefinition product in made)
                UnityEngine.Object.DestroyImmediate(product);

            UnityEngine.Object.DestroyImmediate(config);
        }

        private ProductDefinition Product(string id, ProductCategory category, int price)
        {
            var product = ScriptableObject.CreateInstance<ProductDefinition>();
            product.id = id;
            product.displayName = id;
            product.category = category;
            product.sellPrice = price;
            made.Add(product);
            return product;
        }

        private void Start(RunState state)
        {
            run = state;
            session = new GameSession(run, config, new System.Random(1));
            customers = session.Customers;
            summary = null;
            customers.Closed += s => summary = s;
        }

        private void Shelf(string id, int count) => Stacks.Add(run.inventory.shelf, id, count);

        private void OpenShop() => Assert.IsTrue(session.Days.TryCompletePhase(DayPhase.Preparation, out _));

        // Lets time pass in small steps, like frames.
        private void Pass(float seconds)
        {
            for (float t = 0f; t < seconds - 0.001f; t += 0.05f)
                customers.Tick(0.05f);
        }

        private void PassUntil(Func<bool> done, float limit = 300f)
        {
            for (float t = 0f; t < limit && !done(); t += 0.05f)
                customers.Tick(0.05f);

            Assert.IsTrue(done(), "did not happen in " + limit + " seconds");
        }

        private ShopCustomer First => customers.InShop[0];

        [Test]
        public void NoCustomersOutsideOpening()
        {
            Pass(10f);
            Assert.AreEqual(0, customers.InShop.Count);
            Assert.AreEqual(0, customers.Waiting);
        }

        [Test]
        public void OpeningLinesUpCustomersBasedOnReputation()
        {
            // 3 + 30 / 10 = 6 customers, none in the shop yet.
            OpenShop();

            Assert.AreEqual(6, customers.Waiting);
            Assert.AreEqual(0, customers.InShop.Count);
        }

        [Test]
        public void TheCustomerCountGrowsWithReputationAndRandomExtra()
        {
            config.customersRandomExtra = 2;
            run.reputation = 55;
            Start(run);
            OpenShop();

            // 3 + 5 + (0..2)
            Assert.That(customers.Waiting, Is.InRange(8, 10));
        }

        [Test]
        public void CustomersWantTheConfiguredKindAndAmount()
        {
            config.foodChance = 0f;
            config.minQuantity = config.maxQuantity = 2;
            Start(RunState.CreateNew(config));
            OpenShop();
            Pass(0.1f);

            Assert.AreEqual(ProductCategory.Potion, First.request.wants);
            Assert.AreEqual(2, First.request.quantity);
        }

        [Test]
        public void CustomersComeInOneAfterAnother()
        {
            OpenShop();

            Pass(0.1f);
            Assert.AreEqual(1, customers.InShop.Count, "the first comes straight away");
            Assert.AreEqual(5, customers.Waiting);

            Pass(1.8f);
            Assert.AreEqual(2, customers.InShop.Count, "the next one 1.7 seconds later");
        }

        [Test]
        public void SeveralCustomersAreInTheShopAtOnce()
        {
            OpenShop();
            Pass(6f);

            Assert.GreaterOrEqual(customers.InShop.Count, 3);
        }

        [Test]
        public void ACustomerWalksToTheShelfAndThenBrowses()
        {
            OpenShop();
            Pass(3.3f);
            Assert.AreEqual(CustomerStage.Entering, First.stage);

            Pass(0.4f);
            Assert.AreEqual(CustomerStage.Browsing, First.stage);
            Assert.Less(First.stageTime, 0.3f, "the time at the shelf starts counting on arrival");
        }

        [Test]
        public void ACustomerTakesWhatTheyWantAfterLookingAndPays()
        {
            Shelf("stew", 3);
            OpenShop();
            int money = session.Economy.Money;
            PassUntil(() => customers.InShop.Count > 0 && First.stage == CustomerStage.Browsing);

            Pass(0.4f);
            Assert.IsFalse(First.bought, "still looking");

            Pass(0.3f);
            Assert.IsTrue(First.bought);
            Assert.AreEqual("stew", First.productId);
            Assert.AreEqual(1, First.boughtQuantity);
            Assert.AreEqual(CustomerStage.Leaving, First.stage);
            Assert.AreEqual(money + 34, session.Economy.Money);
            Assert.AreEqual(2, session.Shop.OnShelf("stew"));
            Assert.AreEqual(1, customers.Sold);
            Assert.AreEqual(34, customers.Income);
        }

        [Test]
        public void AQuantityOfTwoTakesTwoAndAShortStockSellsWhatThereIs()
        {
            config.minQuantity = config.maxQuantity = 2;
            Start(RunState.CreateNew(config));
            Shelf("stew", 3);
            OpenShop();
            int money = session.Economy.Money;

            PassUntil(() => customers.Sold == 1);
            Assert.AreEqual(money + 68, session.Economy.Money);
            Assert.AreEqual(1, session.Shop.OnShelf("stew"));

            // One left, two wanted: the sale still counts, for the one.
            PassUntil(() => customers.Sold == 2);
            Assert.AreEqual(money + 68 + 34, session.Economy.Money);
            Assert.AreEqual(0, session.Shop.OnShelf("stew"));
        }

        [Test]
        public void ACustomerOnlyTakesTheKindTheyWant()
        {
            Shelf("heal", 5);
            Shelf("stew", 1);
            Shelf("porridge", 1);
            OpenShop();
            PassUntil(() => customers.Sold == 2);

            Assert.AreEqual(5, session.Shop.OnShelf("heal"), "food customers never take a potion");
            Assert.AreEqual(0, session.Shop.OnShelf("stew") + session.Shop.OnShelf("porridge"));
        }

        [Test]
        public void WithoutWhatTheyWantACustomerWaitsThenLeavesAndCostsReputation()
        {
            Shelf("heal", 5);
            OpenShop();
            int reputation = session.Economy.Reputation;
            PassUntil(() => customers.InShop.Count > 0 && First.stage == CustomerStage.Browsing);

            Pass(2.0f);
            Assert.AreEqual(CustomerStage.Browsing, First.stage, "still hoping");

            Pass(0.3f);
            Assert.AreEqual(CustomerStage.Leaving, First.stage);
            Assert.IsFalse(First.bought);
            Assert.AreEqual(1, customers.Missed);
            Assert.AreEqual(reputation - 1, session.Economy.Reputation);
        }

        [Test]
        public void GoodsPutOnTheShelfWhileTheCustomerWaitsStillSell()
        {
            OpenShop();
            PassUntil(() => customers.InShop.Count > 0 && First.stage == CustomerStage.Browsing);
            Pass(1.0f);
            Assert.AreEqual(CustomerStage.Browsing, First.stage);

            Shelf("stew", 1);
            Pass(0.1f);

            Assert.IsTrue(First.bought);
            Assert.AreEqual(0, customers.Missed);
        }

        [Test]
        public void EveryThirdSaleAddsAReputationPoint()
        {
            Shelf("stew", 10);
            OpenShop();
            int reputation = session.Economy.Reputation;

            PassUntil(() => customers.Sold == 2);
            Assert.AreEqual(reputation, session.Economy.Reputation);
            PassUntil(() => customers.Sold == 3);
            Assert.AreEqual(reputation + 1, session.Economy.Reputation);
        }

        [Test]
        public void TheShopCannotBeClosedWhileCustomersAreComingOrInside()
        {
            OpenShop();

            Assert.IsFalse(session.Days.TryCompletePhase(DayPhase.Opening, out string reason));
            Assert.AreEqual("ยังมีลูกค้าอยู่ รอให้ลูกค้าออกจากร้านก่อน", reason);
            Assert.AreEqual(DayPhase.Opening, session.Days.Phase);
        }

        [Test]
        public void WhenTheLastCustomerLeavesTheDayEndsWithASummary()
        {
            Shelf("stew", 20);
            OpenShop();

            PassUntil(() => session.Days.Phase != DayPhase.Opening);

            Assert.AreEqual(DayPhase.EndOfDay, session.Days.Phase);
            Assert.IsNotNull(summary);
            Assert.AreEqual(6, summary.Value.sold);
            Assert.AreEqual(0, summary.Value.missed);
            Assert.AreEqual(6 * 34, summary.Value.income);
            Assert.AreEqual(2, summary.Value.reputationChange, "a point for each third sale");
            Assert.AreEqual("ปิดร้าน: ขายได้ 6 · พลาด 0 · รายได้ 204 · ชื่อเสียง +2", summary.Value.ToText());
            Assert.AreEqual(0, customers.InShop.Count);
            Assert.AreEqual(0, customers.Waiting);
        }

        [Test]
        public void AnEmptyShelfMissesEveryone()
        {
            OpenShop();
            PassUntil(() => session.Days.Phase != DayPhase.Opening);

            Assert.AreEqual(0, summary.Value.sold);
            Assert.AreEqual(6, summary.Value.missed);
            Assert.AreEqual(-6, summary.Value.reputationChange);
        }

        [Test]
        public void ANewOpeningStartsFresh()
        {
            OpenShop();
            PassUntil(() => session.Days.Phase != DayPhase.Opening);

            // End of day, Night, next Delivery, Preparation: then Opening starts.
            for (int i = 0; i < 4; i++)
                Assert.IsTrue(session.Days.TryCompletePhase(session.Days.Phase, out _));

            Assert.AreEqual(DayPhase.Opening, session.Days.Phase);
            Assert.AreEqual(0, customers.Sold);
            Assert.AreEqual(0, customers.Missed);
            Assert.AreEqual(0, customers.InShop.Count);
            Assert.Greater(customers.Waiting, 0);
        }

        [Test]
        public void TimeOnlyPassesWhenTicked()
        {
            OpenShop();
            customers.Tick(0f);
            customers.Tick(-1f);

            Assert.AreEqual(0, customers.InShop.Count);
            Assert.AreEqual(6, customers.Waiting);
        }

        [Test]
        public void StartingInTheOpeningPhaseStillBringsCustomers()
        {
            config.startPhase = DayPhase.Opening;
            Start(RunState.CreateNew(config));

            Assert.AreEqual(6, customers.Waiting);
        }

        [Test]
        public void ChangesAreAnnouncedButTheClockIsNot()
        {
            int changes = 0;
            session.Changed += () => changes++;
            OpenShop();
            changes = 0;

            customers.Tick(0.01f); // the first customer comes in
            Assert.AreEqual(1, changes);

            changes = 0;
            customers.Tick(0.01f);
            customers.Tick(0.01f);
            Assert.AreEqual(0, changes, "time passing alone does not cause a save");
        }

        [Test]
        public void ShopInProgressSurvivesSavingAndLoading()
        {
            Shelf("stew", 10);
            OpenShop();
            Pass(5.0f);
            int inShop = customers.InShop.Count;
            int waiting = customers.Waiting;
            Assert.GreaterOrEqual(inShop, 2);

            RunState loaded = JsonUtility.FromJson<RunState>(JsonUtility.ToJson(run));
            Start(loaded);

            Assert.AreEqual(inShop, customers.InShop.Count);
            Assert.AreEqual(waiting, customers.Waiting, "the line is not made again");
            Assert.AreEqual(run.shopDay.nextId, loaded.shopDay.nextId);

            PassUntil(() => session.Days.Phase != DayPhase.Opening);
            Assert.AreEqual(DayPhase.EndOfDay, session.Days.Phase);
            Assert.AreEqual(6, summary.Value.sold + summary.Value.missed);
        }

        [Test]
        public void ASaveFromBeforeCustomersExistedStillLoads()
        {
            string json = JsonUtility.ToJson(run).Replace("\"shopDay\"", "\"ignoredOldField\"");

            RunState loaded = JsonUtility.FromJson<RunState>(json);

            Assert.IsNotNull(loaded.shopDay);
            Assert.IsNotNull(loaded.shopDay.queue);
            Assert.IsNotNull(loaded.shopDay.inShop);
        }

        [Test]
        public void NothingHappensAfterTheRunEnded()
        {
            Shelf("stew", 3);
            OpenShop();
            run.active = false;

            Pass(10f);

            Assert.AreEqual(0, customers.InShop.Count);
            Assert.AreEqual(3, session.Shop.OnShelf("stew"));
        }

        [Test]
        public void LosingTheLastReputationEndsTheRun()
        {
            int depleted = 0;
            session.Economy.ReputationDepleted += () => depleted++;
            run.reputation = 1;
            OpenShop();

            PassUntil(() => customers.Missed >= 1);

            Assert.AreEqual(0, session.Economy.Reputation);
            Assert.AreEqual(1, depleted);
        }
    }
}
