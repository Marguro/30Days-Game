using System.IO;
using ThirtyDays.Presentation;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace ThirtyDays.EditorTools
{
    public static partial class MainSceneBuilder
    {
        private const string ThemeSpriteFolder = "Assets/Sprites/Placeholder/UI";
        private const int SpriteSize = 96;
        private const int SpriteBorder = 32;

        private static readonly Color Paper = new Color32(0xf6, 0xf0, 0xe2, 0xff);
        private static readonly Color PaperShade = new Color32(0xec, 0xe1, 0xc8, 0xff);
        private static readonly Color Trim = new Color32(0xc9, 0xa7, 0x5c, 0xff);
        private static readonly Color Navy = new Color32(0x2f, 0x3b, 0x55, 0xff);
        private static readonly Color InkBrown = new Color32(0x3a, 0x2c, 0x22, 0xff);
        private static readonly Color DeepGold = new Color32(0x8a, 0x62, 0x14, 0xff);

        // Gives every background and its texts their role in the theme. The debug panel stays plain.
        private static void ApplyTheme(Transform canvas)
        {
            UiTheme theme = LoadOrCreate<UiTheme>("UiTheme", DefaultStyles);

            foreach (Image image in canvas.GetComponentsInChildren<Image>(true))
            {
                if (IsDebug(image.transform) || !TryRole(image, out UiRole role))
                    continue;

                var skin = image.GetComponent<ThemeSkin>();
                if (skin == null)
                    skin = image.gameObject.AddComponent<ThemeSkin>();

                Set(skin, "theme", theme);
                SetRole(skin, "role", role);
                skin.Apply();
                EditorUtility.SetDirty(image);

                if (image.TryGetComponent(out Button button))
                    Tint(button);
            }

            foreach (TMP_Text text in canvas.GetComponentsInChildren<TMP_Text>(true))
            {
                // A text takes the colour for whatever is directly behind it, such as not the card but its dark bar.
                Image behind = Behind(text.transform);
                if (IsDebug(text.transform) || behind == null || !behind.TryGetComponent(out ThemeSkin skin)
                    || skin.Role == UiRole.Dim || text.GetComponent<TextSkin>() != null
                    // Lies on a coloured bar, so it stays light.
                    || text.name == "HealthText")
                    continue;

                bool accent = Same(text.color, Gold) && skin.Role != UiRole.Button;
                var painted = text.gameObject.AddComponent<TextSkin>();
                Set(painted, "theme", theme);
                SetRole(painted, "background", skin.Role);
                var serialized = new SerializedObject(painted);
                serialized.FindProperty("accent").boolValue = accent;
                serialized.ApplyModifiedPropertiesWithoutUndo();
                painted.Apply();
                EditorUtility.SetDirty(text);
            }
        }

        // A full screen draws its background beside its texts, not around them.
        private static Image Behind(Transform transform)
        {
            for (; transform != null; transform = transform.parent)
            {
                if (transform.TryGetComponent(out Image image))
                    return image;

                Transform back = transform.parent != null ? transform.parent.Find("Back") : null;
                if (back != null && back.TryGetComponent(out ThemeSkin skin) && skin.Role == UiRole.Screen)
                    return back.GetComponent<Image>();
            }

            return null;
        }

        private static bool IsDebug(Transform transform)
        {
            for (; transform != null; transform = transform.parent)
            {
                if (transform.name == "Debug")
                    return true;
            }

            return false;
        }

        // Told apart by the flat colour the builder gave them. Icons, bars' fills and the map keep their own.
        private static bool TryRole(Image image, out UiRole role)
        {
            Color color = image.color;
            string name = image.name;
            role = UiRole.Window;

            if (image.GetComponent<Button>() != null)
                role = UiRole.Button;
            else if (name == "Back")
                role = color.a < 0.99f ? UiRole.Dim : UiRole.Screen;
            else if (name == "Window" || name == "Result" || name == "Bubble")
                role = UiRole.Window;
            else if (name == "Scroll")
                role = UiRole.Inset;
            else if (name == "RowTemplate")
                role = UiRole.Row;
            else if (name == "Bar")
                role = UiRole.Bar;
            else if (name == "Content" && image.transform.parent.name == "Message")
                role = UiRole.Toast;
            else if (Same(color, Bar))
                role = UiRole.Card;
            else
                return false;

            return true;
        }

        private static bool Same(Color a, Color b) =>
            Mathf.Abs(a.r - b.r) < 0.01f && Mathf.Abs(a.g - b.g) < 0.01f && Mathf.Abs(a.b - b.b) < 0.01f;

        private static void SetRole(Object target, string field, UiRole role)
        {
            var serialized = new SerializedObject(target);
            serialized.FindProperty(field).enumValueIndex = (int)role;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        // Brighter under the pointer, darker when pressed, faded when it can't be used.
        private static void Tint(Button button)
        {
            ColorBlock colors = button.colors;
            colors.normalColor = new Color(0.92f, 0.92f, 0.92f, 1f);
            colors.highlightedColor = Color.white;
            colors.selectedColor = colors.normalColor;
            colors.pressedColor = new Color(0.75f, 0.75f, 0.75f, 1f);
            colors.disabledColor = new Color(0.8f, 0.8f, 0.8f, 0.45f);
            button.colors = colors;
            EditorUtility.SetDirty(button);
        }

        private static void DefaultStyles(UiTheme theme)
        {
            Sprite window = FrameSprite("Window", Paper, Trim, 6f, 2f);
            Sprite button = FrameSprite("Button", Navy, Trim, 4f, 0f);
            Sprite row = FrameSprite("Row", PaperShade, Trim, 3f, 0f);
            Sprite bar = FrameSprite("Bar", Paper, Trim, 4f, 0f);

            void Add(UiRole role, Sprite sprite, Color tint, Color text, Color accent) =>
                theme.styles.Add(new UiStyle { role = role, sprite = sprite, tint = tint, textColor = text, accentColor = accent });

            Add(UiRole.Screen, window, Color.white, InkBrown, DeepGold);
            Add(UiRole.Window, window, Color.white, InkBrown, DeepGold);
            Add(UiRole.Button, button, Color.white, Paper, Trim);
            Add(UiRole.Bar, bar, Color.white, InkBrown, DeepGold);
            Add(UiRole.Row, row, Color.white, InkBrown, DeepGold);
            Add(UiRole.Card, window, Color.white, InkBrown, DeepGold);
            Add(UiRole.Inset, row, new Color(1f, 1f, 1f, 0.6f), InkBrown, DeepGold);
            Add(UiRole.Toast, button, Color.white, Paper, Trim);
            Add(UiRole.Dim, null, new Color(0.08f, 0.1f, 0.18f, 0.72f), Paper, Trim);
        }

        // A placeholder until the real art: a cut-cornered sheet with a gold line, and a second thin line inside.
        private static Sprite FrameSprite(string name, Color fill, Color line, float thickness, float inner)
        {
            string path = $"{ThemeSpriteFolder}/{name}.png";
            var existing = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (existing != null)
                return existing;

            const float cut = 18f;
            var texture = new Texture2D(SpriteSize, SpriteSize, TextureFormat.RGBA32, false);
            for (int y = 0; y < SpriteSize; y++)
            {
                for (int x = 0; x < SpriteSize; x++)
                {
                    // Distance inwards from the nearest edge, the corners being cut off at 45 degrees.
                    float dx = Mathf.Min(x + 0.5f, SpriteSize - x - 0.5f);
                    float dy = Mathf.Min(y + 0.5f, SpriteSize - y - 0.5f);
                    float inside = Mathf.Min(Mathf.Min(dx, dy), (dx + dy - cut) * 0.7071f);

                    Color color = inside < thickness ? line : fill;
                    if (inner > 0f && inside >= thickness + 5f && inside < thickness + 5f + inner)
                        color = line;

                    color.a = Mathf.Clamp01(inside + 0.5f);
                    texture.SetPixel(x, y, color);
                }
            }

            if (!AssetDatabase.IsValidFolder(ThemeSpriteFolder))
                EnsureFolder(ThemeSpriteFolder);

            File.WriteAllBytes(path, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path);

            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.textureType = TextureImporterType.Sprite;
            settings.spriteMode = (int)SpriteImportMode.Single;
            settings.spriteMeshType = SpriteMeshType.FullRect;
            settings.spriteBorder = new Vector4(SpriteBorder, SpriteBorder, SpriteBorder, SpriteBorder);
            settings.mipmapEnabled = false;
            settings.wrapMode = TextureWrapMode.Clamp;
            importer.SetTextureSettings(settings);
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();

            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }
    }
}
