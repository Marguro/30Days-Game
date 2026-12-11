using System.Collections.Generic;
using Items;
using UnityEngine;

namespace Recipes
{
    /// <summary>
    /// Every recipe in the game, in the order the book shows them.
    /// New recipe assets are added at the end by themselves (see RecipeListUpdater).
    /// </summary>
    [CreateAssetMenu(fileName = "RecipeList", menuName = "Scriptable Objects/Recipe List")]
    public class RecipeList : ScriptableObject
    {
        [Tooltip("How many materials fit in the pot.")]
        [SerializeField, Range(1, 5)] private int maxMaterials = 3;

        [Tooltip("Drag to change the order in the book.")]
        [SerializeField] private List<Recipe> recipes = new List<Recipe>();

        public int MaxMaterials => maxMaterials;
        public IReadOnlyList<Recipe> Recipes => recipes;

        /// <summary>The recipe that uses exactly these materials, or null if there is none (a failed experiment).</summary>
        public Recipe FindRecipe(IReadOnlyList<Item> materials)
        {
            // An empty pot makes nothing.
            if (materials.Count == 0)
                return null;

            foreach (Recipe recipe in recipes)
            {
                if (recipe != null && Recipe.AreSameMaterials(recipe.materials, materials))
                    return recipe;
            }

            return null;
        }

#if UNITY_EDITOR
        /// <summary>Editor only: adds the new recipes and removes the deleted ones. True if something changed.</summary>
        public bool UpdateRecipes(IEnumerable<Recipe> allRecipes)
        {
            bool changed = recipes.RemoveAll(recipe => recipe == null) > 0;

            foreach (Recipe recipe in allRecipes)
            {
                if (recipes.Contains(recipe))
                    continue;

                recipes.Add(recipe);
                changed = true;
            }

            return changed;
        }
#endif
    }
}
