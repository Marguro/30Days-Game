using System.Collections;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using ThirtyDays.Flow;
using ThirtyDays.Presentation;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace ThirtyDays.Tests
{
    /// <summary>The settings window, the button feel and the effects in the Main scene.</summary>
    public class PresentationTests
    {
        internal sealed class Memory : AnimationSettings.IStore
        {
            private readonly Dictionary<string, bool> values = new Dictionary<string, bool>();

            public bool Read(string key, bool fallback) => values.TryGetValue(key, out bool value) ? value : fallback;

            public void Write(string key, bool value) => values[key] = value;
        }

        private string folder;
        private GameManager game;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            AnimationSettings.UseStore(new Memory());
            folder = Path.Combine(Path.GetTempPath(), "thirtydays-tests", Path.GetRandomFileName());
            GameManager.SaveDirectoryOverride = folder;
            yield return SceneManager.LoadSceneAsync("Main");
            yield return null;
            game = Object.FindAnyObjectByType<GameManager>();
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            yield return SceneManager.LoadSceneAsync("Main");
            AnimationSettings.UseStore(null);
            GameManager.SaveDirectoryOverride = null;
            if (Directory.Exists(folder))
                Directory.Delete(folder, true);
        }

        private static Transform Find(string path)
        {
            Transform found = GameObject.Find("MainCanvas").transform.Find(path);
            Assert.IsNotNull(found, path);
            return found;
        }

        private static Button Button(string path) => Find(path).GetComponent<Button>();

        private static string Label(string path) => Find(path).GetComponentInChildren<TMP_Text>().text;

        private static void Pointer<T>(Button button, ExecuteEvents.EventFunction<T> handler) where T : IEventSystemHandler =>
            ExecuteEvents.Execute(button.gameObject,
                new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left }, handler);

        private static VfxPlayer Vfx => Find("Vfx").GetComponent<VfxPlayer>();

        [Test]
        public void EveryButtonHasTheButtonFeel()
        {
            Transform canvas = GameObject.Find("MainCanvas").transform;
            foreach (Button button in canvas.GetComponentsInChildren<Button>(true))
                Assert.IsNotNull(button.GetComponent<ButtonFeel>(), button.name);
        }

        [UnityTest]
        public IEnumerator TheSettingsWindowSwitchesAnimationsAndStopsTheShop()
        {
            Assert.IsTrue(game.NewGame());
            yield return null;

            Button("Settings/OpenButton").onClick.Invoke();
            yield return null;
            Assert.IsTrue(game.ShopPaused);
            Assert.IsTrue(game.ModalOpen);
            StringAssert.Contains("เปิด", Label("Settings/Content/Window/MasterButton"));

            Button("Settings/Content/Window/MasterButton").onClick.Invoke();
            Assert.IsFalse(AnimationSettings.Master);
            StringAssert.Contains("ปิด", Label("Settings/Content/Window/MasterButton"));
            Assert.IsFalse(Button("Settings/Content/Window/ParticlesButton").interactable);
            Assert.IsFalse(Button("Settings/Content/Window/PreviewButton").interactable);

            Button("Settings/Content/Window/CloseButton").onClick.Invoke();
            yield return null;
            Assert.IsFalse(Find("Settings/Content").gameObject.activeSelf);
            Assert.IsFalse(game.ShopPaused);
            Assert.IsFalse(game.ModalOpen);
        }

        [UnityTest]
        public IEnumerator AClosingWindowStopsTakingClicksThenSwitchesOff()
        {
            Button("Settings/OpenButton").onClick.Invoke();
            yield return new WaitForSecondsRealtime(0.5f);
            GameObject window = Find("Settings/Content").gameObject;
            var group = window.GetComponent<CanvasGroup>();
            Assert.AreEqual(1f, group.alpha, 0.001f);

            Button("Settings/Content/Window/CloseButton").onClick.Invoke();
            Assert.IsTrue(window.activeSelf, "still fading out");
            Assert.IsFalse(group.blocksRaycasts);
            Assert.IsFalse(game.ModalOpen, "the game does not wait for the fade");

            // Opened again half way: it must stay open and take clicks.
            yield return null;
            Button("Settings/OpenButton").onClick.Invoke();
            yield return new WaitForSecondsRealtime(0.5f);
            Assert.IsTrue(window.activeSelf);
            Assert.IsTrue(group.blocksRaycasts);
            Assert.AreEqual(1f, group.alpha, 0.001f);

            Button("Settings/Content/Window/CloseButton").onClick.Invoke();
            yield return new WaitForSecondsRealtime(0.5f);
            Assert.IsFalse(window.activeSelf);
        }

        [UnityTest]
        public IEnumerator WithAnimationsOffAWindowClosesAtOnce()
        {
            AnimationSettings.Master = false;
            Button("Settings/OpenButton").onClick.Invoke();
            GameObject window = Find("Settings/Content").gameObject;
            Assert.AreEqual(1f, window.GetComponent<CanvasGroup>().alpha);

            Button("Settings/Content/Window/CloseButton").onClick.Invoke();
            Assert.IsFalse(window.activeSelf);
            yield break;
        }

        private static PopUpBook Book => Object.FindAnyObjectByType<PopUpBook>();

        private static Transform World(string name)
        {
            foreach (Transform t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include))
                if (t.name == name)
                    return t;

            return null;
        }

        private static IEnumerator OpenMap(GameManager game)
        {
            Assert.IsTrue(game.NewGame());
            yield return null;
            Assert.IsTrue(game.PerformActivity(ThirtyDays.Core.TownSystem.ActivityId));
            yield return new WaitForSecondsRealtime(2.5f);
        }

        private void GoToFirstStall()
        {
            foreach (Button button in Find("TownMap/Content").GetComponentsInChildren<Button>(true))
                if (button.gameObject.name == game.Config.vendors[0].id)
                {
                    button.onClick.Invoke();
                    return;
                }

            Assert.Fail("no vendor button");
        }

        [UnityTest]
        public IEnumerator TheShopFoldsIntoTheTownAndBack()
        {
            Assert.IsTrue(game.NewGame());
            yield return null;
            Transform wall = World("ShopBg");
            Vector3 position = wall.position, scale = wall.localScale;
            GameObject town = World("Town Scene").Find("Parts").gameObject;

            Assert.IsTrue(game.PerformActivity(ThirtyDays.Core.TownSystem.ActivityId));
            Assert.IsTrue(Book.IsTurning);
            Assert.IsFalse(town.activeSelf, "the shop folds first");
            yield return new WaitForSecondsRealtime(2.5f);
            Assert.IsTrue(town.activeSelf);
            Assert.IsTrue(Find("TownMap/Content").gameObject.activeSelf);

            Button("TownMap/Content/Window/CloseButton").onClick.Invoke();
            Assert.IsTrue(Book.IsTurning);
            yield return new WaitForSecondsRealtime(2.5f);
            Assert.IsFalse(town.activeSelf);
            Assert.IsTrue(Find("Activities").gameObject.activeSelf);
            Assert.Less(Vector3.Distance(position, wall.position), 0.001f);
            Assert.Less(Vector3.Distance(scale, wall.localScale), 0.001f);
        }

        [UnityTest]
        public IEnumerator TheTownFoldsAwayTheShopStandsUpAndBack()
        {
            yield return OpenMap(game);
            Assert.IsFalse(Book.IsTurning, "the town has stood up");
            Transform wall = World("Town Scene").Find("Parts/Sky");
            Vector3 position = wall.position, scale = wall.localScale;
            var ui = GameObject.Find("MainCanvas").GetComponent<CanvasGroup>();

            Transform tree = World("Town Scene").Find("Parts/LeftTree");
            float treeHeight = tree.localScale.y;
            GoToFirstStall();
            Assert.IsTrue(Book.IsTurning);
            Assert.IsFalse(ui.blocksRaycasts);
            Assert.IsFalse(Find("Stall/Content").gameObject.activeSelf, "not there yet: the town folds first");
            yield return new WaitForSecondsRealtime(0.2f);
            Assert.Less(tree.localScale.y, treeHeight * 0.99f, "the town is folding");

            yield return new WaitForSecondsRealtime(2f);
            Assert.IsFalse(Book.IsTurning);
            Assert.IsTrue(Find("Stall/Content").gameObject.activeSelf);
            Assert.AreEqual(1f, ui.alpha);
            Assert.IsTrue(ui.blocksRaycasts);
            Assert.Less(Vector3.Distance(position, wall.position), 0.001f);
            Assert.Less(Vector3.Distance(scale, wall.localScale), 0.001f);

            Transform counter = World("Stall Scene").Find("Parts/Counter");
            Vector3 counterAt = counter.position;
            Button("Stall/Content/" + BackButton()).onClick.Invoke();
            yield return new WaitForSecondsRealtime(2.5f);
            Assert.IsFalse(Find("Stall/Content").gameObject.activeSelf);
            Assert.IsTrue(Find("TownMap/Content").gameObject.activeSelf);
            Assert.Less(Vector3.Distance(counterAt, counter.position), 0.001f);
            Assert.AreEqual(1f, ui.alpha);
        }

        private static string BackButton()
        {
            Transform content = Find("Stall/Content");
            foreach (Button button in content.GetComponentsInChildren<Button>(true))
                if (button.GetComponentInChildren<TMP_Text>().text.Contains("Esc"))
                    return Path.Combine(PathFrom(content, button.transform.parent), button.name).Replace('\\', '/');

            Assert.Fail("no back button");
            return null;
        }

        private static string PathFrom(Transform root, Transform t) =>
            t == root ? "" : Path.Combine(PathFrom(root, t.parent), t.name);

        [UnityTest]
        public IEnumerator WithThePopUpOffTheTownShopOpensAtOnce()
        {
            yield return OpenMap(game);
            AnimationSettings.Set(MotionKind.Pages, false);
            GoToFirstStall();
            Assert.IsTrue(Find("Stall/Content").gameObject.activeSelf);
            Assert.IsFalse(Book.IsTurning);
        }

        [UnityTest]
        public IEnumerator LeavingForTheMenuHalfFoldedPutsTheShopBack()
        {
            yield return OpenMap(game);
            Transform wall = World("Town Scene").Find("Parts/Sky");
            Vector3 position = wall.position, scale = wall.localScale;
            GoToFirstStall();
            yield return new WaitForSecondsRealtime(0.2f);
            game.ReturnToMenu();
            yield return new WaitForSecondsRealtime(0.2f);

            Assert.IsFalse(Book.IsTurning);
            Assert.AreEqual(1f, GameObject.Find("MainCanvas").GetComponent<CanvasGroup>().alpha);
            Assert.Less(Vector3.Distance(position, wall.position), 0.001f);
            Assert.Less(Vector3.Distance(scale, wall.localScale), 0.001f);
        }

        [UnityTest]
        public IEnumerator AChangedNumberCountsAndShowsTheDifferenceAndANewRunDoesNot()
        {
            Assert.IsTrue(game.NewGame());
            yield return null;
            TMP_Text money = Find("HUD/Content/Bar/Money").GetComponent<TMP_Text>();
            GameObject delta = money.transform.Find("Delta").gameObject;
            Assert.IsFalse(delta.activeSelf, "nothing has changed yet");
            int before = game.Session.Economy.Money;

            game.Session.Economy.AddMoney(100);
            Assert.IsTrue(delta.activeSelf);
            Assert.AreEqual("+100", delta.GetComponent<TMP_Text>().text);
            yield return new WaitForSecondsRealtime(1.5f);
            StringAssert.EndsWith((before + 100).ToString(), money.text);
            Assert.IsFalse(delta.activeSelf);
            Assert.AreEqual(Vector3.one, money.transform.localScale);

            Assert.IsTrue(game.ReturnToMenu());
            Assert.IsTrue(game.NewGame());
            yield return null;
            Assert.IsFalse(delta.activeSelf, "a new run is not a change");
        }

        [UnityTest]
        public IEnumerator ANewPhaseIsAnnouncedAndTheRibbonLeaves()
        {
            Assert.IsTrue(game.NewGame());
            yield return null;
            GameObject ribbon = Find("Banner/Content").gameObject;
            Assert.IsFalse(ribbon.activeSelf);

            Assert.IsTrue(game.AdvancePhase(game.Session.Days.Phase));
            Assert.IsTrue(ribbon.activeSelf);
            yield return new WaitForSecondsRealtime(2.3f);
            Assert.IsFalse(ribbon.activeSelf);
        }

        [UnityTest]
        public IEnumerator TheMapShowsTheTownAndPutsTheShopBackAfterwards()
        {
            GameObject town = World("Town Scene").Find("Parts").gameObject;
            Assert.IsTrue(game.NewGame());
            yield return null;
            Assert.IsFalse(town.activeSelf);
            GameObject activities = Find("Activities").gameObject;

            Assert.IsTrue(game.PerformActivity(ThirtyDays.Core.TownSystem.ActivityId));
            yield return new WaitForSecondsRealtime(2.5f);
            Assert.IsTrue(town.activeSelf);
            Assert.AreEqual(game.Config.vendors.Count, town.transform.Find("Houses").childCount);
            Assert.IsFalse(activities.activeSelf, "the shop's buttons are not for the town");
            Assert.IsTrue(Find("HUD/Content").gameObject.activeInHierarchy);

            Button("TownMap/Content/Window/CloseButton").onClick.Invoke();
            yield return new WaitForSecondsRealtime(2.5f);
            Assert.IsFalse(town.activeSelf);
            Assert.IsTrue(activities.activeSelf);

            Assert.IsTrue(game.PerformActivity(ThirtyDays.Core.TownSystem.ActivityId));
            yield return null;
            Assert.IsTrue(game.ReturnToMenu());
            yield return null;
            Assert.IsFalse(town.activeSelf);
            Assert.IsTrue(activities.activeSelf);
        }

        private static ItemFlyer Flyer => Find("Vfx").GetComponent<ItemFlyer>();

        [UnityTest]
        public IEnumerator StockingBringsTheRowInAndFliesTheGoodsToTheShelf()
        {
            Assert.IsTrue(game.NewGame());
            yield return null;
            var product = game.Config.products[0];
            ThirtyDays.Core.Stacks.Add(game.Session.State.inventory.warehouse, product.id, 3);
            game.Session.MarkChanged();

            Button("PhaseAction/Content/ShelfButton").onClick.Invoke();
            Transform row = GameObject.Find("MainCanvas").transform.Find("Shelf/Content").GetComponentInChildren<ThirtyDays.UI.ShelfRowView>().transform;
            var group = row.GetComponent<CanvasGroup>();
            Assert.Less(group.alpha, 0.5f, "rows start hidden");
            yield return new WaitForSecondsRealtime(1f);
            Assert.AreEqual(1f, group.alpha);
            Assert.AreEqual(Vector3.one, row.localScale);

            row.Find("addOneButton").GetComponent<Button>().onClick.Invoke();
            Assert.AreEqual(1, game.Session.Shop.OnShelf(product.id), "moved at once");
            Assert.AreEqual(1, Flyer.Count);
            yield return new WaitForSecondsRealtime(1f);
            Assert.AreEqual(0, Flyer.Count);
        }

        [UnityTest]
        public IEnumerator BuyingFliesTheItemIntoTheBag()
        {
            yield return OpenMap(game);
            GoToFirstStall();
            yield return new WaitForSecondsRealtime(3f);
            var row = Find("Stall/Content").GetComponentInChildren<ThirtyDays.UI.StallRowView>();
            Assert.AreEqual(1f, row.GetComponent<CanvasGroup>().alpha, "came in after the pop-up");

            row.transform.Find("FirstButton").GetComponent<Button>().onClick.Invoke();
            Assert.AreEqual(1, Flyer.Count);
            AnimationSettings.Master = false;
            Assert.AreEqual(0, Flyer.Count);
            row.transform.Find("FirstButton").GetComponent<Button>().onClick.Invoke();
            Assert.AreEqual(0, Flyer.Count);
        }

        [UnityTest]
        public IEnumerator AMessageComesAndGoesByItself()
        {
            GameObject message = Find("Message/Content").gameObject;
            game.Show("one");
            game.Show("two");
            Assert.IsTrue(message.activeSelf);
            yield return new WaitForSecondsRealtime(0.5f);
            Assert.AreEqual(1f, message.GetComponent<CanvasGroup>().alpha, 0.001f);
            yield return new WaitForSecondsRealtime(2.6f);
            Assert.IsFalse(message.activeSelf);
        }

        [UnityTest]
        public IEnumerator TheSettingsWindowOpensFromTheMenu()
        {
            Button("Settings/OpenButton").onClick.Invoke();
            yield return null;
            Assert.IsTrue(Find("Settings/Content").gameObject.activeSelf);
        }

        [UnityTest]
        public IEnumerator EffectsPlayEndByThemselvesAndStopWhenSwitchedOff()
        {
            var at = (RectTransform)Find("Settings/OpenButton");
            Vfx.Play("sparkle", at);
            Assert.Greater(Vfx.Count, 0);
            yield return null;
            yield return null;
            VfxBatch drawn = Vfx.GetComponentInChildren<VfxBatch>();
            Assert.Greater(drawn.canvasRenderer.GetMesh().vertexCount, 0, "drawn, not only counted");
            yield return new WaitForSecondsRealtime(1.5f);
            Assert.AreEqual(0, Vfx.Count);

            Vfx.Play("sparkle", at);
            AnimationSettings.Set(MotionKind.Particles, false);
            Assert.AreEqual(0, Vfx.Count);
            Vfx.Play("sparkle", at);
            Assert.AreEqual(0, Vfx.Count);
        }

        [UnityTest]
        public IEnumerator AButtonGrowsUnderThePointerAndRestsWhenAnimationsAreOff()
        {
            Button button = Button("Settings/OpenButton");
            Pointer(button, ExecuteEvents.pointerEnterHandler);
            yield return new WaitForSecondsRealtime(0.4f);
            Assert.Greater(button.transform.localScale.x, 1.01f);

            AnimationSettings.Master = false;
            Assert.AreEqual(1f, button.transform.localScale.x);
            Pointer(button, ExecuteEvents.pointerEnterHandler);
            yield return new WaitForSecondsRealtime(0.4f);
            Assert.AreEqual(1f, button.transform.localScale.x);
        }

        [UnityTest]
        public IEnumerator AClickStillWorksAndShowsItsSparks()
        {
            Button button = Button("Settings/OpenButton");
            Pointer(button, ExecuteEvents.pointerDownHandler);
            Pointer(button, ExecuteEvents.pointerUpHandler);
            Pointer(button, ExecuteEvents.pointerClickHandler);
            Assert.Greater(Vfx.Count, 0);
            yield return null;
            yield return null;
            VfxBatch drawn = Vfx.GetComponentInChildren<VfxBatch>();
            Assert.Greater(drawn.canvasRenderer.GetMesh().vertexCount, 0, "drawn, not only counted");
            yield return null;
            Assert.IsTrue(Find("Settings/Content").gameObject.activeSelf);
        }
    }
}
