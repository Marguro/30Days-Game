using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Recipes.Editor
{
    /// <summary>
    /// Runs by itself when a recipe is created, saved or deleted.
    /// It keeps the RecipeList up to date and warns about mistakes in the recipes.
    /// </summary>
    public class RecipeListUpdater : AssetPostprocessor
    {
        private static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] movedFrom)
        {
            // A deleted asset has no type any more, so any deleted .asset could have been a recipe.
            bool recipesChanged = imported.Any(IsRecipeOrList) || deleted.Any(path => path.EndsWith(".asset"));
            if (!recipesChanged)
                return;

            // Wait until Unity has finished importing before changing another asset.
            EditorApplication.delayCall -= UpdateLists;
            EditorApplication.delayCall += UpdateLists;
        }

        private static bool IsRecipeOrList(string path)
        {
            Type type = AssetDatabase.GetMainAssetTypeAtPath(path);
            return type == typeof(Recipe) || type == typeof(RecipeList);
        }

        private static void UpdateLists()
        {
            List<Recipe> recipes = FindAll<Recipe>();

            foreach (RecipeList list in FindAll<RecipeList>())
            {
                if (list.UpdateRecipes(recipes))
                {
                    EditorUtility.SetDirty(list);
                    AssetDatabase.SaveAssetIfDirty(list);
                }

                WarnAboutMistakes(list);
            }
        }

        private static void WarnAboutMistakes(RecipeList list)
        {
            for (int i = 0; i < list.Recipes.Count; i++)
            {
                Recipe recipe = list.Recipes[i];

                // Just created and not filled in yet.
                if (recipe.materials.Count == 0 && recipe.result == null)
                    continue;

                if (recipe.result == null)
                    Debug.LogWarning($"Recipe \"{recipe.name}\" has no result.", recipe);

                if (recipe.materials.Count == 0 || recipe.materials.Contains(null))
                    Debug.LogWarning($"Recipe \"{recipe.name}\" has an empty material.", recipe);

                if (recipe.materials.Count > list.MaxMaterials)
                    Debug.LogWarning($"Recipe \"{recipe.name}\" needs {recipe.materials.Count} materials, but only {list.MaxMaterials} fit in the pot.", recipe);

                for (int j = 0; j < i; j++)
                {
                    Recipe other = list.Recipes[j];
                    if (recipe.materials.Count > 0 && Recipe.AreSameMaterials(recipe.materials, other.materials))
                        Debug.LogWarning($"Recipes \"{other.name}\" and \"{recipe.name}\" use the same materials. Only \"{other.name}\" can be cooked.", recipe);
                }
            }
        }

        private static List<T> FindAll<T>() where T : ScriptableObject
        {
            return AssetDatabase.FindAssets("t:" + typeof(T).Name)
                .Select(guid => AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(guid)))
                .Where(asset => asset != null)
                .ToList();
        }
    }
}
