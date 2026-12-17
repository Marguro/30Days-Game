using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using NUnit.Framework;
using ThirtyDays.Core;
using ThirtyDays.Flow;
using ThirtyDays.Presentation;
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
        private GameConfig config;
        private DayPhase savedStartPhase;
        private int savedCustomersBase, savedCustomersExtra, savedReputationPerCustomer;
        private float savedFoodChance;
        private readonly System.Collections.Generic.List<ThirtyDays.Events.GameEvent> savedEvents =
            new System.Collections.Generic.List<ThirtyDays.Events.GameEvent>();

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            folder = Path.Combine(Path.GetTempPath(), "thirtydays-tests", Path.GetRandomFileName());
            GameManager.SaveDirectoryOverride = folder;
            // Animations off, so windows open and close within the same frame as the press.
            var still = new PresentationTests.Memory();
            AnimationSettings.UseStore(still);
            AnimationSettings.Master = false;
            yield return Reopen();

            // The designers tune the real config (start phase, story events). These tests need known values,
            // so they set them here and put the designers' values back afterwards.
            config = game.Config;
            savedStartPhase = config.startPhase;
            savedEvents.Clear();
            savedEvents.AddRange(config.events);
            config.startPhase = DayPhase.Delivery;
            savedCustomersBase = config.customersBase;
            savedCustomersExtra = config.customersRandomExtra;
            savedReputationPerCustomer = config.reputationPerExtraCustomer;
            savedFoodChance = config.foodChance;
            NoCustomers();
            config.events.Clear();
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            config.startPhase = savedStartPhase;
            config.customersBase = savedCustomersBase;
            config.customersRandomExtra = savedCustomersExtra;
            config.reputationPerExtraCustomer = savedReputationPerCustomer;
            config.foodChance = savedFoodChance;
            config.events.Clear();
            config.events.AddRange(savedEvents);
            Time.timeScale = 1f;
            yield return SceneManager.LoadSceneAsync("Main");
            GameManager.SaveDirectoryOverride = null;
            AnimationSettings.UseStore(null);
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
            Transform found = GameObject.Find("MainCanvas").transform.Find(path);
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

        private static Transform Environment(string path)
        {
            Transform found = GameObject.Find("=== ENVIRONMENT ===").transform.Find(path);
            Assert.IsNotNull(found, path);
            return found;
        }

        private static int ShownItems(string shelf)
        {
            int shown = 0;
            foreach (Transform item in Environment("Furniture/Shelves/Units/" + shelf))
                if (item.gameObject.activeSelf)
                    shown++;

            return shown;
        }

        private static string ShelfIcon(string shelf, int slot) =>
            Environment($"Furniture/Shelves/Units/{shelf}/Item {slot}/Emoji").GetComponent<TMP_Text>().text;

        private const string ShelfWindow = "Shelf/Content/Window/";

        private static string Row(string id, string button) => $"{ShelfWindow}Scroll/Viewport/Rows/{id}/{button}";

        private IEnumerator ReachPreparation()
        {
            game.NewGame();
            yield return PressPhaseButton();
            Assert.AreEqual(DayPhase.Preparation, game.Session.Days.Phase);
        }

        [UnityTest]
        public IEnumerator ShelfWindowIsRefusedOutsideThePreparationAndOpeningPhases()
        {
            game.NewGame();
            Click("PhaseAction/Content/ShelfButton");
            yield return null;

            Assert.IsFalse(Find("Shelf/Content").gameObject.activeSelf);
            Assert.AreEqual("ยังไม่สามารถจัดชั้นวางได้ในช่วงเช้า", Text("Message/Content/Text"));
        }

        [UnityTest]
        public IEnumerator StockingTheShelfShowsTheGoodsInTheShop()
        {
            yield return ReachPreparation();
            Assert.IsTrue(Environment("Furniture/Shelves/Units/Shelf 1").gameObject.activeSelf);
            Assert.IsFalse(Environment("Furniture/Shelves/Units/Shelf 2").gameObject.activeSelf);

            // Two stew, then two porridge, into the warehouse.
            ButtonAt("Debug/Content/addGoodsButton").onClick.Invoke();
            ButtonAt("Debug/Content/addGoodsButton").onClick.Invoke();

            Click("PhaseAction/Content/ShelfButton");
            Assert.IsTrue(Find("Shelf/Content").gameObject.activeSelf);
            Assert.AreEqual("📦 ชั้นวาง 0/10", Text(ShelfWindow + "Title"));
            Assert.AreEqual("สตูว์เนื้อผัก", Text(Row("stew", "Name")));
            Assert.AreEqual("🍲", Text(Row("stew", "IconText")));
            Assert.IsFalse(Find(Row("stew", "Icon")).gameObject.activeSelf);
            Assert.AreEqual("คลัง 2  ชั้น 0", Text(Row("stew", "Amount")));

            Click(Row("stew", "addOneButton"));
            Assert.AreEqual("📦 ชั้นวาง 1/10", Text(ShelfWindow + "Title"));
            Assert.AreEqual("คลัง 1  ชั้น 1", Text(Row("stew", "Amount")));
            Assert.AreEqual("🍲", ShelfIcon("Shelf 1", 0));
            Assert.AreEqual(1, ShownItems("Shelf 1"));

            Click(ShelfWindow + "FillAllButton");
            Assert.AreEqual("📦 ชั้นวาง 4/10", Text(ShelfWindow + "Title"));
            Assert.AreEqual(4, ShownItems("Shelf 1"));
            Assert.AreEqual("🍲", ShelfIcon("Shelf 1", 0));
            Assert.AreEqual("🥣", ShelfIcon("Shelf 1", 2));

            Click(Row("stew", "removeButton"));
            Assert.AreEqual(3, ShownItems("Shelf 1"));

            Click(ShelfWindow + "CloseButton");
            Assert.IsFalse(Find("Shelf/Content").gameObject.activeSelf);
        }

        [UnityTest]
        public IEnumerator AProductSpriteReplacesItsEmoji()
        {
            var stew = game.Config.FindProduct("stew");
            Sprite original = stew.iconSprite;
            var texture = new Texture2D(40, 20);
            stew.iconSprite = Sprite.Create(texture, new Rect(0, 0, 40, 20), new Vector2(0.5f, 0.5f), 100f);
            try
            {
                yield return ReachPreparation();
                ButtonAt("Debug/Content/addGoodsButton").onClick.Invoke();
                Click("PhaseAction/Content/ShelfButton");
                Click(Row("stew", "addOneButton"));

                // The window: the picture instead of the emoji.
                Assert.IsTrue(Find(Row("stew", "Icon")).gameObject.activeSelf);
                Assert.AreSame(stew.iconSprite, Find(Row("stew", "Icon")).GetComponent<Image>().sprite);
                Assert.IsFalse(Find(Row("stew", "IconText")).gameObject.activeSelf);

                // The shop: the picture too, scaled to fit the slot, and the emoji is hidden.
                Transform slot = Environment("Furniture/Shelves/Units/Shelf 1/Item 0");
                Assert.IsTrue(slot.gameObject.activeSelf);
                Assert.IsTrue(slot.Find("Sprite").gameObject.activeSelf);
                Assert.IsFalse(slot.Find("Emoji").gameObject.activeSelf);
                Assert.AreSame(stew.iconSprite, slot.Find("Sprite").GetComponent<SpriteRenderer>().sprite);
                Assert.AreEqual(0.4f, slot.Find("Sprite").GetComponent<SpriteRenderer>().bounds.size.x, 0.01f);

                // A product without a sprite still shows its emoji.
                game.Session.Shop.TryUnstock("stew", 1, out _);
                ButtonAt("Debug/Content/addGoodsButton").onClick.Invoke();
                game.Session.Shop.TryStock("porridge", 1, out _);
                Assert.IsTrue(Environment("Furniture/Shelves/Units/Shelf 1/Item 0/Emoji").gameObject.activeSelf);
                Assert.AreEqual("🥣", ShelfIcon("Shelf 1", 0));
            }
            finally
            {
                stew.iconSprite = original;
                Object.Destroy(texture);
            }
        }

        [UnityTest]
        public IEnumerator FullShelfRefusesMoreGoods()
        {
            yield return ReachPreparation();
            for (int i = 0; i < 12; i++)
                ButtonAt("Debug/Content/addGoodsButton").onClick.Invoke();

            Click("PhaseAction/Content/ShelfButton");
            Click(ShelfWindow + "FillAllButton");
            Assert.AreEqual(10, game.Session.Shop.Used);
            Assert.IsFalse(ButtonAt(ShelfWindow + "FillAllButton").interactable);
            yield return null;
            Assert.AreEqual("เติมชั้น +10", Text("Message/Content/Text"));
        }

        [UnityTest]
        public IEnumerator UpgradingTheShopFromTheWindowGrowsTheShelves()
        {
            yield return ReachPreparation();
            Click("PhaseAction/Content/ShelfButton");

            Assert.AreEqual("ขยายร้าน (250 💰)", Text(ShelfWindow + "UpgradeButton/Label"));
            Assert.IsFalse(ButtonAt(ShelfWindow + "UpgradeButton").interactable, "150 gold is not enough");

            game.Session.Economy.AddMoney(500);
            Click(ShelfWindow + "UpgradeButton");
            Assert.AreEqual(2, game.Session.Shop.Level);
            Assert.AreEqual(400, game.Session.Economy.Money);
            Assert.AreEqual("ระดับร้าน 2/3 · ชั้นวางจุได้ 16 ช่อง", Text(ShelfWindow + "UpgradeText"));
            Assert.IsTrue(Environment("Furniture/Shelves/Units/Shelf 3").gameObject.activeSelf);
            Assert.IsFalse(Environment("Furniture/Shelves/Units/Shelf 4").gameObject.activeSelf);
            Assert.IsFalse(ButtonAt(ShelfWindow + "UpgradeButton").interactable, "400 gold is not enough for 600");

            game.Session.Economy.AddMoney(500);
            Click(ShelfWindow + "UpgradeButton");
            Assert.AreEqual(3, game.Session.Shop.Level);
            Assert.IsTrue(Environment("Furniture/Shelves/Units/Shelf 5").gameObject.activeSelf);
            Assert.AreEqual("ร้านใหญ่สุดแล้ว", Text(ShelfWindow + "UpgradeButton/Label"));
            Assert.IsFalse(ButtonAt(ShelfWindow + "UpgradeButton").interactable);
        }

        [UnityTest]
        public IEnumerator TheShelfSurvivesContinue()
        {
            yield return ReachPreparation();
            ButtonAt("Debug/Content/addGoodsButton").onClick.Invoke();
            game.Session.Shop.TryStock("stew", 2, out _);
            game.Session.Economy.AddMoney(500);
            game.Session.Shop.TryUpgrade(out _);
            yield return null;

            game.ReturnToMenu();
            yield return Reopen();
            game.ContinueGame();
            yield return null;

            Assert.AreEqual(2, game.Session.Shop.Level);
            Assert.AreEqual(2, game.Session.Shop.OnShelf("stew"));
            Assert.AreEqual(2, ShownItems("Shelf 1") + ShownItems("Shelf 2") + ShownItems("Shelf 3"));
        }


        private static IEnumerator Until(System.Func<bool> done, string what)
        {
            float end = Time.realtimeSinceStartup + 10f;
            while (!done() && Time.realtimeSinceStartup < end)
                yield return null;

            Assert.IsTrue(done(), what);
        }

        // Most tests walk through Opening with nobody in the shop; the customer tests turn customers on.
        private void NoCustomers()
        {
            config.customersBase = 0;
            config.customersRandomExtra = 0;
            config.reputationPerExtraCustomer = 100000;
        }

        // Exactly three customers who all want food.
        private void ThreeFoodCustomers()
        {
            config.customersBase = 3;
            config.customersRandomExtra = 0;
            config.reputationPerExtraCustomer = 100000;
            config.foodChance = 1f;
        }

        private static IEnumerable<Transform> CustomerPictures()
        {
            foreach (Transform child in Environment("Character/Shop Floor"))
                if (child.gameObject.activeSelf && child.name.StartsWith("Customer "))
                    yield return child;
        }

        private static int CustomerPictureCount()
        {
            int count = 0;
            foreach (Transform unused in CustomerPictures())
                count++;

            return count;
        }

        // Stocks the shelf with food and starts the Opening phase.
        private IEnumerator OpenTheShop(bool stock)
        {
            yield return ReachPreparation();
            if (stock)
            {
                for (int i = 0; i < 3; i++)
                    ButtonAt("Debug/Content/addGoodsButton").onClick.Invoke();

                game.Session.Shop.StockAll(out _);
            }

            yield return PressPhaseButton();
            Assert.AreEqual(DayPhase.Opening, game.Session.Days.Phase);
        }

        [UnityTest]
        public IEnumerator CustomersWalkInTakeGoodsFromTheShelfAndLeaveBySeveralAtATime()
        {
            ThreeFoodCustomers();
            yield return OpenTheShop(true);
            int onShelf = game.Session.Shop.Used;
            int money = game.Session.Economy.Money;
            Assert.AreEqual(3, game.Session.Customers.Waiting + game.Session.Customers.InShop.Count);

            // The shop can't be closed while customers are coming.
            Click("PhaseAction/Content/PhaseButton");
            Assert.AreEqual(DayPhase.Opening, game.Session.Days.Phase);
            yield return null;
            Assert.AreEqual("ยังมีลูกค้าอยู่ รอให้ลูกค้าออกจากร้านก่อน", Text("Message/Content/Text"));

            int most = 0;
            float firstX = float.NaN, firstStart = float.NaN;
            bool sawWanted = false, sawTaken = false;
            Time.timeScale = 8f;
            try
            {
                float end = Time.realtimeSinceStartup + 20f;
                while (game.Session.Days.Phase == DayPhase.Opening && Time.realtimeSinceStartup < end)
                {
                    yield return null;
                    most = Mathf.Max(most, CustomerPictureCount());

                    foreach (Transform picture in CustomerPictures())
                    {
                        string bubble = picture.Find("Bubble/Text").GetComponent<TMP_Text>().text;
                        int id = int.Parse(picture.name.Substring("Customer ".Length));
                        ShopCustomer customer = game.Session.Customers.InShop.FirstOrDefault(c => c.id == id);
                        if (customer != null && customer.stage != CustomerStage.Leaving)
                            sawWanted |= bubble == $"🍲×{customer.request.quantity}";
                        else if (customer != null && customer.bought)
                            sawTaken |= bubble == $"{game.Config.FindProduct(customer.productId).icon}×{customer.boughtQuantity}";

                        if (picture.name == "Customer 1")
                        {
                            if (float.IsNaN(firstStart))
                                firstStart = picture.position.x;

                            firstX = float.IsNaN(firstX) ? picture.position.x : Mathf.Max(firstX, picture.position.x);
                        }
                    }
                }
            }
            finally
            {
                Time.timeScale = 1f;
            }

            Assert.AreEqual(DayPhase.EndOfDay, game.Session.Days.Phase);
            Assert.GreaterOrEqual(most, 2, "several customers were in the shop together");
            Assert.IsTrue(sawWanted, "a customer showed what they look for");
            Assert.IsTrue(sawTaken, "a customer showed what they took");
            Assert.Less(firstStart, -9f, "the first customer came in from the left");
            Assert.Greater(firstX, firstStart + 2f, "and walked to a shelf");

            Assert.AreEqual(3, game.Session.Customers.Sold);
            Assert.That(game.Session.Shop.Used, Is.InRange(onShelf - 6, onShelf - 3), "they took the goods off the shelf themselves (1 or 2 each)");
            Assert.Greater(game.Session.Economy.Money, money);
            yield return null;
            yield return null;
            Assert.AreEqual(0, CustomerPictureCount(), "everybody has left");
            yield return null;
            Assert.That(Text("Message/Content/Text"), Does.StartWith("ปิดร้าน: ขายได้ 3 · พลาด 0 · รายได้ "));
        }

        [UnityTest]
        public IEnumerator CustomersWithNothingToBuyLeaveAndCostReputation()
        {
            ThreeFoodCustomers();
            game.NewGame();
            game.Session.Economy.ChangeReputation(10);
            int reputation = game.Session.Economy.Reputation;
            yield return PressPhaseButton();
            yield return PressPhaseButton();
            Assert.AreEqual(DayPhase.Opening, game.Session.Days.Phase);

            Time.timeScale = 8f;
            try
            {
                float end = Time.realtimeSinceStartup + 20f;
                while (game.Session.Days.Phase == DayPhase.Opening && Time.realtimeSinceStartup < end)
                    yield return null;
            }
            finally
            {
                Time.timeScale = 1f;
            }

            Assert.AreEqual(DayPhase.EndOfDay, game.Session.Days.Phase);
            Assert.AreEqual(3, game.Session.Customers.Missed);
            Assert.AreEqual(reputation - 3, game.Session.Economy.Reputation);
        }

        [UnityTest]
        public IEnumerator TheShelfWindowStopsTheCustomersWhileItIsOpen()
        {
            ThreeFoodCustomers();
            yield return OpenTheShop(true);

            Time.timeScale = 8f;
            try
            {
                float end = Time.realtimeSinceStartup + 10f;
                while (game.Session.Customers.InShop.Count == 0 && Time.realtimeSinceStartup < end)
                    yield return null;

                Click("PhaseAction/Content/ShelfButton");
                Assert.IsTrue(game.ShopPaused);
                float time = game.Session.Customers.InShop[0].stageTime;
                int waiting = game.Session.Customers.Waiting;

                yield return new WaitForSecondsRealtime(0.5f);
                Assert.AreEqual(time, game.Session.Customers.InShop[0].stageTime, 0.0001f, "time stands still");
                Assert.AreEqual(waiting, game.Session.Customers.Waiting, "nobody new comes in");

                Click(ShelfWindow + "CloseButton");
                Assert.IsFalse(game.ShopPaused);
                yield return new WaitForSecondsRealtime(0.3f);
                Assert.Greater(game.Session.Customers.InShop[0].stageTime, time, "time runs again");
            }
            finally
            {
                Time.timeScale = 1f;
            }
        }

        [UnityTest]
        public IEnumerator ContinueKeepsTheCustomersWhoAreInTheShop()
        {
            ThreeFoodCustomers();
            yield return OpenTheShop(true);
            Time.timeScale = 8f;
            try
            {
                float end = Time.realtimeSinceStartup + 10f;
                while (game.Session.Customers.InShop.Count < 2 && Time.realtimeSinceStartup < end)
                    yield return null;
            }
            finally
            {
                Time.timeScale = 1f;
            }

            int inShop = game.Session.Customers.InShop.Count;
            int waiting = game.Session.Customers.Waiting;
            Assert.GreaterOrEqual(inShop, 2);

            game.ReturnToMenu();
            yield return Reopen();
            game.ContinueGame();
            yield return null;
            yield return null;

            Assert.AreEqual(DayPhase.Opening, game.Session.Days.Phase);
            Assert.AreEqual(inShop, game.Session.Customers.InShop.Count);
            Assert.AreEqual(waiting, game.Session.Customers.Waiting, "the line is not made again");
            Assert.AreEqual(game.Session.Customers.InShop.Count, CustomerPictureCount(), "every customer has a picture again");
        }

        private const string MapWindow = "TownMap/Content/Window/";

        private static Transform StallRow(int index) => Find("Stall/Content/Scroll/Viewport/Rows").GetChild(index + 1);

        private static string StallRowText(int index, string child) => StallRow(index).Find(child).GetComponent<TMP_Text>().text;

        private static void PressStallRow(int index, string button) =>
            StallRow(index).Find(button).GetComponent<Button>().onClick.Invoke();

        private static bool StallShown => Find("Stall/Content").gameObject.activeSelf;

        private static bool MapShown => Find("TownMap/Content").gameObject.activeSelf;

        private const string SlotRows = "SaveSlots/Content/Window/Scroll/Viewport/Rows/";

        private static void OpenSlots() => Click("SaveSlots/OpenButton");

        private static void PressSlot(int slot, string button) => Click($"{SlotRows}Slot {slot}/{button}");

        private static bool SlotsShown => Find("SaveSlots/Content").gameObject.activeSelf;

        [UnityTest]
        public IEnumerator ARunIsSavedToASlotAndLoadedBack()
        {
            yield return ReachPreparation();
            game.Session.Economy.AddMoney(100);
            int money = game.Session.Economy.Money;
            yield return null;

            OpenSlots();
            Assert.IsTrue(game.ShopPaused);
            PressSlot(1, "SaveButton");
            StringAssert.Contains($"💰 {money}", Text(SlotRows + "Slot 1/Detail"));
            Click("SaveSlots/Content/Window/CloseButton");
            Assert.IsFalse(game.ShopPaused);

            game.Session.Economy.AddMoney(999);
            yield return null;
            OpenSlots();
            PressSlot(1, "LoadButton");
            Assert.AreEqual("กดอีกครั้ง", Text(SlotRows + "Slot 1/LoadButton/Label"), "loading asks first");
            Assert.AreEqual(money + 999, game.Session.Economy.Money);
            PressSlot(1, "LoadButton");
            yield return null;

            Assert.AreEqual(money, game.Session.Economy.Money);
            Assert.AreEqual(DayPhase.Preparation, game.Session.Days.Phase);
            Assert.IsFalse(SlotsShown);
            Assert.IsFalse(game.ShopPaused);

            game.ReturnToMenu();
            game.ContinueGame();
            Assert.AreEqual(money, game.Session.Economy.Money, "continue leads to the loaded run");
        }

        [UnityTest]
        public IEnumerator WritingOverASlotAndDeletingItAskFirst()
        {
            yield return ReachPreparation();
            int money = game.Session.Economy.Money;
            yield return null;
            OpenSlots();
            PressSlot(2, "SaveButton");
            game.Session.Economy.AddMoney(50);

            PressSlot(2, "SaveButton");
            Assert.AreEqual(money, game.Slot(2).money, "not yet");
            PressSlot(2, "SaveButton");
            Assert.AreEqual(money + 50, game.Slot(2).money);

            PressSlot(2, "DeleteButton");
            Assert.IsFalse(game.Slot(2).IsEmpty);
            PressSlot(2, "DeleteButton");
            Assert.IsTrue(game.Slot(2).IsEmpty);
            Assert.AreEqual("ว่าง", Text(SlotRows + "Slot 2/Detail"));
            Assert.IsFalse(Find(SlotRows + "Slot 0/LoadButton").gameObject.activeSelf, "the autosave is this run");
            Assert.IsFalse(Find(SlotRows + "Slot 0/SaveButton").gameObject.activeSelf);
        }

        [UnityTest]
        public IEnumerator LoadingInsideAStallReturnsToTheShop()
        {
            yield return OpenTheMap();
            game.SaveToSlot(1);
            EnterStall("food");
            yield return null;

            OpenSlots();
            PressSlot(1, "LoadButton");
            PressSlot(1, "LoadButton");
            yield return null;

            Assert.IsFalse(StallShown);
            Assert.IsFalse(MapShown);
            Assert.IsFalse(StallParts.gameObject.activeSelf);
            Assert.IsTrue(Find("HUD/Content").gameObject.activeInHierarchy);
        }

        [UnityTest]
        public IEnumerator TheMenuLoadsASlotThatOutlivesAGameOver()
        {
            yield return ReachPreparation();
            game.SaveToSlot(3);
            game.Session.Economy.ChangeReputation(-1000);
            Assert.AreEqual(GameState.GameOver, game.State);
            Assert.IsFalse(game.CanContinue, "the autosave is gone");

            game.ReturnToMenu();
            yield return null;
            Click("MainMenu/Content/LoadButton");
            Assert.IsTrue(SlotsShown);
            Assert.IsFalse(Find(SlotRows + "Slot 3/SaveButton").gameObject.activeSelf, "no saving from the menu");
            PressSlot(3, "LoadButton");
            PressSlot(3, "LoadButton");
            yield return null;

            Assert.AreEqual(GameState.Playing, game.State);
            Assert.AreEqual(DayPhase.Preparation, game.Session.Days.Phase);
            Assert.IsFalse(SlotsShown);
            Assert.IsTrue(game.CanContinue);
        }

        [UnityTest]
        public IEnumerator ASlotBringsBackTheCustomersInTheShop()
        {
            ThreeFoodCustomers();
            yield return OpenTheShop(true);
            Time.timeScale = 8f;
            yield return Until(() => game.Session.Customers.InShop.Count >= 2, "two customers");
            Time.timeScale = 1f;

            OpenSlots();
            int inShop = game.Session.Customers.InShop.Count;
            int waiting = game.Session.Customers.Waiting;
            PressSlot(1, "SaveButton");
            PressSlot(1, "LoadButton");
            PressSlot(1, "LoadButton");
            yield return null;
            yield return null;

            Assert.AreEqual(DayPhase.Opening, game.Session.Days.Phase);
            Assert.AreEqual(inShop, game.Session.Customers.InShop.Count);
            Assert.AreEqual(waiting, game.Session.Customers.Waiting);
            Assert.AreEqual(inShop, CustomerPictureCount());
        }

        [UnityTest]
        public IEnumerator TheDebugListShowsWhatTheRunOwnsAndFollowsPurchases()
        {
            yield return OpenTheMap();
            Find("Debug/Content").gameObject.SetActive(true);
            yield return null;
            const string list = "Debug/Content/Inventory/Content/Panel/List";
            string meat = game.Config.FindIngredient("meat").displayName;
            StringAssert.Contains(meat + " ×2", Text(list));

            EnterStall("food");
            PressStallRow(0, "FirstButton");
            StringAssert.Contains(meat + " ×3", Text(list));
            StringAssert.Contains(game.Config.FindVendor("food").npcName, Text(list));

            ButtonAt("Debug/Content/addGoodsButton").onClick.Invoke();
            StringAssert.Contains(game.Config.products[0].displayName + " ×2", Text(list));
        }

        private IEnumerator OpenTheMap()
        {
            yield return ReachPreparation();
            Click("Activities/Content/Area/town");
            Assert.IsTrue(MapShown);
        }

        private static Transform StallParts => GameObject.Find("=== ENVIRONMENT ===").transform.Find("Stall Scene/Parts");

        private static string StallEmoji(string part) => StallParts.Find(part + "/Emoji").GetComponent<TMP_Text>().text;

        private static SpriteRenderer StallSprite(string part) =>
            StallParts.Find(part + "/Sprite").GetComponent<SpriteRenderer>();

        [UnityTest]
        public IEnumerator AStallShowsItsSurroundingsInTheWorldAndHidesTheShopUi()
        {
            yield return OpenTheMap();
            Assert.IsFalse(StallParts.gameObject.activeSelf);

            EnterStall("food");
            Assert.IsTrue(StallParts.gameObject.activeSelf);
            Assert.AreEqual(game.Config.FindVendor("food").backdropColor, StallSprite("Background").color);
            Assert.IsFalse(StallSprite("Character").gameObject.activeSelf, "no art yet, so the emoji stands in");
            Assert.IsFalse(Find("HUD").gameObject.activeSelf);
            Assert.IsFalse(Find("Activities").gameObject.activeSelf);
            Assert.IsFalse(Find("PhaseAction").gameObject.activeSelf);

            Click("Stall/Content/BackButton");
            Assert.IsFalse(StallParts.gameObject.activeSelf);
            Assert.IsTrue(Find("HUD/Content").gameObject.activeInHierarchy);
            Assert.IsFalse(Find("PhaseAction").gameObject.activeSelf, "still in town");
            Click(MapWindow + "CloseButton");
            Assert.IsTrue(Find("PhaseAction/Content").gameObject.activeInHierarchy);
        }

        [UnityTest]
        public IEnumerator AVendorSpriteReplacesThePlaceholder()
        {
            yield return OpenTheMap();
            VendorDefinition food = game.Config.FindVendor("food");
            Sprite art = Sprite.Create(Texture2D.whiteTexture, new Rect(0f, 0f, 4f, 4f), new Vector2(0.5f, 0f), 1f);
            food.characterSprite = art;
            try
            {
                EnterStall("food");
                SpriteRenderer character = StallSprite("Character");
                Assert.IsTrue(character.gameObject.activeSelf);
                Assert.AreSame(art, character.sprite);
                Assert.IsFalse(StallParts.Find("Character/Emoji").gameObject.activeSelf);
                Assert.AreEqual(character.transform.parent.position.y, character.bounds.center.y, 0.001f,
                    "centred on its place, whatever the sprite's pivot");
            }
            finally
            {
                food.characterSprite = null;
                Object.Destroy(art);
            }
        }

        private static void EnterStall(string vendorId)
        {
            ButtonAt(MapWindow + "Map/" + vendorId).onClick.Invoke();
            Assert.IsTrue(StallShown);
            Assert.IsFalse(MapShown, "a stall takes the whole screen");
        }

        [UnityTest]
        public IEnumerator TheTownMapOpensFromTheActivityOnlyBeforeTheShopOpens()
        {
            game.NewGame();
            Assert.IsFalse(game.PerformActivity("town"), "not in the morning delivery");
            yield return null;
            Assert.AreEqual("ยังไม่สามารถไปเมืองได้ในช่วงเช้า", Text("Message/Content/Text"));
            Assert.IsFalse(MapShown);

            yield return PressPhaseButton();
            Assert.IsTrue(ButtonAt("Activities/Content/Area/town").interactable);
            Assert.IsTrue(game.PerformActivity("town"));
            Assert.IsTrue(MapShown);

            Click(MapWindow + "CloseButton");
            Assert.IsFalse(MapShown);
            yield return PressPhaseButton();
            Assert.IsFalse(game.PerformActivity("town"), "not while the shop is open");
        }

        [UnityTest]
        public IEnumerator TheMapShowsFourStallsWithTheirPeopleAndCloseness()
        {
            yield return OpenTheMap();

            string[] expected =
            {
                "🌿 ยายมะลิ\nสนิท 0/10", "🥩 ลุงเบิ้ม\nสนิท 0/10", "🫙 น้องธารา\nสนิท 0/10", "🖋️ จอมเวทโอม\nสนิท 0/10"
            };
            string[] ids = { "potion", "food", "water", "ink" };
            for (int i = 0; i < ids.Length; i++)
                Assert.AreEqual(expected[i], Text(MapWindow + "Map/" + ids[i] + "/Label"));
        }

        [UnityTest]
        public IEnumerator AStallGreetsTheVisitorAndOffersItsGoods()
        {
            yield return OpenTheMap();
            EnterStall("food");

            Assert.AreEqual("ลุงเบิ้ม", Text("Stall/Content/Bar/Name"));
            Assert.AreEqual("\"เลือกตามสบาย ของลุงสดทุกอย่าง\"", Text("Stall/Content/Bubble/Speech"), "a stranger's greeting");
            Assert.AreEqual("🥩🥬🌾🍎", StallEmoji("Goods"));
            Assert.AreEqual("ความสนิท 0/10 · ส่วนลด 0%", Text("Stall/Content/Bar/Closeness"));

            Assert.AreEqual("เนื้อสัตว์", StallRowText(0, "Name"));
            Assert.AreEqual("มี 2", StallRowText(0, "Detail"));
            Assert.AreEqual("ซื้อ 💰12", StallRow(0).Find("FirstButton/Label").GetComponent<TMP_Text>().text);
            Assert.AreEqual("ซื้อ 5 💰60", StallRow(0).Find("SecondButton/Label").GetComponent<TMP_Text>().text);
            Assert.AreEqual("ผัก", StallRowText(1, "Name"));
            Assert.AreEqual("ธัญพืช", StallRowText(2, "Name"));
            Assert.IsFalse(StallRow(3).gameObject.activeSelf, "only three goods");

            Click("Stall/Content/BackButton");
            Assert.IsFalse(StallShown);
            Assert.IsTrue(MapShown, "back to the map");
        }

        [UnityTest]
        public IEnumerator BuyingAndTalkingChangeMoneyTheBagAndTheDiscount()
        {
            yield return OpenTheMap();
            EnterStall("potion");
            Assert.AreEqual("รากเลือด", StallRowText(0, "Name"));
            Assert.AreEqual("มี 2", StallRowText(0, "Detail"));

            PressStallRow(0, "SecondButton");
            Assert.AreEqual(100, game.Session.Economy.Money);
            Assert.AreEqual("มี 7", StallRowText(0, "Detail"));
            Assert.AreEqual("ความสนิท 1/10 · ส่วนลด 3%", Text("Stall/Content/Bar/Closeness"), "5 units made the player closer");
            Assert.AreEqual("💰 100", Text("Stall/Content/Coins"));

            Click("Stall/Content/Bar/TalkButton");
            Assert.AreEqual("ความสนิท 2/10 · ส่วนลด 6%", Text("Stall/Content/Bar/Closeness"));
            Assert.IsFalse(ButtonAt("Stall/Content/Bar/TalkButton").interactable, "once a day");
            Assert.AreEqual("💬 วันนี้คุยแล้ว", Text("Stall/Content/Bar/TalkButton/Label"));
            Assert.AreEqual("ซื้อ 💰9", StallRow(0).Find("FirstButton/Label").GetComponent<TMP_Text>().text, "6% off 10");

            Click("Stall/Content/BackButton");
            Assert.AreEqual("🌿 ยายมะลิ\nสนิท 2/10", Text(MapWindow + "Map/potion/Label"));
        }

        [UnityTest]
        public IEnumerator TooLittleMoneyGivesTheVendorsLineAndBuysNothing()
        {
            yield return OpenTheMap();
            game.Session.Economy.TrySpendMoney(140);
            EnterStall("potion");

            PressStallRow(0, "SecondButton");

            Assert.AreEqual(10, game.Session.Economy.Money);
            Assert.AreEqual("มี 2", StallRowText(0, "Detail"));
            Assert.AreEqual("\"โอ๊ะ เงินไม่พอจ้ะหลาน เอาน้อยลงหน่อยนะ\"", Text("Stall/Content/Bubble/Speech"));
            yield return null;
            Assert.AreEqual("เงินไม่พอ", Text("Message/Content/Text"));
        }

        [UnityTest]
        public IEnumerator TheInkStallSellsInksAndTomesInTabs()
        {
            yield return OpenTheMap();
            EnterStall("ink");

            Assert.IsTrue(Find("Stall/Content/Tab1").gameObject.activeSelf, "inks");
            Assert.IsTrue(Find("Stall/Content/Tab2").gameObject.activeSelf, "tomes");
            Assert.IsFalse(Find("Stall/Content/Tab0").gameObject.activeSelf, "no ingredients here");

            Assert.AreEqual("<color=#444444>●</color> Common", StallRowText(0, "Name"));
            Assert.AreEqual("พลัง ×1 · มี 4", StallRowText(0, "Detail"));
            Assert.AreEqual("🔒 ชื่อเสียงถึง 40", StallRowText(1, "Detail"));
            Assert.IsFalse(StallRow(1).Find("FirstButton").gameObject.activeSelf, "locked inks have no buy button");
            Assert.AreEqual("🔒 ชื่อเสียงถึง 80 · ❤ 0/10", StallRowText(3, "Detail"));

            PressStallRow(0, "FirstButton");
            Assert.AreEqual(142, game.Session.Economy.Money);
            Assert.AreEqual("พลัง ×1 · มี 5", StallRowText(0, "Detail"));

            ButtonAt("Stall/Content/Tab2").onClick.Invoke();
            Assert.AreEqual("Fireball…", StallRowText(0, "Name").Split(' ')[1]);
            Assert.AreEqual("ซื้อตำราได้ · เรียน 1 คืน", StallRowText(0, "Detail"));
            Assert.AreEqual("🔒 ชื่อเสียงถึง 50 · เรียน 2 คืน", StallRowText(1, "Detail"));
            Assert.AreEqual("ซื้อ 💰120", StallRow(0).Find("FirstButton/Label").GetComponent<TMP_Text>().text);

            PressStallRow(0, "FirstButton");
            Assert.AreEqual(22, game.Session.Economy.Money);
            Assert.AreEqual("มีตำราแล้ว · ยังไม่ได้เรียน · เรียน 1 คืน", StallRowText(0, "Detail"));
            Assert.IsFalse(StallRow(0).Find("FirstButton").gameObject.activeSelf, "bought once");
            Assert.Contains("dmg_2", game.Session.State.spellbook.ownedTomes);
        }

        [UnityTest]
        public IEnumerator TownPurchasesSurviveContinue()
        {
            yield return OpenTheMap();
            EnterStall("potion");
            PressStallRow(0, "SecondButton");
            Click("Stall/Content/Bar/TalkButton");
            yield return null;

            game.ReturnToMenu();
            yield return Reopen();
            game.ContinueGame();
            yield return null;

            Assert.AreEqual(100, game.Session.Economy.Money);
            Assert.AreEqual(7, game.Session.Town.Count(game.Config.FindIngredient("herbR")));
            Assert.AreEqual(2, game.Session.Town.Affinity("potion"));
            Assert.IsTrue(game.Session.Town.HasTalkedToday("potion"));
        }

        [UnityTest]
        public IEnumerator PartyLeaderWalksInAtDeliveryAndOutWhenItEnds()
        {
            var leader = Object.FindAnyObjectByType<ThirtyDays.Shop.LeaderVisit>().GetComponent<ThirtyDays.Shop.CustomerWalker>();
            var picture = leader.GetComponent<SpriteRenderer>();
            Assert.AreEqual(ThirtyDays.Shop.WalkerState.Away, leader.State);
            Assert.IsFalse(picture.enabled);

            game.NewGame();
            Assert.AreEqual(ThirtyDays.Shop.WalkerState.AtCounter, leader.State);
            Assert.IsTrue(picture.enabled);

            try
            {
                // Checked straight after the press, before the walk has had time to finish.
                Click("PhaseAction/Content/PhaseButton");
                Assert.AreEqual(ThirtyDays.Shop.WalkerState.Leaving, leader.State);
                yield return new WaitForSecondsRealtime(game.Config.advanceCooldownSeconds + 0.05f);

                Time.timeScale = 40f;
                yield return Until(() => leader.State == ThirtyDays.Shop.WalkerState.Away, "leader leaves");
                Time.timeScale = 1f;
                Assert.IsFalse(picture.enabled);

                // Preparation, Opening, End of day, Night.
                for (int i = 0; i < 3; i++)
                    yield return PressPhaseButton();

                Click("PhaseAction/Content/PhaseButton");
                Assert.AreEqual(DayPhase.Delivery, game.Session.Days.Phase);
                Assert.AreEqual(ThirtyDays.Shop.WalkerState.Arriving, leader.State);
                Assert.IsTrue(picture.enabled);

                Time.timeScale = 40f;
                yield return Until(() => leader.State == ThirtyDays.Shop.WalkerState.AtCounter, "leader arrives");
            }
            finally
            {
                Time.timeScale = 1f;
            }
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

        private IEnumerator StartTestFight()
        {
            Click("MainMenu/Content/NewGameButton");
            yield return null;
            Find("Debug/Content").gameObject.SetActive(true);
            Click("Debug/Content/testFightButton");
            yield return null;
        }

        private static Transform BattleParts => Environment("Battle Scene/Parts");

        [UnityTest]
        public IEnumerator ATestFightShowsTheFightersRunsByItselfAndGivesTheShopBack()
        {
            yield return StartTestFight();

            Assert.IsTrue(Find("Battle/Content").gameObject.activeInHierarchy);
            Assert.IsTrue(BattleParts.gameObject.activeSelf);
            Assert.IsFalse(Find("HUD").gameObject.activeSelf);
            Assert.IsFalse(Find("PhaseAction").gameObject.activeSelf);
            StringAssert.Contains("บอร์ก", Text("Battle/Content/Ally0/Name"));
            StringAssert.Contains("Fire Bolt", Text("Battle/Content/Ally0/Detail"));
            Assert.IsFalse(Find("Battle/Content/Ally3").gameObject.activeSelf);
            Assert.IsFalse(Find("Battle/Content/Enemy2").gameObject.activeSelf);

            int money = game.Session.State.Money;
            int reputation = game.Session.State.Reputation;
            Time.timeScale = 20f;
            float limit = Time.realtimeSinceStartup + 30f;
            while (game.Session.Battle.Running && Time.realtimeSinceStartup < limit)
                yield return null;

            Time.timeScale = 1f;
            yield return null;
            Assert.IsTrue(game.Session.State.battle.over);
            Assert.IsTrue(Find("Battle/Content/Result").gameObject.activeSelf);

            Click("Battle/Content/Result/CloseButton");
            yield return null;
            Assert.IsFalse(Find("Battle/Content").gameObject.activeSelf);
            Assert.IsFalse(BattleParts.gameObject.activeSelf);
            Assert.IsTrue(Find("HUD").gameObject.activeSelf);
            Assert.IsTrue(Find("PhaseAction").gameObject.activeSelf);
            Assert.AreEqual(money, game.Session.State.Money, "practice pays nothing");
            Assert.AreEqual(reputation, game.Session.State.Reputation, "practice costs nothing");
        }

        [UnityTest]
        public IEnumerator AFightSavedHalfwayComesBackFromTheMenu()
        {
            yield return StartTestFight();
            Click("Battle/Content/SpeedButton");
            Assert.AreEqual("×2", Text("Battle/Content/SpeedButton/Label"));
            Time.timeScale = 4f;
            yield return new WaitForSecondsRealtime(0.5f);
            Time.timeScale = 1f;

            game.ReturnToMenu();
            yield return null;
            Assert.IsFalse(BattleParts.gameObject.activeSelf);
            yield return Reopen();
            Click("MainMenu/Content/ContinueButton");
            yield return null;

            BattleState fight = game.Session.State.battle;
            Assert.IsTrue(fight.active);
            Assert.AreEqual(2, fight.speed);
            Assert.Greater(fight.elapsed, 1f);
            Assert.IsTrue(BattleParts.gameObject.activeSelf);
            Assert.IsFalse(Find("HUD").gameObject.activeSelf);
        }
    }
}
