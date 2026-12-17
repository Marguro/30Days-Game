using System;
using System.IO;
using System.Linq;
using ThirtyDays.Flow;
using ThirtyDays.Presentation;
using ThirtyDays.Town;
using ThirtyDays.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace ThirtyDays.EditorTools
{
    public static partial class MainSceneBuilder
    {
        private const string TownSpriteFolder = "Assets/Sprites/Placeholder/Town";
        private static readonly Vector2 TownAreaMin = new Vector2(0.06f, 0.1f);
        private static readonly Vector2 TownAreaMax = new Vector2(0.94f, 0.74f);

        // The town behind the map, and the map's window turned into buttons and a title over it.
        private static void AddTownScene(Transform canvas, AnimationConfig animation)
        {
            Scene scene = canvas.gameObject.scene;
            var map = canvas.GetComponentInChildren<TownMapView>(true);

            TownScene town = scene.GetRootGameObjects()
                .Select(root => root.GetComponentInChildren<TownScene>(true))
                .FirstOrDefault(found => found != null);
            if (town == null)
                town = BuildTownScene(scene, animation);

            Set(map, "town", town);
            SetArray(map, "hideWhileOpen", new[] { "Activities", "PhaseAction", "Shelf" }
                .Select(name => (Object)canvas.Find(name).gameObject).ToArray());

            LayOutMapOverTown(canvas);
        }

        private static void LayOutMapOverTown(Transform canvas)
        {
            Transform content = canvas.Find("TownMap/Content");
            var window = (RectTransform)content.Find("Window");
            if (window.Find("TitleRibbon") != null)
                return;

            content.Find("Back").gameObject.SetActive(false);
            window.GetComponent<Image>().enabled = false;
            Stretch(window);
            window.Find("Hint").gameObject.SetActive(false);

            var theme = AssetDatabase.LoadAssetAtPath<UiTheme>(PresentationFolder + "/UiTheme.asset");
            Image ribbon = Box(window, "TitleRibbon", Color.white);
            Place(ribbon.rectTransform, new Vector2(0.37f, 0.82f), new Vector2(0.63f, 0.89f));
            ribbon.raycastTarget = false;
            var skin = ribbon.gameObject.AddComponent<ThemeSkin>();
            Set(skin, "theme", theme);
            SetRole(skin, "role", UiRole.Window);
            skin.Apply();

            var title = (RectTransform)window.Find("Title");
            title.SetParent(ribbon.transform, false);
            Stretch(title);

            var area = (RectTransform)window.Find("Map");
            area.GetComponent<Image>().enabled = false;
            Place(area, TownAreaMin, TownAreaMax);
            area.Find("Road").gameObject.SetActive(false);
            area.Find("Home").gameObject.SetActive(false);

            Place((RectTransform)window.Find("CloseButton"), new Vector2(0.02f, 0.02f), new Vector2(0.2f, 0.095f));

            // Zooming the buttons would slide them off their buildings, so the map only fades.
            var fade = new SerializedObject(content.GetComponent<PanelTransition>());
            fade.FindProperty("moving").objectReferenceValue = null;
            fade.ApplyModifiedPropertiesWithoutUndo();
        }

        private static TownScene BuildTownScene(Scene scene, AnimationConfig animation)
        {
            EnsureSortingLayer(StallSortingLayer);
            Sprite plain = LoadOrCreatePlainSprite();
            Camera camera = scene.GetRootGameObjects()
                .Select(root => root.GetComponentInChildren<Camera>(true))
                .First(found => found != null);

            var root = new GameObject("Town Scene");
            SceneManager.MoveGameObjectToScene(root, scene);
            var town = root.AddComponent<TownScene>();
            var parts = new GameObject("Parts");
            parts.transform.SetParent(root.transform, false);

            StallPart Piece(string name, Vector2 position, Vector2 size, int order, bool cover)
            {
                StallPart part = Part(parts.transform, name, plain, position, size, order, 0f);
                var serialized = new SerializedObject(part);
                serialized.FindProperty("cover").boolValue = cover;
                serialized.ApplyModifiedPropertiesWithoutUndo();
                return part;
            }

            Set(town, "view", camera);
            Set(town, "config", animation);
            Set(town, "parts", parts);
            Set(town, "sky", Piece("Sky", Vector2.zero, new Vector2(19.2f, 10.8f), 0, true));
            Set(town, "hills", Piece("Hills", new Vector2(0f, 2.9f), new Vector2(19.2f, 2.6f), 1, true));
            Set(town, "ground", Piece("Ground", new Vector2(0f, -1.75f), new Vector2(19.2f, 7.3f), 2, true));
            Set(town, "fountain", Piece("Fountain", new Vector2(-6.3f, -2.1f), new Vector2(2.4f, 2f), 5, false));
            Set(town, "leftTree", Piece("LeftTree", new Vector2(-8.3f, 1.4f), new Vector2(1.9f, 2.7f), 6, false));
            Set(town, "rightTree", Piece("RightTree", new Vector2(8.5f, 1.4f), new Vector2(1.9f, 2.7f), 6, false));

            Set(town, "skyArt", TownSprite("Sky", 480, 270, PaintSky));
            Set(town, "hillsArt", TownSprite("Hills", 960, 130, PaintHills));
            Set(town, "groundArt", TownSprite("Ground", 960, 365, PaintGround));
            Set(town, "fountainArt", TownSprite("Fountain", 240, 200, PaintFountain));
            Set(town, "treeArt", TownSprite("Tree", 190, 270, PaintTree));

            var houses = new GameObject("Houses");
            houses.transform.SetParent(parts.transform, false);
            var template = new GameObject("HouseTemplate");
            template.transform.SetParent(root.transform, false);
            var house = template.AddComponent<TownHouse>();

            SpriteRenderer Picture(string name, Sprite sprite, float y, int order)
            {
                var picture = new GameObject(name, typeof(SpriteRenderer)).GetComponent<SpriteRenderer>();
                picture.transform.SetParent(template.transform, false);
                picture.transform.localPosition = new Vector3(0f, y, 0f);
                picture.sprite = sprite;
                picture.sortingLayerName = StallSortingLayer;
                picture.sortingOrder = order;
                return picture;
            }

            Set(house, "walls", Picture("Walls", TownSprite("HouseWalls", 220, 120, PaintWalls), -0.425f, 3));
            Set(house, "roof", Picture("Roof", TownSprite("HouseRoof", 260, 95, PaintRoof), 0.545f, 4));
            Set(town, "houses", houses.transform);
            Set(town, "houseTemplate", house);
            return town;
        }

        // Placeholder art, painted pixel by pixel: x from the left, y from the bottom. Replace with real pictures.
        private static Sprite TownSprite(string name, int width, int height, Func<float, float, Color> paint)
        {
            string path = $"{TownSpriteFolder}/{name}.png";
            var existing = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (existing != null)
                return existing;

            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    // Four samples a pixel, so edges are smooth.
                    Color sum = Color.clear;
                    float solid = 0f;
                    for (int i = 0; i < 4; i++)
                    {
                        Color c = paint(x + 0.25f + 0.5f * (i % 2), y + 0.25f + 0.5f * (i / 2));
                        sum += new Color(c.r * c.a, c.g * c.a, c.b * c.a, c.a);
                        solid += c.a;
                    }

                    texture.SetPixel(x, y, solid > 0f
                        ? new Color(sum.r / solid, sum.g / solid, sum.b / solid, solid / 4f)
                        : Color.clear);
                }
            }

            EnsureFolder("Assets/Sprites/Placeholder");
            EnsureFolder(TownSpriteFolder);
            File.WriteAllBytes(path, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path);

            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.textureType = TextureImporterType.Sprite;
            settings.spriteMode = (int)SpriteImportMode.Single;
            settings.mipmapEnabled = false;
            settings.wrapMode = TextureWrapMode.Clamp;
            importer.SetTextureSettings(settings);
            importer.SaveAndReimport();

            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static Color Rgb(int hex) => new Color32((byte)(hex >> 16), (byte)(hex >> 8), (byte)hex, 255);

        private static bool InEllipse(float x, float y, float cx, float cy, float rx, float ry) =>
            (x - cx) * (x - cx) / (rx * rx) + (y - cy) * (y - cy) / (ry * ry) <= 1f;

        private static bool InBox(float x, float y, float left, float bottom, float right, float top) =>
            x >= left && x <= right && y >= bottom && y <= top;

        private static Color PaintSky(float x, float y)
        {
            Color colour = Color.Lerp(Rgb(0xf6e3d8), Rgb(0x9fc4e6), Mathf.Clamp01((y - 120f) / 150f));
            foreach (Vector2 cloud in new[] { new Vector2(70, 232), new Vector2(205, 250), new Vector2(390, 226) })
            {
                if (InEllipse(x, y, cloud.x, cloud.y, 34, 9) || InEllipse(x, y, cloud.x - 10, cloud.y + 7, 15, 10)
                    || InEllipse(x, y, cloud.x + 12, cloud.y + 6, 17, 11))
                    return Rgb(0xffffff);
            }

            return colour;
        }

        private static Color PaintHills(float x, float y)
        {
            // A castle on the far hill.
            float cx = x - 480f;
            foreach (float tower in new[] { -42f, 0f, 42f })
            {
                float top = tower == 0f ? 96f : 78f;
                if (InBox(cx, y, tower - 11, 30, tower + 11, top))
                    return Rgb(0xd9d3e8);
                if (y > top && y < top + 26 && Mathf.Abs(cx - tower) < 14f * (1f - (y - top) / 26f))
                    return Rgb(0x8f86b8);
            }

            if (InBox(cx, y, -42, 30, 42, 58))
                return Rgb(0xcfc8e0);

            if (y < 58f + 24f * Mathf.Sin(x / 75f) + 10f * Mathf.Sin(x / 29f))
                return Rgb(0x9dbf9a);

            return y < 82f + 26f * Mathf.Sin(x / 130f + 2f) ? Rgb(0xb7cfc0) : Color.clear;
        }

        private static Color PaintGround(float x, float y)
        {
            float edge = 352f + 7f * Mathf.Sin(x / 90f) + 4f * Mathf.Sin(x / 33f);
            if (y > edge)
                return Color.clear;

            // Two paths, one for each row of buildings, and one joining them.
            float upper = 215f + 9f * Mathf.Sin(x / 110f);
            float lower = 82f + 11f * Mathf.Sin(x / 140f + 1f);
            bool path = Mathf.Abs(y - upper) < 19f || Mathf.Abs(y - lower) < 23f
                || y > lower && y < upper && Mathf.Abs(x - 480f - 40f * Mathf.Sin(y / 38f)) < 22f;
            if (path)
                return Rgb(0xe3cfa4);

            Color grass = Color.Lerp(Rgb(0x86ad6c), Rgb(0xaed08f), y / 365f);
            return y > edge - 5f ? Rgb(0x7da265) : grass;
        }

        private static Color PaintWalls(float x, float y)
        {
            Color outline = Rgb(0x6d5240);
            if (InBox(x, y, 92, 0, 128, 52) || InEllipse(x, y, 110, 52, 18, 16))
                return InBox(x, y, 118, 26, 123, 31) ? Rgb(0xc9a75c) : Rgb(0x8a5a3c);

            foreach (float left in new[] { 26f, 154f })
            {
                if (InBox(x, y, left, 46, left + 40, 90))
                {
                    bool frame = !InBox(x, y, left + 4, 50, left + 36, 86) || Mathf.Abs(x - left - 20) < 2 || Mathf.Abs(y - 68) < 2;
                    return frame ? outline : Rgb(0xffe6a3);
                }
            }

            bool edge = x < 5 || x > 215 || y < 7 || y > 115;
            return edge ? outline : Rgb(0xf6ecd8);
        }

        // White, so each vendor's colour tints it.
        private static Color PaintRoof(float x, float y)
        {
            float half = Mathf.Lerp(130f, 62f, y / 92f);
            float from = Mathf.Abs(x - 130f);
            if (y > 92f || from > half)
                return Color.clear;

            if (from > half - 5f || y > 86f || y < 7f)
                return new Color(0.72f, 0.72f, 0.72f);

            return (y % 22f) < 4f ? new Color(0.88f, 0.88f, 0.88f) : Color.white;
        }

        private static Color PaintFountain(float x, float y)
        {
            if (InBox(x, y, 20, 14, 220, 56) || InEllipse(x, y, 120, 14, 100, 14))
                return y > 46 ? Rgb(0xd8d2c8) : Rgb(0xbdb5a8);

            if (InEllipse(x, y, 120, 58, 100, 18))
                return InEllipse(x, y, 120, 58, 88, 12) ? Rgb(0x8fc6e0) : Rgb(0xd8d2c8);

            if (InBox(x, y, 108, 58, 132, 128) || InEllipse(x, y, 120, 130, 46, 11))
                return Rgb(0xcfc8bc);

            // Two arcs of water.
            float spread = Mathf.Abs(x - 120f);
            if (spread < 62f && Mathf.Abs(y - (172f - (spread - 24f) * (spread - 24f) / 18f)) < 4f && y > 76f)
                return Rgb(0xbfe3f2);

            return Color.clear;
        }

        private static Color PaintTree(float x, float y)
        {
            if (InEllipse(x, y, 95, 190, 68, 66) || InEllipse(x, y, 50, 150, 48, 46) || InEllipse(x, y, 140, 152, 48, 46))
                return InEllipse(x, y, 74, 204, 30, 26) ? Rgb(0x86b874) : Rgb(0x6ea35f);

            return InBox(x, y, 82, 0, 108, 130) ? Rgb(0x8a6244) : Color.clear;
        }
    }
}
