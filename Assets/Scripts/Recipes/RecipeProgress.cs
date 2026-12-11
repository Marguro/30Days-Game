using System;
using System.Collections.Generic;
using Items;
using UnityEngine;

namespace Recipes
{
    /// <summary>How many times the player has cooked one recipe.</summary>
    [Serializable]
    public class CookedRecipe
    {
        public Recipe recipe;
        [Min(1)] public int timesCooked = 1;
    }

    /// <summary>Materials the player tried that don't make anything.</summary>
    [Serializable]
    public class FailedMix
    {
        public List<Item> materials = new List<Item>();
    }

    /// <summary>
    /// What the player has found out so far: the recipes they cooked and the mixes that failed.
    /// Everything a save system needs is in these two lists. Until there is one, they reset when Play stops.
    /// </summary>
    public class RecipeProgress : MonoBehaviour
    {
        [Tooltip("What the player has cooked at the start. A recipe in this list is unlocked.")]
        [SerializeField] private List<CookedRecipe> cookedRecipes = new List<CookedRecipe>();

        [Tooltip("What the player has failed at the start, oldest first.")]
        [SerializeField] private List<FailedMix> failedMixes = new List<FailedMix>();

        public IReadOnlyList<FailedMix> FailedMixes => failedMixes;

        /// <summary>A recipe was cooked or a mix failed.</summary>
        public event Action Changed;

        /// <summary>A recipe unlocks the first time it is cooked.</summary>
        public bool IsUnlocked(Recipe recipe)
        {
            return GetTimesCooked(recipe) > 0;
        }

        public int GetTimesCooked(Recipe recipe)
        {
            CookedRecipe cooked = cookedRecipes.Find(entry => entry.recipe == recipe);
            return cooked != null ? cooked.timesCooked : 0;
        }

        public void AddCooked(Recipe recipe)
        {
            CookedRecipe cooked = cookedRecipes.Find(entry => entry.recipe == recipe);
            if (cooked != null)
                cooked.timesCooked++;
            else
                cookedRecipes.Add(new CookedRecipe { recipe = recipe });

            Changed?.Invoke();
        }

        /// <summary>Remembers a failed mix. The same materials are only remembered once, in any order.</summary>
        public void AddFailed(IReadOnlyList<Item> materials)
        {
            if (materials.Count == 0 || HasFailed(materials))
                return;

            failedMixes.Add(new FailedMix { materials = new List<Item>(materials) });
            Changed?.Invoke();
        }

        public bool HasFailed(IReadOnlyList<Item> materials)
        {
            return failedMixes.Exists(mix => Recipe.AreSameMaterials(mix.materials, materials));
        }

        public void ForgetEverything()
        {
            cookedRecipes.Clear();
            failedMixes.Clear();
            Changed?.Invoke();
        }

        // Runs when a value changes in the Inspector, so the book follows it while playing.
        private void OnValidate()
        {
            Changed?.Invoke();
        }
    }
}
