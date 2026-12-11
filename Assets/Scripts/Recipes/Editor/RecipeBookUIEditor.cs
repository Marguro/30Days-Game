using UnityEditor;
using UnityEngine;

namespace Recipes.Editor
{
    /// <summary>Adds test buttons under the RecipeBookUI in the Inspector. They only work while playing.</summary>
    [UnityEditor.CustomEditor(typeof(RecipeBookUI))]
    public class RecipeBookUIEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();

            var book = (RecipeBookUI)target;
            GUI.enabled = Application.isPlaying;

            if (GUILayout.Button("Cook Test Materials"))
                book.CookTestMaterials();

            if (GUILayout.Button("Forget Everything"))
                book.Progress.ForgetEverything();

            GUI.enabled = true;
        }
    }
}
