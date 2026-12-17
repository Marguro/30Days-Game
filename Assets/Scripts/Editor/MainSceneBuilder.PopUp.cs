using System.Linq;
using ThirtyDays.Flow;
using ThirtyDays.Presentation;
using ThirtyDays.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ThirtyDays.EditorTools
{
    public static partial class MainSceneBuilder
    {
        // The pop-up book between the shop, the town and the town's shops. The shop's art is the user's own, so its
        // pieces are found by name; what isn't there is left out and can be dragged in by hand.
        private static void AddPopUpBook(Transform canvas, GameManager game, AnimationConfig animation, VfxPlayer vfx)
        {
            Scene scene = canvas.gameObject.scene;
            Transform[] all = scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<Transform>(true))
                .Where(t => !t.IsChildOf(canvas))
                .ToArray();

            Transform Parts(string owner) =>
                all.FirstOrDefault(t => t.name == "Parts" && t.parent != null && t.parent.name == owner);

            var ui = canvas.GetComponent<CanvasGroup>();
            if (ui == null)
                ui = canvas.gameObject.AddComponent<CanvasGroup>();

            // Sparks still show while the rest of the UI is faded out.
            var sparks = canvas.Find("Vfx").GetComponent<CanvasGroup>();
            if (sparks == null)
                sparks = canvas.Find("Vfx").gameObject.AddComponent<CanvasGroup>();
            sparks.ignoreParentGroups = true;
            sparks.blocksRaycasts = false;

            PopUpBook book = all.Select(t => t.GetComponent<PopUpBook>()).FirstOrDefault(found => found != null);
            if (book == null)
            {
                var root = new GameObject("PopUpBook", typeof(PopUpBook));
                SceneManager.MoveGameObjectToScene(root, scene);
                book = root.GetComponent<PopUpBook>();
                var sheet = new GameObject("Page", typeof(SpriteRenderer)).GetComponent<SpriteRenderer>();
                sheet.transform.SetParent(root.transform, false);
                sheet.sortingOrder = -100;
                Set(book, "page", sheet);
            }

            Set(book, "game", game);
            Set(book, "config", animation);
            Set(book, "vfx", vfx);
            Set(book, "view", all.Select(t => t.GetComponent<Camera>()).First(c => c != null));
            Set(book, "ui", ui);
            Set(book, "theme", AssetDatabase.LoadAssetAtPath<UiTheme>(PresentationFolder + "/UiTheme.asset"));

            Transform Named(string name, string parent = null) =>
                all.FirstOrDefault(t => t.name == name && (parent == null || t.parent != null && t.parent.name == parent));

            var serialized = new SerializedObject(book);
            Fill(serialized, "shop",
                new[] { Named("ShopBg"), Named("Player"), Named("Leader"), Named("Table") },
                new[] { Named("Units", "Shelves"), Named("Shop Floor") }, "Default");
            Transform town = Parts("Town Scene");
            Fill(serialized, "town",
                new[] { "Sky", "Hills", "Ground", "Fountain", "LeftTree", "RightTree" }.Select(name => town.Find(name)).ToArray(),
                new[] { town.Find("Houses") }, StallSortingLayer);
            Transform parts = Parts("Stall Scene");
            Fill(serialized, "stall",
                new[] { "Background", "Awning", "Character", "Counter", "Goods" }.Select(name => parts.Find(name)).ToArray(),
                new Transform[0], StallSortingLayer);
            serialized.ApplyModifiedPropertiesWithoutUndo();

            Set(canvas.GetComponentInChildren<TownMapView>(true), "book", book);
            Set(canvas.GetComponentInChildren<StallPanelView>(true), "book", book);
            Set(canvas.GetComponentInChildren<ActivityPanelView>(true), "book", book);
        }

        private static void Fill(SerializedObject book, string set, Transform[] pieces, Transform[] groups, string layer)
        {
            SerializedProperty property = book.FindProperty(set);

            void Put(string field, Transform[] values)
            {
                Transform[] found = values.Where(value => value != null).ToArray();
                SerializedProperty array = property.FindPropertyRelative(field);
                array.arraySize = found.Length;
                for (int i = 0; i < found.Length; i++)
                    array.GetArrayElementAtIndex(i).objectReferenceValue = found[i];
            }

            Put("pieces", pieces);
            Put("groups", groups);
            property.FindPropertyRelative("sortingLayer").stringValue = layer;
        }
    }
}
