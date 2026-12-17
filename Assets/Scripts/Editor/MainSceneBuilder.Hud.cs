using ThirtyDays.Flow;
using ThirtyDays.Presentation;
using ThirtyDays.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace ThirtyDays.EditorTools
{
    public static partial class MainSceneBuilder
    {
        // Numbers that show how they changed, and the day and phase ribbon.
        private static void AddHudFeedback(Transform canvas, GameManager game, AnimationConfig animation)
        {
            font = font != null ? font : LoadOrCreateFont();

            var hud = canvas.GetComponentInChildren<HudView>(true);
            var fields = new SerializedObject(hud);
            foreach (string name in new[] { "energy", "money", "reputation" })
            {
                var label = (TMP_Text)fields.FindProperty(name + "Text").objectReferenceValue;
                Set(hud, name + "Pulse", AddPulse(label, animation));
            }

            var stall = canvas.GetComponentInChildren<StallPanelView>(true);
            var coin = (TMP_Text)new SerializedObject(stall).FindProperty("coinText").objectReferenceValue;
            Set(stall, "coinPulse", AddPulse(coin, animation));

            Set(hud, "banner", BuildBanner(canvas, game, animation));
        }

        private static ValuePulse AddPulse(TMP_Text label, AnimationConfig animation)
        {
            var pulse = label.GetComponent<ValuePulse>();
            if (pulse == null)
                pulse = label.gameObject.AddComponent<ValuePulse>();

            var old = label.transform.Find("Delta");
            TMP_Text delta = old != null ? old.GetComponent<TMP_Text>() : Label(label.transform, "Delta", 36, 0f, 1f);
            Place(delta.rectTransform, new Vector2(0f, -0.55f), new Vector2(1f, 0.15f));
            delta.alignment = label.alignment;
            delta.fontStyle = FontStyles.Bold;

            Set(pulse, "config", animation);
            Set(pulse, "delta", delta);
            return pulse;
        }

        private static BannerView BuildBanner(Transform canvas, GameManager game, AnimationConfig animation)
        {
            Transform root = Child(canvas, "Banner");
            var view = root.gameObject.AddComponent<BannerView>();

            Image ribbon = Box(root, "Content", Color.white);
            Place(ribbon.rectTransform, new Vector2(0.24f, 0.73f), new Vector2(0.76f, 0.84f));
            ribbon.raycastTarget = false;
            var theme = AssetDatabase.LoadAssetAtPath<UiTheme>(PresentationFolder + "/UiTheme.asset");
            var skin = ribbon.gameObject.AddComponent<ThemeSkin>();
            Set(skin, "theme", theme);
            SetRole(skin, "role", UiRole.Window);
            skin.Apply();

            TMP_Text text = Label(ribbon.transform, "Text", 60, 0f, 1f);
            text.alignment = TextAlignmentOptions.Center;
            var painted = text.gameObject.AddComponent<TextSkin>();
            Set(painted, "theme", theme);
            SetRole(painted, "background", UiRole.Window);
            painted.Apply();

            PanelTransition transition = AddTransition(ribbon.transform, animation, ribbon.transform, true);
            Set(view, "game", game);
            Set(view, "ribbon", transition);
            Set(view, "text", text);
            Set(view, "config", animation);

            // Under the short messages and everything above them.
            root.SetSiblingIndex(canvas.Find("Message").GetSiblingIndex());
            return view;
        }
    }
}
