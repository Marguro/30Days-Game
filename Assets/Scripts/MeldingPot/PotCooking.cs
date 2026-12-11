using System.Collections.Generic;
using Items;
using PlayerEnergy;
using Recipes;
using UnityEngine;

namespace MeldingPot
{
    /// <summary>
    /// Connects the pot, the recipes and the drawing.
    /// Start: uses up the materials and looks for a recipe with exactly those materials.
    /// End: a recipe gives food (the score decides how much), and a wrong mix goes to the failed page.
    /// </summary>
    public class PotCooking : MonoBehaviour
    {
        [Tooltip("How much energy one round costs. 0 makes it free.")]
        [SerializeField, Min(0)] private int energyCost = 1;

        [Header("Wrong mix")]
        [Tooltip("What a wrong mix makes. Only shown on the result panel for now.")]
        [SerializeField] private Item wasteFood;
        [SerializeField, Min(1)] private int wasteAmount = 1;

        [Header("Parts of the prefab")]
        [SerializeField] private MeldingPotController controller;
        [SerializeField] private Energy energy;
        [SerializeField] private PotContents pot;
        [SerializeField] private Inventory inventory;
        [SerializeField] private RecipeList recipeList;
        [SerializeField] private RecipeProgress progress;

        private bool isCooking;

        /// <summary>What was in the pot this round. Empty if the drawing started without materials.</summary>
        public IReadOnlyList<Item> Materials { get; private set; } = new List<Item>();

        /// <summary>The recipe of this round, or null for a wrong mix. Don't show it before the round ends!</summary>
        public Recipe Recipe { get; private set; }

        /// <summary>The last recipe that was cooked to the end, or null. A wrong mix doesn't change it.</summary>
        public Recipe LastRecipe { get; private set; }

        /// <summary>True when this round's materials don't match any recipe. Don't show it before the round ends!</summary>
        public bool IsWrongMix => Materials.Count > 0 && Recipe == null;
        public Item WasteFood => wasteFood;
        public int WasteAmount => wasteAmount;

        public int EnergyCost => energyCost;
        public bool HasEnergy => energy.Has(energyCost);

        public bool CanStart => controller.State == MeldingPotState.Preparing && pot.Materials.Count > 0 && HasEnergy;

        private void OnEnable()
        {
            controller.Finished += FinishCooking;
        }

        private void OnDisable()
        {
            controller.Finished -= FinishCooking;
        }

        /// <summary>Starts melding with what is in the pot. The materials and the energy are gone after this.</summary>
        public void StartCooking()
        {
            if (!CanStart)
                return;

            Recipe recipe = recipeList.FindRecipe(pot.Materials);

            // A wrong mix can still be cooked, but even a perfect drawing gives nothing.
            controller.PotYield = recipe != null ? recipe.maxAmount : 0;
            controller.StartMelding();

            // The drawing couldn't start, so the player keeps the materials and the energy.
            if (controller.State != MeldingPotState.Melding)
                return;

            Recipe = recipe;
            Materials = pot.UseUp();
            energy.TrySpend(energyCost);
            isCooking = true;
        }

        private void FinishCooking(MeldResult result)
        {
            // Finished can also come from Test Result, or from a round without materials.
            if (!isCooking)
                return;

            isCooking = false;

            if (Recipe != null)
                LastRecipe = Recipe;

            if (Recipe == null)
            {
                progress.AddFailed(Materials);

                // TODO: give the player the waste food with inventory.Add(wasteFood, wasteAmount).
                // For now the result panel only shows it.
            }
            else if (result.Amount > 0)
            {
                inventory.Add(Recipe.result, result.Amount);
                progress.AddCooked(Recipe);
            }

            // Right materials but no food: the drawing was too bad. It isn't a wrong mix,
            // so it doesn't go to the failed page, and the recipe stays locked.
        }
    }
}
