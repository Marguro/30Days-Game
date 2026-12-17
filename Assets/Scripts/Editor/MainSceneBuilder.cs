using System.Collections.Generic;
using System.Linq;
using ThirtyDays.Core;
using ThirtyDays.Flow;
using ThirtyDays.Town;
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
    public static partial class MainSceneBuilder
    {
        private const string PlainSpritePath = "Assets/Sprites/Placeholder/White.png";
        private const string StallSortingLayer = "Stall";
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
            BuildTown(canvas, game);
            BuildBattle(canvas, game);
            BuildMainMenu(canvas, game);
            BuildResult(canvas, game);
            BuildDebug(canvas, game);
            BuildSaveSlots(canvas, game);
            BuildMessage(canvas, game);
            BuildPresentation(canvas, game);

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

        // The town: a map window and, on top of it, the window of one stall.
        private static void BuildTown(Transform canvas, GameManager game)
        {
            StallPanelView stall = BuildStall(canvas, game);
            BuildTownMap(canvas, game, stall);
            stall.transform.SetAsLastSibling();
        }

        private static void BuildTownMap(Transform canvas, GameManager game, StallPanelView stall)
        {
            var (view, content) = View<TownMapView>(canvas, "TownMap", game);
            Stretch(Box(content, "Back", new Color(0f, 0f, 0f, 0.6f)).rectTransform);

            Image window = Box(content, "Window", new Color32(0xf3, 0xe6, 0xc8, 0xff));
            Place(window.rectTransform, new Vector2(0.18f, 0.12f), new Vector2(0.82f, 0.88f));

            Color ink = new Color32(0x3b, 0x2a, 0x14, 0xff);
            TMP_Text title = Free(window.transform, "Title", "🗺 แผนที่เมือง", 56, new Vector2(0.05f, 0.88f), new Vector2(0.95f, 0.98f));
            title.color = ink;
            TMP_Text hint = Free(window.transform, "Hint", "เลือกร้านที่จะไปดู/คุย/ซื้อของ", 30, new Vector2(0.05f, 0.8f), new Vector2(0.95f, 0.88f));
            hint.color = ink;

            Image area = Box(window.transform, "Map", new Color32(0xa9, 0xcf, 0x8a, 0xff));
            Place(area.rectTransform, new Vector2(0.04f, 0.18f), new Vector2(0.96f, 0.78f));
            Image road = Box(area.transform, "Road", new Color32(0xd9, 0xc0, 0x8f, 0xff));
            Place(road.rectTransform, new Vector2(0f, 0.44f), new Vector2(1f, 0.56f));
            TMP_Text home = Free(area.transform, "Home", "🏠\nร้านคุณ", 30, new Vector2(0.01f, 0.38f), new Vector2(0.15f, 0.62f));
            home.color = ink;

            Button template = MakeButton(area.transform, "StallTemplate", "-", 30);
            var rect = (RectTransform)template.transform;
            rect.sizeDelta = new Vector2(320f, 100f);
            Set(view, "buttonArea", area.rectTransform);
            Set(view, "buttonTemplate", template);

            Button close = MakeButton(window.transform, "CloseButton", "กลับร้าน (Esc)", 38);
            Place((RectTransform)close.transform, new Vector2(0.64f, 0.04f), new Vector2(0.96f, 0.14f));
            Set(view, "closeButton", close);
            Set(view, "stall", stall);
        }

        private static StallPanelView BuildStall(Transform canvas, GameManager game)
        {
            var (view, content) = View<StallPanelView>(canvas, "Stall", game);
            Set(view, "scene", BuildStallScene(canvas.gameObject.scene));
            SetArray(view, "hideWhileOpen", ShopUi(canvas));

            Color ink = new Color32(0x3b, 0x2a, 0x14, 0xff);
            Image bubble = Box(content, "Bubble", new Color32(0xff, 0xf6, 0xe0, 0xff));
            Place(bubble.rectTransform, new Vector2(0.03f, 0.6f), new Vector2(0.44f, 0.84f));
            TMP_Text speech = Free(bubble.transform, "Speech", "-", 38, new Vector2(0.04f, 0.06f), new Vector2(0.96f, 0.94f), TextAlignmentOptions.TopLeft);
            speech.color = ink;
            speech.textWrappingMode = TextWrappingModes.Normal;
            Set(view, "speechText", speech);

            Set(view, "moodText", Free(content, "Mood", "😐", 64, new Vector2(0.27f, 0.46f), new Vector2(0.34f, 0.56f)));

            Image bar = Box(content, "Bar", new Color(0.2f, 0.12f, 0.05f, 0.92f));
            Place(bar.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0.2f));
            TMP_Text npc = Free(bar.transform, "Name", "-", 40, new Vector2(0.02f, 0.72f), new Vector2(0.3f, 0.98f), TextAlignmentOptions.Left);
            npc.color = Gold;
            Set(view, "nameText", npc);
            TMP_Text hearts = Free(bar.transform, "Hearts", "", 36, new Vector2(0.02f, 0.46f), new Vector2(0.5f, 0.72f), TextAlignmentOptions.Left);
            hearts.color = new Color32(0xff, 0x7a, 0x93, 0xff);
            Set(view, "heartsText", hearts);
            Set(view, "closenessText", Free(bar.transform, "Closeness", "", 28, new Vector2(0.02f, 0.26f), new Vector2(0.5f, 0.46f), TextAlignmentOptions.Left));

            Button talk = MakeButton(bar.transform, "TalkButton", "💬 ชวนคุย", 28);
            Place((RectTransform)talk.transform, new Vector2(0.02f, 0.03f), new Vector2(0.3f, 0.25f));
            Set(view, "talkButton", talk);
            Set(view, "talkButtonText", talk.GetComponentInChildren<TMP_Text>());

            Set(view, "coinText", Free(content, "Coins", "💰", 44, new Vector2(0.52f, 0.86f), new Vector2(0.72f, 0.92f), TextAlignmentOptions.Left));
            Button back = MakeButton(content, "BackButton", "🗺 กลับแผนที่ (Esc)", 30);
            Place((RectTransform)back.transform, new Vector2(0.76f, 0.855f), new Vector2(0.97f, 0.925f));
            Set(view, "backButton", back);

            string[] tabNames = { "🥬 วัตถุดิบ", "🖋️ หมึก", "📕 ตำราเวท" };
            var tabs = new Button[tabNames.Length];
            float[] left = { 0.52f, 0.69f, 0.83f };
            float[] right = { 0.68f, 0.82f, 0.97f };
            for (int i = 0; i < tabs.Length; i++)
            {
                tabs[i] = MakeButton(content, "Tab" + i, tabNames[i], 30);
                Place((RectTransform)tabs[i].transform, new Vector2(left[i], 0.79f), new Vector2(right[i], 0.845f));
            }

            SetArray(view, "tabButtons", tabs);

            Image scroll = Box(content, "Scroll", new Color(0f, 0f, 0f, 0.25f));
            Place(scroll.rectTransform, new Vector2(0.52f, 0.23f), new Vector2(0.97f, 0.78f));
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
            layout.spacing = 10f;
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
            Set(view, "rowTemplate", BuildStallRow(rows.transform));
            return view;
        }

        // The UI that a stall covers.
        internal static Object[] ShopUi(Transform canvas) =>
            new[] { "HUD", "Activities", "PhaseAction" }.Select(name => (Object)canvas.Find(name).gameObject).ToArray();

        // The stall's surroundings, as world objects in front of the shop. Positions are for a 16:9 screen.
        internal static StallScene BuildStallScene(Scene scene)
        {
            font = font != null ? font : LoadOrCreateFont();
            EnsureSortingLayer(StallSortingLayer);
            Sprite plain = LoadOrCreatePlainSprite();

            GameObject[] roots = scene.GetRootGameObjects();
            Camera camera = roots.Select(root => root.GetComponentInChildren<Camera>(true)).First(found => found != null);
            Transform environment = roots.FirstOrDefault(root => root.name == "=== ENVIRONMENT ===")?.transform;

            var holder = new GameObject("Stall Scene", typeof(StallScene));
            SceneManager.MoveGameObjectToScene(holder, scene);
            holder.transform.SetParent(environment, false);
            holder.transform.position = new Vector3(camera.transform.position.x, camera.transform.position.y, 0f);
            var parts = new GameObject("Parts");
            parts.transform.SetParent(holder.transform, false);

            float height = camera.orthographicSize * 2f;
            float width = height * 16f / 9f;
            Vector2 At(float x, float y) => new Vector2((x - 0.5f) * width, (y - 0.5f) * height);

            var view = holder.GetComponent<StallScene>();
            Set(view, "view", camera);
            Set(view, "parts", parts);
            Set(view, "background", Part(parts.transform, "Background", plain, At(0.5f, 0.5f), new Vector2(width, height), 0, 0f, true));
            Set(view, "awning", Part(parts.transform, "Awning", plain, At(0.5f, 0.965f), new Vector2(width, height * 0.07f), 1, 0f));
            Set(view, "character", Part(parts.transform, "Character", plain, At(0.18f, 0.45f), new Vector2(width * 0.22f, height * 0.28f), 2, 20f));
            Set(view, "counter", Part(parts.transform, "Counter", plain, At(0.25f, 0.255f), new Vector2(width * 0.46f, height * 0.11f), 3, 0f));
            Set(view, "goods", Part(parts.transform, "Goods", plain, At(0.25f, 0.26f), new Vector2(width * 0.4f, height * 0.09f), 4, 7f));
            return view;
        }

        // One part of the stall. An emoji size above zero gives it an emoji placeholder instead of a flat colour.
        private static StallPart Part(Transform parent, string name, Sprite plain, Vector2 position, Vector2 size,
            int order, float emojiSize, bool cover = false)
        {
            var root = new GameObject(name, typeof(StallPart));
            root.transform.SetParent(parent, false);
            root.transform.localPosition = position;
            var part = root.GetComponent<StallPart>();

            var picture = new GameObject("Sprite", typeof(SpriteRenderer)).GetComponent<SpriteRenderer>();
            picture.transform.SetParent(root.transform, false);
            picture.sprite = plain;
            picture.sortingLayerName = StallSortingLayer;
            picture.sortingOrder = order;
            Set(part, "picture", picture);
            Set(part, "plain", plain);

            if (emojiSize > 0f)
            {
                var emoji = new GameObject("Emoji", typeof(TextMeshPro)).GetComponent<TextMeshPro>();
                emoji.transform.SetParent(root.transform, false);
                emoji.font = font;
                emoji.fontSize = emojiSize;
                emoji.color = Panel;
                emoji.alignment = TextAlignmentOptions.Center;
                emoji.textWrappingMode = TextWrappingModes.NoWrap;
                emoji.rectTransform.sizeDelta = size;
                emoji.sortingLayerID = SortingLayer.NameToID(StallSortingLayer);
                emoji.sortingOrder = order;
                Set(part, "emoji", emoji);
            }

            var serialized = new SerializedObject(part);
            serialized.FindProperty("size").vector2Value = size;
            serialized.FindProperty("cover").boolValue = cover;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return part;
        }

        // Added last, so it draws in front of the shop's layers.
        private static void EnsureSortingLayer(string name)
        {
            if (SortingLayer.layers.Any(layer => layer.name == name))
                return;

            var manager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            SerializedProperty layers = manager.FindProperty("m_SortingLayers");
            layers.arraySize++;
            SerializedProperty added = layers.GetArrayElementAtIndex(layers.arraySize - 1);
            added.FindPropertyRelative("name").stringValue = name;
            added.FindPropertyRelative("uniqueID").intValue = 1735289204;
            added.FindPropertyRelative("locked").boolValue = false;
            manager.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssets();
        }

        // A white square one unit wide, tinted by parts that have no art yet.
        private static Sprite LoadOrCreatePlainSprite()
        {
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(PlainSpritePath);
            if (sprite != null)
                return sprite;

            EnsureFolder("Assets/Sprites");
            EnsureFolder("Assets/Sprites/Placeholder");
            var texture = new Texture2D(4, 4);
            texture.SetPixels32(Enumerable.Repeat(new Color32(255, 255, 255, 255), 16).ToArray());
            System.IO.File.WriteAllBytes(PlainSpritePath, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(PlainSpritePath);

            var importer = (TextureImporter)AssetImporter.GetAtPath(PlainSpritePath);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 4f;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(PlainSpritePath);
        }

        private static StallRowView BuildStallRow(Transform parent)
        {
            Image row = Box(parent, "RowTemplate", Bar);
            row.gameObject.AddComponent<LayoutElement>().preferredHeight = 100f;
            var view = row.gameObject.AddComponent<StallRowView>();

            Image picture = Box(row.transform, "Icon", Color.white);
            picture.preserveAspect = true;
            picture.raycastTarget = false;
            Place(picture.rectTransform, new Vector2(0.02f, 0.1f), new Vector2(0.11f, 0.9f));
            Set(view, "iconImage", picture);
            Set(view, "iconText", Free(row.transform, "IconText", "", 54, new Vector2(0.02f, 0.05f), new Vector2(0.11f, 0.95f)));

            Set(view, "nameText", Free(row.transform, "Name", "-", 32, new Vector2(0.12f, 0.5f), new Vector2(0.58f, 1f), TextAlignmentOptions.Left));
            TMP_Text detail = Free(row.transform, "Detail", "", 26, new Vector2(0.12f, 0f), new Vector2(0.58f, 0.5f), TextAlignmentOptions.Left);
            detail.color = new Color(Cream.r, Cream.g, Cream.b, 0.75f);
            Set(view, "detailText", detail);

            Button first = MakeButton(row.transform, "FirstButton", "ซื้อ", 28);
            Place((RectTransform)first.transform, new Vector2(0.59f, 0.15f), new Vector2(0.78f, 0.85f));
            Set(view, "firstButton", first);
            Button second = MakeButton(row.transform, "SecondButton", "ซื้อ 5", 28);
            Place((RectTransform)second.transform, new Vector2(0.8f, 0.15f), new Vector2(0.98f, 0.85f));
            Set(view, "secondButton", second);
            return view;
        }

        // A label placed anywhere in its parent.
        private static TMP_Text Free(Transform parent, string name, string value, float size, Vector2 min, Vector2 max,
            TextAlignmentOptions alignment = TextAlignmentOptions.Center)
        {
            TMP_Text text = Label(parent, name, size, 0f, 1f);
            Place(text.rectTransform, min, max);
            text.alignment = alignment;
            text.text = value;
            return text;
        }

        private static void SetArray(Object target, string field, Object[] values)
        {
            var serialized = new SerializedObject(target);
            SerializedProperty array = serialized.FindProperty(field);
            array.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++)
                array.GetArrayElementAtIndex(i).objectReferenceValue = values[i];

            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        // Adds the town windows to a Main scene that was built or edited by hand, without rebuilding it.
        internal static void AddTownToOpenScene(Scene scene)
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

            BuildTown(canvas, game);

            // Messages and the debug panel stay on top of every window.
            foreach (string name in new[] { "Debug", "Message" })
                canvas.Find(name)?.SetAsLastSibling();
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

        // The slot window, its always-there button, and the menu's "load game" button that opens it.
        internal static void BuildSaveSlots(Transform canvas, GameManager game)
        {
            font = font != null ? font : LoadOrCreateFont();
            var (view, content) = View<SaveSlotsView>(canvas, "SaveSlots", game);

            Button open = MakeButton(view.transform, "OpenButton", "💾 เซฟ/โหลด", 30);
            Place((RectTransform)open.transform, new Vector2(0.84f, 0.02f), new Vector2(0.99f, 0.095f));
            Set(view, "openButton", open);

            Stretch(Box(content, "Back", new Color(0f, 0f, 0f, 0.75f)).rectTransform);
            Image window = Box(content, "Window", Panel);
            Place(window.rectTransform, new Vector2(0.18f, 0.06f), new Vector2(0.82f, 0.94f));
            Set(view, "titleText", Text(window.transform, "Title", "-", 52, 0.9f, 0.99f));

            Image scroll = Box(window.transform, "Scroll", new Color(0f, 0f, 0f, 0.25f));
            Place(scroll.rectTransform, new Vector2(0.03f, 0.12f), new Vector2(0.97f, 0.89f));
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
            Set(view, "rowTemplate", BuildSaveSlotRow(rows.transform));

            Button close = MakeButton(window.transform, "CloseButton", "ปิด (Esc)", 36);
            Place((RectTransform)close.transform, new Vector2(0.64f, 0.02f), new Vector2(0.97f, 0.1f));
            Set(view, "closeButton", close);

            // The menu: the new button takes the best score's place, which moves down.
            Transform menu = canvas.Find("MainMenu/Content");
            Button load = MakeButton(menu, "LoadButton", "โหลดเกม", 48);
            Place((RectTransform)load.transform, new Vector2(0.38f, 0.21f), new Vector2(0.62f, 0.32f));
            Place((RectTransform)menu.Find("Best"), new Vector2(0.05f, 0.09f), new Vector2(0.95f, 0.19f));
            var menuView = menu.parent.GetComponent<MainMenuView>();
            Set(menuView, "loadButton", load);
            Set(menuView, "slots", view);
        }

        private static SaveSlotRowView BuildSaveSlotRow(Transform parent)
        {
            Image row = Box(parent, "RowTemplate", Bar);
            row.gameObject.AddComponent<LayoutElement>().preferredHeight = 98f;
            var view = row.gameObject.AddComponent<SaveSlotRowView>();

            Set(view, "titleText", Free(row.transform, "Name", "-", 30, new Vector2(0.02f, 0.62f), new Vector2(0.55f, 0.98f), TextAlignmentOptions.Left));
            TMP_Text detail = Free(row.transform, "Detail", "", 24, new Vector2(0.02f, 0.02f), new Vector2(0.55f, 0.64f), TextAlignmentOptions.Left);
            detail.color = new Color(Cream.r, Cream.g, Cream.b, 0.75f);
            Set(view, "detailText", detail);

            string[] fields = { "saveButton", "loadButton", "deleteButton" };
            string[] names = { "SaveButton", "LoadButton", "DeleteButton" };
            float[] left = { 0.56f, 0.71f, 0.86f };
            for (int i = 0; i < fields.Length; i++)
            {
                Button button = MakeButton(row.transform, names[i], "-", 26);
                Place((RectTransform)button.transform, new Vector2(left[i], 0.15f), new Vector2(left[i] + 0.13f, 0.85f));
                Set(view, fields[i], button);
            }

            return view;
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
            AddDebugInventory(box.transform, game);
            AddDebugTestFight(canvas, box.transform, view);
        }

        // The list of what the run owns, to the far left of the debug buttons.
        internal static void AddDebugInventory(Transform debugBox, GameManager game)
        {
            font = font != null ? font : LoadOrCreateFont();
            var (view, content) = View<DebugInventoryView>(debugBox, "Inventory", game);

            // The debug box covers x 0.76-0.99 and y 0.3-0.86 of the screen; these anchors reach outside it.
            Image panel = Box(content, "Panel", new Color(0f, 0f, 0f, 0.85f));
            Place(panel.rectTransform, new Vector2(-3.26f, -0.36f), new Vector2(-1.8f, 0.86f));
            panel.gameObject.AddComponent<RectMask2D>();

            TMP_Text list = Label(panel.transform, "List", 28, 0f, 1f);
            list.alignment = TextAlignmentOptions.TopLeft;
            list.textWrappingMode = TextWrappingModes.Normal;
            list.raycastTarget = false;
            RectTransform rect = list.rectTransform;
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(1f, 1f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.offsetMin = new Vector2(16f, 0f);
            rect.offsetMax = new Vector2(-16f, 0f);
            list.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var scroll = panel.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.viewport = panel.rectTransform;
            scroll.content = rect;
            scroll.scrollSensitivity = 40f;
            Set(view, "text", list);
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
