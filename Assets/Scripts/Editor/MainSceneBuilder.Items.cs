using ThirtyDays.Presentation;
using ThirtyDays.UI;
using TMPro;
using UnityEditor;
using UnityEngine;

namespace ThirtyDays.EditorTools
{
    public static partial class MainSceneBuilder
    {
        // Rows that come in one by one, numbers that swell and items that fly, in the shelf and town shop windows.
        private static void AddItemEffects(Transform canvas, AnimationConfig animation, VfxPlayer vfx)
        {
            font = font != null ? font : LoadOrCreateFont();

            var flyer = vfx.GetComponent<ItemFlyer>();
            if (flyer == null)
                flyer = vfx.gameObject.AddComponent<ItemFlyer>();

            Set(flyer, "config", animation);
            Set(flyer, "vfx", vfx);

            var shelf = canvas.GetComponentInChildren<ShelfPanelView>(true);
            Set(shelf, "flyer", flyer);
            Set(shelf, "vfx", vfx);
            Set(shelf, "entrance", AddEntrance(shelf, animation));
            Set(new SerializedObject(shelf).FindProperty("rowTemplate").objectReferenceValue, "animationConfig", animation);

            var stall = canvas.GetComponentInChildren<StallPanelView>(true);
            Set(stall, "flyer", flyer);
            Set(stall, "entrance", AddEntrance(stall, animation));
            Set(new SerializedObject(stall).FindProperty("rowTemplate").objectReferenceValue, "animationConfig", animation);

            // Where bought things go.
            var coin = (TMP_Text)new SerializedObject(stall).FindProperty("coinText").objectReferenceValue;
            Transform old = coin.transform.parent.Find("Bag");
            TMP_Text bag = old != null ? old.GetComponent<TMP_Text>() : Label(coin.transform.parent, "Bag", 64, 0f, 1f);
            Place(bag.rectTransform, new Vector2(0.66f, 0.855f), new Vector2(0.72f, 0.955f));
            bag.alignment = TextAlignmentOptions.Center;
            bag.text = "🎒";
            bag.color = Panel;
            Set(stall, "bag", bag.rectTransform);
        }

        private static RowEntrance AddEntrance(ScreenView view, AnimationConfig animation)
        {
            var area = (Transform)new SerializedObject(view).FindProperty("rowArea").objectReferenceValue;
            var entrance = area.GetComponent<RowEntrance>();
            if (entrance == null)
                entrance = area.gameObject.AddComponent<RowEntrance>();

            Set(entrance, "config", animation);
            return entrance;
        }
    }
}
