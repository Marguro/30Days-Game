using System.Collections.Generic;
using NUnit.Framework;
using ThirtyDays.Core;
using UnityEngine;

namespace ThirtyDays.Tests
{
    public class TownSystemTests
    {
        private GameConfig config;
        private readonly List<ScriptableObject> made = new List<ScriptableObject>();
        private IngredientDefinition herb, meat, veg;
        private InkDefinition common, rare, legendary;
        private TomeDefinition tomeTwo, tomeThree;
        private VendorDefinition potion, food, inkVendor;
        private RunState run;
        private GameSession session;
        private TownSystem town;

        [SetUp]
        public void SetUp()
        {
            config = ScriptableObject.CreateInstance<GameConfig>();
            made.Add(config);
            config.startPhase = DayPhase.Preparation;
            config.startMoney = 1000;
            config.customersBase = 0;
            config.customersRandomExtra = 0;
            config.reputationPerExtraCustomer = 100000;

            herb = Ingredient("herbR", 10);
            meat = Ingredient("meat", 12);
            veg = Ingredient("veg", 6);
            common = Ink("common", 8, 0, 0);
            rare = Ink("rare", 22, 40, 0);
            legendary = Ink("legendary", 100, 80, 10);
            tomeTwo = Tome("dmg_2", 120, 20);
            tomeThree = Tome("dmg_3", 300, 50);

            potion = Vendor("potion", new[] { herb }, null, null);
            food = Vendor("food", new[] { meat, veg }, null, null);
            inkVendor = Vendor("ink", null, new[] { common, rare, legendary }, new[] { tomeTwo, tomeThree });
            config.vendors.AddRange(new[] { potion, food, inkVendor });

            Start(RunState.CreateNew(config));
        }

        [TearDown]
        public void TearDown()
        {
            foreach (ScriptableObject asset in made)
                Object.DestroyImmediate(asset);
        }

        private T Make<T>() where T : ScriptableObject
        {
            var asset = ScriptableObject.CreateInstance<T>();
            made.Add(asset);
            return asset;
        }

        private IngredientDefinition Ingredient(string id, int price)
        {
            var item = Make<IngredientDefinition>();
            item.id = id;
            item.displayName = id;
            item.basePrice = price;
            config.ingredients.Add(item);
            return item;
        }

        private InkDefinition Ink(string id, int price, int reputation, int closeness)
        {
            var ink = Make<InkDefinition>();
            ink.id = id;
            ink.displayName = id;
            ink.basePrice = price;
            ink.requiredPeakReputation = reputation;
            ink.requiredCloseness = closeness;
            config.inks.Add(ink);
            return ink;
        }

        private TomeDefinition Tome(string id, int price, int reputation)
        {
            var tome = Make<TomeDefinition>();
            tome.id = id;
            tome.displayName = id;
            tome.basePrice = price;
            tome.requiredPeakReputation = reputation;
            config.tomes.Add(tome);
            return tome;
        }

        private VendorDefinition Vendor(string id, IngredientDefinition[] ingredients, InkDefinition[] inks, TomeDefinition[] tomes)
        {
            var vendor = Make<VendorDefinition>();
            vendor.id = id;
            vendor.npcName = id;
            vendor.ingredients = new List<IngredientDefinition>(ingredients ?? new IngredientDefinition[0]);
            vendor.inks = new List<InkDefinition>(inks ?? new InkDefinition[0]);
            vendor.tomes = new List<TomeDefinition>(tomes ?? new TomeDefinition[0]);
            return vendor;
        }

        private void Start(RunState state)
        {
            run = state;
            session = new GameSession(run, config, new System.Random(1));
            town = session.Town;
        }

        private void Closeness(string vendorId, int value)
        {
            VendorRelation relation = run.vendors.Find(r => r.vendorId == vendorId);
            if (relation == null)
                run.vendors.Add(relation = new VendorRelation { vendorId = vendorId });

            relation.affinity = value;
        }

        [Test]
        public void PricesFollowClosenessWithTheRoundingOfThePrototype()
        {
            Assert.AreEqual(10, town.Price("potion", 10));

            Closeness("potion", 2);
            Assert.AreEqual(9, town.Price("potion", 10), "9.4");
            Assert.AreEqual(8, town.Price("potion", 9), "8.46");
            Assert.AreEqual(6, town.Price("potion", 6), "5.64 rounds back up to 6, like the prototype");

            Closeness("potion", 10);
            Assert.AreEqual(8, town.Price("potion", 12), "8.4");
            Assert.AreEqual(1, town.Price("potion", 1), "never below 1");
            Assert.AreEqual(30, town.DiscountPercent("potion"));
        }

        [Test]
        public void TheDiscountIsThreePercentPerPoint()
        {
            Closeness("food", 2);
            Assert.AreEqual(6, town.DiscountPercent("food"));
            Assert.AreEqual(0, town.DiscountPercent("nobody"));
        }

        [Test]
        public void ClosenessTiersStartAtTheConfiguredPoints()
        {
            Assert.AreEqual(0, config.AffinityTier(0));
            Assert.AreEqual(0, config.AffinityTier(2));
            Assert.AreEqual(1, config.AffinityTier(3));
            Assert.AreEqual(1, config.AffinityTier(6));
            Assert.AreEqual(2, config.AffinityTier(7));
            Assert.AreEqual(2, config.AffinityTier(10));
        }

        [Test]
        public void TalkingAddsClosenessOncePerVendorPerDay()
        {
            Assert.IsTrue(town.TryTalk("potion", out _));
            Assert.AreEqual(1, town.Affinity("potion"));
            Assert.IsTrue(town.HasTalkedToday("potion"));

            Assert.IsFalse(town.TryTalk("potion", out string message));
            Assert.AreEqual("วันนี้คุยแล้ว", message);
            Assert.AreEqual(1, town.Affinity("potion"));

            Assert.IsTrue(town.TryTalk("food", out _), "another vendor the same day");

            // Opening, End of day, Night, the next Delivery and Preparation.
            for (int i = 0; i < 4; i++)
                Assert.IsTrue(session.Days.TryCompletePhase(session.Days.Phase, out _));
            Assert.IsFalse(town.HasTalkedToday("potion"), "a new day");

            session.Days.TryCompletePhase(DayPhase.Delivery, out _);
            Assert.IsTrue(town.TryTalk("potion", out _));
            Assert.AreEqual(2, town.Affinity("potion"));
        }

        [Test]
        public void ClosenessNeverPassesTheMaximum()
        {
            Closeness("potion", 10);
            Assert.IsTrue(town.TryTalk("potion", out _));
            Assert.AreEqual(10, town.Affinity("potion"));
        }

        [Test]
        public void TalkingToAnUnknownStallIsRefused()
        {
            Assert.IsFalse(town.TryTalk("nope", out string message));
            Assert.AreEqual("ไม่พบแผงนี้", message);
        }

        [Test]
        public void BuyingTakesMoneyAndFillsTheBag()
        {
            int bag = town.Count(herb);

            PurchaseResult result = town.TryBuy(potion, herb, 5);

            Assert.IsTrue(result.Bought);
            Assert.AreEqual(50, result.spent);
            Assert.AreEqual(950, session.Economy.Money);
            Assert.AreEqual(bag + 5, town.Count(herb));
        }

        [Test]
        public void TooLittleMoneyBuysNothing()
        {
            session.Economy.TrySpendMoney(960);
            int bag = town.Count(herb);

            PurchaseResult result = town.TryBuy(potion, herb, 5);

            Assert.AreEqual(PurchaseOutcome.NotEnoughMoney, result.outcome);
            Assert.AreEqual("เงินไม่พอ", result.message);
            Assert.AreEqual(40, session.Economy.Money);
            Assert.AreEqual(bag, town.Count(herb));
            Assert.AreEqual(0, run.vendors.Find(r => r.vendorId == "potion")?.purchases ?? 0);
        }

        [Test]
        public void EveryFifthUnitBoughtMakesThePlayerCloser()
        {
            PurchaseResult first = town.TryBuy(potion, herb, 4);
            Assert.IsFalse(first.closenessRose);
            Assert.AreEqual(0, town.Affinity("potion"));

            PurchaseResult second = town.TryBuy(potion, herb, 1);
            Assert.IsTrue(second.closenessRose);
            Assert.AreEqual(1, town.Affinity("potion"));

            PurchaseResult third = town.TryBuy(potion, herb, 5);
            Assert.IsTrue(third.closenessRose);
            Assert.AreEqual(2, town.Affinity("potion"), "10 units in all");
        }

        [Test]
        public void ABigPurchaseCanRaiseClosenessMoreThanOnceButNotPastTheMaximum()
        {
            Closeness("potion", 9);

            PurchaseResult result = town.TryBuy(potion, herb, 15);

            Assert.IsTrue(result.closenessRose);
            Assert.AreEqual(10, town.Affinity("potion"));
            Assert.IsFalse(town.TryBuy(potion, herb, 5).closenessRose, "already at the top");
        }

        [Test]
        public void TheNewPriceAppliesToTheNextPurchase()
        {
            town.TryBuy(potion, herb, 10);
            Assert.AreEqual(2, town.Affinity("potion"));
            int money = session.Economy.Money;

            town.TryBuy(potion, herb, 1);

            Assert.AreEqual(money - 9, session.Economy.Money);
        }

        [Test]
        public void ClosenessWithOneVendorDoesNothingForAnother()
        {
            town.TryBuy(potion, herb, 10);
            Assert.AreEqual(10, town.Price("food", 10));
        }

        [Test]
        public void AStallOnlySellsItsOwnGoods()
        {
            PurchaseResult result = town.TryBuy(potion, meat, 1);

            Assert.AreEqual(PurchaseOutcome.Unavailable, result.outcome);
            Assert.AreEqual("ร้านนี้ไม่ขายสิ่งนี้", result.message);
            Assert.AreEqual(1000, session.Economy.Money);
        }

        [Test]
        public void InksUnlockByTheHighestReputationEverReached()
        {
            Assert.IsTrue(town.IsUnlocked(common, "ink"));
            Assert.IsFalse(town.IsUnlocked(rare, "ink"));

            PurchaseResult locked = town.TryBuy(inkVendor, rare);
            Assert.AreEqual(PurchaseOutcome.Unavailable, locked.outcome);
            Assert.AreEqual("ยังซื้อหมึกนี้ไม่ได้", locked.message);

            session.Economy.ChangeReputation(10);
            Assert.AreEqual(40, session.Economy.Reputation);
            Assert.IsTrue(town.TryBuy(inkVendor, rare).Bought);

            session.Economy.ChangeReputation(-30);
            Assert.IsTrue(town.IsUnlocked(rare, "ink"), "reputation going down does not lock it again");
        }

        [Test]
        public void TheBestInkNeedsReputationAndClosenessToo()
        {
            session.Economy.ChangeReputation(50);
            Assert.AreEqual(80, session.Economy.PeakReputation);
            Assert.IsFalse(town.IsUnlocked(legendary, "ink"), "not close enough yet");

            Closeness("ink", 10);
            Assert.IsTrue(town.IsUnlocked(legendary, "ink"));
            Assert.IsTrue(town.TryBuy(inkVendor, legendary).Bought);
            Assert.AreEqual(1, town.Count(legendary));
        }

        [Test]
        public void EachInkBoughtCountsAsOneUnitForCloseness()
        {
            for (int i = 0; i < 5; i++)
                town.TryBuy(inkVendor, common);

            Assert.AreEqual(1, town.Affinity("ink"));
            Assert.AreEqual(4 + 5, town.Count(common), "the 4 you start with and 5 bought");
        }

        [Test]
        public void ATomeIsOnSaleFromItsReputationAndCostsTheDiscountedPrice()
        {
            Assert.AreEqual(TomeState.ForSale, town.StateOf(tomeTwo));
            Assert.AreEqual(TomeState.Locked, town.StateOf(tomeThree));

            PurchaseResult result = town.TryBuy(inkVendor, tomeTwo);

            Assert.IsTrue(result.Bought);
            Assert.AreEqual(120, result.spent);
            Assert.AreEqual(880, session.Economy.Money);
            Assert.Contains("dmg_2", run.spellbook.ownedTomes);
            Assert.AreEqual(TomeState.Owned, town.StateOf(tomeTwo));
        }

        [Test]
        public void TomesCanOnlyBeBoughtOnceAndDoNotCountForCloseness()
        {
            town.TryBuy(inkVendor, tomeTwo);
            Assert.AreEqual(0, town.Affinity("ink"));
            Assert.AreEqual(0, run.vendors.Find(r => r.vendorId == "ink")?.purchases ?? 0);

            PurchaseResult again = town.TryBuy(inkVendor, tomeTwo);
            Assert.AreEqual(PurchaseOutcome.Unavailable, again.outcome);
            Assert.AreEqual("ซื้อตำรานี้ไม่ได้", again.message);

            Assert.AreEqual(PurchaseOutcome.Unavailable, town.TryBuy(inkVendor, tomeThree).outcome, "reputation 30 is not 50");
        }

        [Test]
        public void ATomeShowsWhetherItIsBeingStudiedOrLearned()
        {
            town.TryBuy(inkVendor, tomeTwo);
            run.spellbook.studyingTome = "dmg_2";
            Assert.AreEqual(TomeState.Studying, town.StateOf(tomeTwo));

            run.spellbook.learnedSpells.Add("dmg_2");
            Assert.AreEqual(TomeState.Learned, town.StateOf(tomeTwo));
        }

        [Test]
        public void TomesGetTheClosenessDiscountToo()
        {
            Closeness("ink", 10);
            Assert.AreEqual(84, town.TryBuy(inkVendor, tomeTwo).spent);
        }

        [Test]
        public void TheTownIsOnlyOpenInPreparation()
        {
            Assert.IsTrue(town.CanTrade(out _));

            session.Days.TryCompletePhase(DayPhase.Preparation, out _);
            Assert.IsFalse(town.CanTrade(out string message));
            Assert.AreEqual("ยังไม่สามารถไปเมืองได้ในช่วงเปิดร้าน", message);
            Assert.AreEqual(PurchaseOutcome.Unavailable, town.TryBuy(potion, herb, 1).outcome);
            Assert.IsFalse(town.TryTalk("potion", out _));
            Assert.AreEqual(1000, session.Economy.Money);
        }

        [Test]
        public void TheTownIsClosedInTheMorningDelivery()
        {
            config.startPhase = DayPhase.Delivery;
            Start(RunState.CreateNew(config));

            Assert.IsFalse(town.CanTrade(out string message));
            Assert.AreEqual("ยังไม่สามารถไปเมืองได้ในช่วงเช้า", message);
        }

        [Test]
        public void NothingHappensAfterTheRunEnded()
        {
            run.active = false;

            Assert.IsFalse(town.TryTalk("potion", out _));
            Assert.AreEqual(PurchaseOutcome.Unavailable, town.TryBuy(potion, herb, 1).outcome);
        }

        [Test]
        public void ChangesTellTheSession()
        {
            int changes = 0;
            session.Changed += () => changes++;

            town.TryTalk("potion", out _);
            town.TryBuy(potion, herb, 1);

            Assert.Greater(changes, 1);
        }

        [Test]
        public void VendorRelationsSurviveSavingAndLoading()
        {
            town.TryTalk("potion", out _);
            town.TryBuy(potion, herb, 7);

            Start(JsonUtility.FromJson<RunState>(JsonUtility.ToJson(run)));

            Assert.AreEqual(2, town.Affinity("potion"));
            Assert.IsTrue(town.HasTalkedToday("potion"));
            Assert.AreEqual(7, run.vendors.Find(r => r.vendorId == "potion").purchases);
        }

        [Test]
        public void ANewRunStartsWithTheStockOfThePrototype()
        {
            RunState fresh = RunState.CreateNew(config);

            Assert.AreEqual(2, Stacks.Count(fresh.inventory.materials, "meat"));
            Assert.AreEqual(3, Stacks.Count(fresh.inventory.materials, "water"));
            Assert.AreEqual(2, Stacks.Count(fresh.inventory.materials, "herbR"));
            Assert.AreEqual(4, Stacks.Count(fresh.inventory.ink, "common"));

            Stacks.Add(fresh.inventory.materials, "meat", 5);
            Assert.AreEqual(2, config.startMaterials.Find(s => s.id == "meat").count, "the config is not changed by playing");
        }

        [Test]
        public void VendorsGreetByClosenessAndPickTheirLinesAtRandom()
        {
            var vendor = Make<VendorDefinition>();
            vendor.greetings = new[]
            {
                new DialogueLines { lines = new[] { "stranger" } },
                new DialogueLines { lines = new[] { "known" } },
                new DialogueLines { lines = new[] { "friend", "friend2" } }
            };
            vendor.smallTalk = new[] { "a", "b", "c" };
            var random = new System.Random(5);

            Assert.AreEqual("stranger", vendor.Greeting(0, random));
            Assert.AreEqual("known", vendor.Greeting(1, random));
            Assert.That(vendor.Greeting(2, random), Does.StartWith("friend"));
            Assert.AreEqual("stranger", vendor.Greeting(0, random));
            Assert.AreEqual("friend", vendor.Greeting(9, new System.Random(1)).Substring(0, 6), "tiers past the last use the last");
            Assert.Contains(vendor.SmallTalk(random), new[] { "a", "b", "c" });
            Assert.AreEqual("", Make<VendorDefinition>().Greeting(0, random), "a vendor with no lines says nothing");
        }
    }
}
