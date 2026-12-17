using System.Linq;
using ThirtyDays.Flow;
using ThirtyDays.Presentation;
using ThirtyDays.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ThirtyDays.EditorTools
{
    public static partial class MainSceneBuilder
    {
        private const string PresentationFolder = "Assets/Data/Presentation";

        // Adds the effects layer, the settings window and the button feel to a scene that lacks them.
        internal static void AddPresentationToOpenScene(Scene scene)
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

            BuildPresentation(canvas, game);
        }

        // Last, so it finds every button, and so effects are drawn above everything.
        private static void BuildPresentation(Transform canvas, GameManager game)
        {
            AnimationConfig animation = LoadOrCreate<AnimationConfig>("AnimationConfig", null);
            VfxConfig effects = LoadOrCreate<VfxConfig>("VfxConfig", DefaultEffects);

            VfxPlayer vfx = BuildVfx(canvas, effects);
            BuildSettings(canvas, game, vfx);
            // Messages stay on top of the settings window, as they do on top of the others.
            canvas.Find("Message").SetAsLastSibling();
            canvas.Find("Vfx").SetAsLastSibling();

            ApplyTheme(canvas);
            AddTransitions(canvas, animation);
            AddTownScene(canvas, animation);
            AddPopUpBook(canvas, game, animation, vfx);
            AddHudFeedback(canvas, game, animation);
            AddItemEffects(canvas, animation, vfx);

            foreach (Button button in canvas.GetComponentsInChildren<Button>(true))
            {
                var feel = button.GetComponent<ButtonFeel>();
                if (feel == null)
                    feel = button.gameObject.AddComponent<ButtonFeel>();

                Set(feel, "config", animation);
                Set(feel, "vfx", vfx);
            }
        }

        private static VfxPlayer BuildVfx(Transform canvas, VfxConfig effects)
        {
            Transform root = Child(canvas, "Vfx");
            var layer = root.gameObject.AddComponent<Canvas>();
            var serialized = new SerializedObject(layer);
            serialized.FindProperty("m_OverrideSorting").boolValue = true;
            serialized.FindProperty("m_SortingOrder").intValue = 100;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            var player = root.gameObject.AddComponent<VfxPlayer>();
            Set(player, "config", effects);
            return player;
        }

        private static void BuildSettings(Transform canvas, GameManager game, VfxPlayer vfx)
        {
            var (view, content) = View<SettingsView>(canvas, "Settings", game);

            Button open = MakeButton(view.transform, "OpenButton", "⚙️ ตั้งค่า", 30);
            Place((RectTransform)open.transform, new Vector2(0.71f, 0.02f), new Vector2(0.83f, 0.095f));
            Set(view, "openButton", open);

            Stretch(Box(content, "Back", new Color(0f, 0f, 0f, 0.75f)).rectTransform);
            Image window = Box(content, "Window", Panel);
            Place(window.rectTransform, new Vector2(0.28f, 0.08f), new Vector2(0.72f, 0.92f));
            Text(window.transform, "Title", "⚙️ ตั้งค่า", 52, 0.89f, 0.99f);

            int rows = 0;
            Button Row(string name)
            {
                Button button = MakeButton(window.transform, name, "-", 32);
                float top = 0.87f - rows++ * 0.105f;
                Place((RectTransform)button.transform, new Vector2(0.08f, top - 0.09f), new Vector2(0.92f, top));
                return button;
            }

            Set(view, "masterButton", Row("MasterButton"));
            var kinds = (MotionKind[])System.Enum.GetValues(typeof(MotionKind));
            SetArray(view, "kindButtons", kinds.Select(kind => (Object)Row(kind + "Button")).ToArray());
            Set(view, "reducedButton", Row("ReducedButton"));

            Button preview = MakeButton(window.transform, "PreviewButton", "✨ ลองเอฟเฟกต์", 32);
            Place((RectTransform)preview.transform, new Vector2(0.08f, 0.03f), new Vector2(0.48f, 0.11f));
            Set(view, "previewButton", preview);
            Button close = MakeButton(window.transform, "CloseButton", "ปิด (Esc)", 32);
            Place((RectTransform)close.transform, new Vector2(0.52f, 0.03f), new Vector2(0.92f, 0.11f));
            Set(view, "closeButton", close);
            Set(view, "vfx", vfx);
        }

        // Never overwrites: what a designer has tuned stays.
        private static T LoadOrCreate<T>(string name, System.Action<T> fill) where T : ScriptableObject
        {
            string path = $"{PresentationFolder}/{name}.asset";
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null)
                return asset;

            EnsureFolder("Assets/Data");
            EnsureFolder(PresentationFolder);
            asset = ScriptableObject.CreateInstance<T>();
            fill?.Invoke(asset);
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        private static void DefaultEffects(VfxConfig config)
        {
            var gold = new Color(1f, 0.82f, 0.36f);
            var pale = new Color(1f, 0.97f, 0.85f);

            config.effects.Add(new VfxEffect
            {
                id = "click", colorA = gold, colorB = pale, count = 9, lifetime = new Vector2(0.25f, 0.5f),
                size = new Vector2(16f, 34f), speed = new Vector2(90f, 260f), gravity = 260f
            });
            config.effects.Add(new VfxEffect
            {
                id = "sparkle", colorA = gold, colorB = pale, count = 45, lifetime = new Vector2(0.6f, 1.2f),
                size = new Vector2(22f, 52f), speed = new Vector2(100f, 420f), gravity = 240f, area = new Vector2(200f, 40f)
            });
        }
    }
}
