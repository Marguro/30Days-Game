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
    /// It is an asset, like the Wallet, so the book and the pot share it, and it is kept when the minigame closes.
    /// It starts again from the start lists every time the game starts.
    /// Everything a save system needs is in the two "while playing" lists.
    /// </summary>
    [CreateAssetMenu(fileName = "RecipeProgress", menuName = "Scriptable Objects/Recipe Progress")]
    public class RecipeProgress : ScriptableObject
    {
        [Tooltip("What the player has cooked when the game starts. A recipe in this list is unlocked.")]
        [SerializeField] private List<CookedRecipe> startCookedRecipes = new List<CookedRecipe>();

        [Tooltip("What the player has failed when the game starts, oldest first.")]
        [SerializeField] private List<FailedMix> startFailedMixes = new List<FailedMix>();

        [Header("While playing (starts again when Play starts)")]
        [SerializeField] private List<CookedRecipe> cookedRecipes = new List<CookedRecipe>();
        [SerializeField] private List<FailedMix> failedMixes = new List<FailedMix>();

        [NonSerialized] private bool hasStarted;

        public IReadOnlyList<FailedMix> FailedMixes
        {
            get
            {
                StartIfNeeded();
                return failedMixes;
            }
        }

        /// <summary>A recipe was cooked or a mix failed.</summary>
        public event Action Changed;

        /// <summary>A recipe unlocks the first time it is cooked.</summary>
        public bool IsUnlocked(Recipe recipe)
        {
            return GetTimesCooked(recipe) > 0;
        }

        public int GetTimesCooked(Recipe recipe)
        {
            CookedRecipe cooked = FindCooked(recipe);
            return cooked != null ? cooked.timesCooked : 0;
        }

        public void AddCooked(Recipe recipe)
        {
            CookedRecipe cooked = FindCooked(recipe);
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
            StartIfNeeded();
            return failedMixes.Exists(mix => Recipe.AreSameMaterials(mix.materials, materials));
        }

        public void ForgetEverything()
        {
            StartIfNeeded();
            cookedRecipes.Clear();
            failedMixes.Clear();
            Changed?.Invoke();
        }

        private CookedRecipe FindCooked(Recipe recipe)
        {
            StartIfNeeded();
            return cookedRecipes.Find(entry => entry.recipe == recipe);
        }

        private void StartIfNeeded()
        {
            if (hasStarted)
                return;

            hasStarted = true;

            // Copy each entry, so playing never changes the start lists.
            cookedRecipes.Clear();
            foreach (CookedRecipe entry in startCookedRecipes)
                cookedRecipes.Add(new CookedRecipe { recipe = entry.recipe, timesCooked = entry.timesCooked });

            failedMixes.Clear();
            foreach (FailedMix mix in startFailedMixes)
                failedMixes.Add(new FailedMix { materials = new List<Item>(mix.materials) });
        }

        // Runs when a value changes in the Inspector, so the book follows it while playing.
        private void OnValidate()
        {
            Changed?.Invoke();
        }

#if UNITY_EDITOR
        // Unity keeps an asset in memory between two tests, so start again each time Play is pressed.
        private void OnEnable()
        {
            UnityEditor.EditorApplication.playModeStateChanged -= OnPlayModeChanged;
            UnityEditor.EditorApplication.playModeStateChanged += OnPlayModeChanged;
        }

        private void OnPlayModeChanged(UnityEditor.PlayModeStateChange change)
        {
            if (change == UnityEditor.PlayModeStateChange.ExitingEditMode)
                hasStarted = false;
        }
#endif
    }
}
