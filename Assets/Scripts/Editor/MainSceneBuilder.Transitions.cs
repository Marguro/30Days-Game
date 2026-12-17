using System.Linq;
using ThirtyDays.Presentation;
using ThirtyDays.UI;
using TMPro;
using UnityEditor;
using UnityEngine;

namespace ThirtyDays.EditorTools
{
    public static partial class MainSceneBuilder
    {
        // Windows that open and close with an animation, and which part of each moves.
        private static void AddTransitions(Transform canvas, AnimationConfig config)
        {
            foreach (string name in new[] { "Shelf", "TownMap", "SaveSlots", "Settings" })
                AddTransition(canvas.Find(name + "/Content"), config, canvas.Find(name + "/Content/Window"), false);

            AddTransition(canvas.Find("MainMenu/Content"), config, null, false);
            AddTransition(canvas.Find("GameResult/Content"), config, null, false);

            Transform message = canvas.Find("Message/Content");
            PanelTransition popup = AddTransition(message, config, message, true);
            Set(canvas.Find("Message").GetComponent<MessageView>(), "transition", popup);

            // Number keys must not act behind these.
            SetArray(canvas.GetComponentInChildren<ActivityPanelView>(true), "blockers",
                new[] { "Shelf", "TownMap", "Stall" }.Select(name => (Object)canvas.Find(name + "/Content").gameObject).ToArray());

            // The "nothing here" line lies under the list, whose paper would cover it.
            var shelf = new SerializedObject(canvas.GetComponentInChildren<ShelfPanelView>(true));
            if (shelf.FindProperty("emptyText").objectReferenceValue is TMP_Text empty)
            {
                empty.transform.SetAsLastSibling();
                empty.raycastTarget = false;
            }
        }

        private static PanelTransition AddTransition(Transform content, AnimationConfig config, Transform moving, bool slides)
        {
            var transition = content.GetComponent<PanelTransition>();
            if (transition == null)
                transition = content.gameObject.AddComponent<PanelTransition>();

            Set(transition, "config", config);
            Set(transition, "moving", moving != null ? (RectTransform)moving : null);
            var serialized = new SerializedObject(transition);
            serialized.FindProperty("slides").boolValue = slides;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return transition;
        }
    }
}
