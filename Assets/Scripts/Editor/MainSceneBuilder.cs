using System.Collections.Generic;
using System.Linq;
using ThirtyDays.Core;
using ThirtyDays.Flow;
using ThirtyDays.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ThirtyDays.EditorTools
{
    /// <summary>
    /// Creates Assets/Scenes/Main.unity with placeholder UI. Run it again only to regenerate the scene from
    /// scratch: it overwrites hand edits.
    /// </summary>
    public static class MainSceneBuilder
    {
        private const string ScenePath = "Assets/Scenes/Main.unity";
        private const string ConfigPath = "Assets/Data/Game/GameConfig.asset";
        private const string FontPath = "Assets/Fonts/NotoSansThai.ttf";
        private const string FontAssetPath = "Assets/Fonts/NotoSansThai SDF.asset";
        private const string EmojiFontPath = "Assets/Fonts/NotoEmoji.ttf";
        private const string EmojiFontAssetPath = "Assets/Fonts/NotoEmoji SDF.asset";

        private static readonly Color Panel = new Color32(0x2b, 0x1d, 0x14, 0xff);
        private static readonly Color Bar = new Color32(0x4a, 0x2d, 0x18, 0xf0);
        private static readonly Color Gold = new Color32(0xe4, 0x9b, 0x1c, 0xff);
        private static readonly Color Cream = new Color32(0xff, 0xe9, 0xb8, 0xff);

        private static TMP_FontAsset font;

        [MenuItem("Thirty Days/Build Main Scene")]
        public static void Build()
        {

            // Additive, so whatever the developer has open is left alone.
            Scene previous = SceneManager.GetActiveScene();
            bool batch = Application.isBatchMode;
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,
                batch ? NewSceneMode.Single : NewSceneMode.Additive);
            SceneManager.SetActiveScene(scene);

            // Loaded after the new scene exists: creating it unloads assets nothing uses yet.
            GameConfig config = LoadOrCreateConfig();
            font = LoadOrCreateFont();

            var camera = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            camera.tag = "MainCamera";
            camera.transform.position = new Vector3(0f, 0f, -10f);
            Camera cam = camera.GetComponent<Camera>();
            cam.orthographic = true;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Panel;

            var events = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            events.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();

            var managers = new GameObject("GameManager", typeof(GameManager));
            GameManager game = managers.GetComponent<GameManager>();
            Set(game, "config", config);

            var canvasObject = new GameObject("MainCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasObject.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            Transform canvas = canvasObject.transform;

            BuildHud(canvas, game);
            BuildActivities(canvas, game);
            BuildPhaseButton(canvas, game);
            BuildShelfPanel(canvas, game);
            BuildMainMenu(canvas, game);
            BuildResult(canvas, game);
            BuildDebug(canvas, game);
            BuildMessage(canvas, game);

            EditorSceneManager.SaveScene(scene, ScenePath);
            if (!batch)
            {
                SceneManager.SetActiveScene(previous);
                EditorSceneManager.CloseScene(scene, true);
            }

            AddToBuild();
            AssetDatabase.SaveAssets();
            Debug.Log($"Built {ScenePath}");
        }

        private static GameConfig LoadOrCreateConfig()
        {
            var config = AssetDatabase.LoadAssetAtPath<GameConfig>(ConfigPath);
            if (config != null)
                return config;

            EnsureFolder("Assets/Data");
            EnsureFolder("Assets/Data/Game");
            config = ScriptableObject.CreateInstance<GameConfig>();
            AssetDatabase.CreateAsset(config, ConfigPath);
            return config;
        }

        // The Thai font, with the emoji font as its fallback, so any text can hold emoji.
        private static TMP_FontAsset LoadOrCreateFont()
        {
            TMP_FontAsset thai = LoadOrCreateFontAsset(FontPath, FontAssetPath, "NotoSansThai");
            TMP_FontAsset emoji = LoadOrCreateFontAsset(EmojiFontPath, EmojiFontAssetPath, "NotoEmoji");

            if (emoji != null && !thai.fallbackFontAssetTable.Contains(emoji))
            {
                thai.fallbackFontAssetTable.Add(emoji);
                EditorUtility.SetDirty(thai);
            }

            return thai;
        }

        private static TMP_FontAsset LoadOrCreateFontAsset(string fontPath, string assetPath, string name)
        {
            var asset = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(assetPath);
            if (asset != null)
                return asset;

            var source = AssetDatabase.LoadAssetAtPath<Font>(fontPath);
            if (source == null)
                return null;

            // A dynamic font adds each letter to its atlas when it is first needed.
            asset = TMP_FontAsset.CreateFontAsset(source);
            AssetDatabase.CreateAsset(asset, assetPath);
            asset.atlasTexture.name = name + " Atlas";
            asset.material.name = name + " Material";
            AssetDatabase.AddObjectToAsset(asset.atlasTexture, asset);
            AssetDatabase.AddObjectToAsset(asset.material, asset);
            return asset;
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path))
                return;

            int slash = path.LastIndexOf('/');
            AssetDatabase.CreateFolder(path.Substring(0, slash), path.Substring(slash + 1));
        }

        private static void BuildHud(Transform canvas, GameManager game)
        {
            var (view, content) = View<HudView>(canvas, "HUD", game);
            Image bar = Box(content, "Bar", Bar);
            Place(bar.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -110f), Vector2.zero);

            Set(view, "dayText", Label(bar.transform, "Day", 48, 0.02f, 0.16f));
            Set(view, "phaseText", Label(bar.transform, "Phase", 48, 0.17f, 0.34f));
            Set(view, "energyText", Label(bar.transform, "Energy", 40, 0.36f, 0.52f));
            Set(view, "moneyText", Label(bar.transform, "Money", 40, 0.53f, 0.66f));
            Set(view, "reputationText", Label(bar.transform, "Reputation", 40, 0.67f, 0.82f));

            TMP_Text countdown = Label(content, "Countdown", 36, 0f, 1f);
            Place(countdown.rectTransform, new Vector2(0.02f, 0.79f), new Vector2(0.7f, 0.89f));
            Set(view, "countdownText", countdown);

            Button menu = MakeButton(bar.transform, "MenuButton", "หน้าแรก", 36);
            Place((RectTransform)menu.transform, new Vector2(0.85f, 0.15f), new Vector2(0.98f, 0.85f));
            Set(view, "menuButton", menu);
        }

        private static void BuildActivities(Transform canvas, GameManager game)
        {
            var (view, content) = View<ActivityPanelView>(canvas, "Activities", game);
            var area = new GameObject("Area", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            area.transform.SetParent(content, false);
            Place((RectTransform)area.transform, new Vector2(0.1f, 0.42f), new Vector2(0.9f, 0.55f));
            var layout = area.GetComponent<HorizontalLayoutGroup>();
            layout.spacing = 24f;
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandWidth = layout.childForceExpandHeight = true;

            Set(view, "buttonTemplate", MakeButton(content, "ActivityTemplate", "-", 36));
            Set(view, "buttonArea", area.transform);
        }

        private static void BuildPhaseButton(Transform canvas, GameManager game)
        {
            var (view, content) = View<PhaseActionView>(canvas, "PhaseAction", game);
            Button button = MakeButton(content, "PhaseButton", "-", 56);
            Place((RectTransform)button.transform, new Vector2(0.34f, 0.12f), new Vector2(0.66f, 0.25f));
            Set(view, "button", button);
            Set(view, "label", button.GetComponentInChildren<TMP_Text>());
        }

        // The shelf window, and the button that opens it next to the phase button.
        private static void BuildShelfPanel(Transform canvas, GameManager game)
        {
            var (view, content) = View<ShelfPanelView>(canvas, "Shelf", game);
            Stretch(Box(content, "Back", new Color(0f, 0f, 0f, 0.6f)).rectTransform);

            Image window = Box(content, "Window", Panel);
            Place(window.rectTransform, new Vector2(0.2f, 0.1f), new Vector2(0.8f, 0.9f));

            Set(view, "titleText", Text(window.transform, "Title", "-", 56, 0.88f, 0.98f));
            TMP_Text empty = Text(window.transform, "Empty", "ยังไม่มีของในคลัง", 40, 0.55f, 0.65f);
            Set(view, "emptyText", empty);

            // Rows scroll, because the shop can sell many kinds of goods.
            Image scroll = Box(window.transform, "Scroll", new Color(0f, 0f, 0f, 0.25f));
            Place(scroll.rectTransform, new Vector2(0.04f, 0.36f), new Vector2(0.96f, 0.86f));
            var viewport = new GameObject("Viewport", typeof(RectTransform), typeof(RectMask2D));
            viewport.transform.SetParent(scroll.transform, false);
            Stretch((RectTransform)viewport.transform);

            var rows = new GameObject("Rows", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
            rows.transform.SetParent(viewport.transform, false);
            var rowsRect = (RectTransform)rows.transform;
            rowsRect.anchorMin = new Vector2(0f, 1f);
            rowsRect.anchorMax = new Vector2(1f, 1f);
            rowsRect.pivot = new Vector2(0.5f, 1f);
            rowsRect.offsetMin = rowsRect.offsetMax = Vector2.zero;
            var layout = rows.GetComponent<VerticalLayoutGroup>();
            layout.spacing = 8f;
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            rows.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var scrollRect = scroll.gameObject.AddComponent<ScrollRect>();
            scrollRect.horizontal = false;
            scrollRect.viewport = (RectTransform)viewport.transform;
            scrollRect.content = rowsRect;
            scrollRect.scrollSensitivity = 40f;

            Set(view, "rowArea", rows.transform);
            Set(view, "rowTemplate", BuildShelfRow(rows.transform));

            Button fillAll = MakeButton(window.transform, "FillAllButton", "เติมทั้งหมด", 40);
            Place((RectTransform)fillAll.transform, new Vector2(0.05f, 0.26f), new Vector2(0.4f, 0.34f));
            Set(view, "fillAllButton", fillAll);

            Set(view, "upgradeText", Text(window.transform, "UpgradeText", "-", 36, 0.16f, 0.25f));
            Button upgrade = MakeButton(window.transform, "UpgradeButton", "-", 40);
            Place((RectTransform)upgrade.transform, new Vector2(0.05f, 0.04f), new Vector2(0.55f, 0.14f));
            Set(view, "upgradeButton", upgrade);
            Set(view, "upgradeButtonText", upgrade.GetComponentInChildren<TMP_Text>());

            Button close = MakeButton(window.transform, "CloseButton", "ปิด", 40);
            Place((RectTransform)close.transform, new Vector2(0.65f, 0.04f), new Vector2(0.95f, 0.14f));
            Set(view, "closeButton", close);

            Transform phaseContent = canvas.Find("PhaseAction/Content");
            Button open = MakeButton(phaseContent, "ShelfButton", "📦 ชั้นวาง", 40);
            Place((RectTransform)open.transform, new Vector2(0.7f, 0.12f), new Vector2(0.9f, 0.25f));
            Set(view, "openButton", open);
        }

        private static ShelfRowView BuildShelfRow(Transform parent)
        {
            Image row = Box(parent, "RowTemplate", Bar);
            row.gameObject.AddComponent<LayoutElement>().preferredHeight = 90f;
            var view = row.gameObject.AddComponent<ShelfRowView>();

            AddRowIcon(row.transform, view);
            Set(view, "nameText", Label(row.transform, "Name", 36, 0.1f, 0.42f));
            Set(view, "amountText", Label(row.transform, "Amount", 32, 0.42f, 0.65f));

            string[] fields = { "removeButton", "addOneButton", "addFiveButton" };
            string[] labels = { "-1", "+1", "+5" };
            float[] left = { 0.66f, 0.75f, 0.84f };
            for (int i = 0; i < fields.Length; i++)
            {
                Button button = MakeButton(row.transform, fields[i], labels[i], 36);
                Place((RectTransform)button.transform, new Vector2(left[i], 0.12f), new Vector2(left[i] + 0.08f, 0.88f));
                Set(view, fields[i], button);
            }

            return view;
        }

        // The product's picture: a sprite in the Icon image, or its emoji in the IconText label.
        internal static void AddRowIcon(Transform row, ShelfRowView view)
        {
            Image picture = Box(row, "Icon", Color.white);
            picture.preserveAspect = true;
            picture.raycastTarget = false;
            Place(picture.rectTransform, new Vector2(0.02f, 0.1f), new Vector2(0.09f, 0.9f));
            Set(view, "iconImage", picture);

            TMP_Text emoji = Label(row, "IconText", 48, 0.02f, 0.09f);
            emoji.alignment = TextAlignmentOptions.Center;
            Set(view, "iconText", emoji);
        }

        // Adds the shelf window to a Main scene that was built or edited by hand, without rebuilding it.
        internal static void AddShelfPanelToOpenScene(Scene scene)
        {
            font = LoadOrCreateFont();
            Transform canvas = null;
            GameManager game = null;
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                game ??= root.GetComponentInChildren<GameManager>(true);
                Transform found = FindDeep(root.transform, "MainCanvas");
                if (found != null)
                    canvas = found;
            }

            BuildShelfPanel(canvas, game);
        }

        // For a scene made before products could have sprites: gives the row template its picture and emoji labels.
        internal static void AddRowIconsToOpenScene(Scene scene)
        {
            font = LoadOrCreateFont();
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (ShelfRowView view in root.GetComponentsInChildren<ShelfRowView>(true))
                {
                    if (view.transform.Find("Icon") != null)
                        continue;

                    AddRowIcon(view.transform, view);
                    Transform name = view.transform.Find("Name");
                    Place((RectTransform)name, new Vector2(0.1f, 0f), new Vector2(0.42f, 1f));
                }
            }
        }

        private static Transform FindDeep(Transform parent, string name)
        {
            if (parent.name == name)
                return parent;

            foreach (Transform child in parent)
            {
                Transform found = FindDeep(child, name);
                if (found != null)
                    return found;
            }

            return null;
        }

        private static void BuildMainMenu(Transform canvas, GameManager game)
        {
            var (view, content) = View<MainMenuView>(canvas, "MainMenu", game);
            Stretch(Box(content, "Back", Panel).rectTransform);

            Text(content, "Title", "ร้านเสบียง & คัมภีร์เวท", 84, 0.7f, 0.85f);
            Button resume = MakeButton(content, "ContinueButton", "เล่นต่อ", 48);
            Place((RectTransform)resume.transform, new Vector2(0.38f, 0.49f), new Vector2(0.62f, 0.6f));
            Button start = MakeButton(content, "NewGameButton", "เกมใหม่", 48);
            Place((RectTransform)start.transform, new Vector2(0.38f, 0.35f), new Vector2(0.62f, 0.46f));

            Set(view, "continueButton", resume);
            Set(view, "newGameButton", start);
            Set(view, "bestText", Text(content, "Best", "-", 34, 0.18f, 0.28f));
        }

        private static void BuildResult(Transform canvas, GameManager game)
        {
            var (view, content) = View<GameResultView>(canvas, "GameResult", game);
            Stretch(Box(content, "Back", Panel).rectTransform);

            Set(view, "titleText", Text(content, "Title", "-", 90, 0.74f, 0.9f));
            Set(view, "statsText", Text(content, "Stats", "-", 48, 0.38f, 0.72f));
            Set(view, "bestText", Text(content, "Best", "-", 34, 0.29f, 0.36f));

            Button menu = MakeButton(content, "MenuButton", "กลับหน้าแรก", 44);
            Place((RectTransform)menu.transform, new Vector2(0.27f, 0.14f), new Vector2(0.48f, 0.25f));
            Button again = MakeButton(content, "NewGameButton", "เริ่มเกมใหม่", 44);
            Place((RectTransform)again.transform, new Vector2(0.52f, 0.14f), new Vector2(0.73f, 0.25f));
            Set(view, "menuButton", menu);
            Set(view, "newGameButton", again);
        }

        private static void BuildDebug(Transform canvas, GameManager game)
        {
            var root = Child(canvas, "Debug");
            var view = root.gameObject.AddComponent<DebugPanelView>();
            Image box = Box(root, "Content", new Color(0f, 0f, 0f, 0.8f));
            Place(box.rectTransform, new Vector2(0.76f, 0.3f), new Vector2(0.99f, 0.86f));

            string[] names = { "addMoneyButton", "loseReputationButton", "upgradeKitchenButton", "winButton",
                "addGoodsButton" };
            string[] labels = { "เงิน +500", "ชื่อเสียง -10", "อัปเกรดครัว", "ทดสอบฉากชนะ", "ของเข้าคลัง +2" };
            for (int i = 0; i < names.Length; i++)
            {
                Button button = MakeButton(box.transform, names[i], labels[i], 30);
                float top = 0.97f - i * 0.19f;
                Place((RectTransform)button.transform, new Vector2(0.05f, top - 0.17f), new Vector2(0.95f, top));
                Set(view, names[i], button);
            }

            Set(view, "game", game);
            Set(view, "content", box.gameObject);
        }

        private static void BuildMessage(Transform canvas, GameManager game)
        {
            var root = Child(canvas, "Message");
            var view = root.gameObject.AddComponent<MessageView>();
            Image box = Box(root, "Content", new Color(0f, 0f, 0f, 0.85f));
            Place(box.rectTransform, new Vector2(0.2f, 0.63f), new Vector2(0.8f, 0.72f));
            box.raycastTarget = false;

            TMP_Text text = Label(box.transform, "Text", 40, 0f, 1f);
            text.alignment = TextAlignmentOptions.Center;
            Set(view, "game", game);
            Set(view, "content", box.gameObject);
            Set(view, "text", text);
        }

        private static (T view, Transform content) View<T>(Transform canvas, string name, GameManager game) where T : ScreenView
        {
            Transform root = Child(canvas, name);
            T view = root.gameObject.AddComponent<T>();
            Transform content = Child(root, "Content");
            Set(view, "game", game);
            Set(view, "content", content.gameObject);
            return (view, content);
        }

        private static Transform Child(Transform parent, string name)
        {
            var child = new GameObject(name, typeof(RectTransform));
            child.transform.SetParent(parent, false);
            Stretch((RectTransform)child.transform);
            return child.transform;
        }

        private static Image Box(Transform parent, string name, Color color)
        {
            var box = new GameObject(name, typeof(RectTransform), typeof(Image));
            box.transform.SetParent(parent, false);
            Image image = box.GetComponent<Image>();
            image.color = color;
            return image;
        }

        private static TMP_Text Label(Transform parent, string name, float size, float left, float right)
        {
            var label = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            label.transform.SetParent(parent, false);
            var text = label.GetComponent<TextMeshProUGUI>();
            text.font = font;
            text.fontSize = size;
            text.color = Cream;
            text.alignment = TextAlignmentOptions.Left;
            text.raycastTarget = false;
            Place(text.rectTransform, new Vector2(left, 0f), new Vector2(right, 1f));
            return text;
        }

        private static TMP_Text Text(Transform parent, string name, string value, float size, float bottom, float top)
        {
            TMP_Text text = Label(parent, name, size, 0.05f, 0.95f);
            Place(text.rectTransform, new Vector2(0.05f, bottom), new Vector2(0.95f, top));
            text.alignment = TextAlignmentOptions.Center;
            text.text = value;
            return text;
        }

        private static Button MakeButton(Transform parent, string name, string value, float size)
        {
            Image image = Box(parent, name, Gold);
            Button button = image.gameObject.AddComponent<Button>();
            ColorBlock colors = button.colors;
            colors.disabledColor = new Color(0.75f, 0.75f, 0.75f, 0.85f);
            button.colors = colors;

            TMP_Text text = Label(image.transform, "Label", size, 0f, 1f);
            text.alignment = TextAlignmentOptions.Center;
            text.color = Panel;
            text.text = value;
            return button;
        }

        private static void Place(RectTransform rect, Vector2 min, Vector2 max,
            Vector2 offsetMin = default, Vector2 offsetMax = default)
        {
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = offsetMin;
            rect.offsetMax = offsetMax;
        }

        private static void Stretch(RectTransform rect) => Place(rect, Vector2.zero, Vector2.one);

        private static void Set(Object target, string field, Object value)
        {
            var serialized = new SerializedObject(target);
            serialized.FindProperty(field).objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        // Main goes first so a build starts at the menu; other scenes stay in the list.
        private static void AddToBuild()
        {
            var scenes = new List<EditorBuildSettingsScene> { new EditorBuildSettingsScene(ScenePath, true) };
            scenes.AddRange(EditorBuildSettings.scenes.Where(scene => scene.path != ScenePath));
            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }
}
