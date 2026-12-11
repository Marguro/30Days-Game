using System.Collections.Generic;
using Items;
using Recipes;
using UnityEngine;

namespace MeldingPot
{
    /// <summary>
    /// The screen for choosing materials. It is only visible while the pot is in Preparing.
    /// Tap a material to put it in the pot, and tap a slot to take it out.
    /// "Use this" in the recipe book fills the slots.
    /// </summary>
    public class PreparingUI : MonoBehaviour
    {
        [Header("Parts of the prefab")]
        [SerializeField] private MeldingPotController controller;
        [SerializeField] private Inventory inventory;
        [SerializeField] private PotContents pot;
        [SerializeField] private RecipeBookUI book;

        [Header("UI")]
        [Tooltip("Hidden while melding.")]
        [SerializeField] private GameObject screen;
        [SerializeField] private List<IngredientBoxUI> boxes = new List<IngredientBoxUI>();
        [SerializeField] private Transform slotArea;
        [SerializeField] private PotSlotUI slotPrefab;

        private readonly List<PotSlotUI> slots = new List<PotSlotUI>();
        private bool needsRefresh = true;

        private void Awake()
        {
            inventory.Changed += RefreshSoon;
            pot.Changed += RefreshSoon;
            book.RecipeChosen += UseRecipe;
            book.CanUse = CanUse;

            foreach (IngredientBoxUI box in boxes)
                box.ItemClicked += AddToPot;
        }

        private void OnDestroy()
        {
            inventory.Changed -= RefreshSoon;
            pot.Changed -= RefreshSoon;
            book.RecipeChosen -= UseRecipe;
        }

        private void Update()
        {
            screen.SetActive(controller.State == MeldingPotState.Preparing);

            // The time limit would keep running behind an open book.
            book.CanOpen = controller.State != MeldingPotState.Melding;

            if (needsRefresh)
                Refresh();
        }

        private void AddToPot(Item item)
        {
            pot.TryAdd(item);
        }

        // The book asks this for every recipe, to know if "Use this" can be pressed.
        private bool CanUse(Recipe recipe)
        {
            return controller.State == MeldingPotState.Preparing && pot.CanFill(recipe);
        }

        private void UseRecipe(Recipe recipe)
        {
            if (CanUse(recipe))
                pot.Fill(recipe);
        }

        // Waits for the next Update, so many changes at once only refresh the screen one time.
        private void RefreshSoon()
        {
            needsRefresh = true;
        }

        private void Refresh()
        {
            needsRefresh = false;

            foreach (IngredientBoxUI box in boxes)
                box.Show(inventory);

            while (slots.Count < pot.MaxMaterials)
                slots.Add(CreateSlot(slots.Count));

            for (int i = 0; i < slots.Count; i++)
            {
                slots[i].gameObject.SetActive(i < pot.MaxMaterials);
                slots[i].Show(i < pot.Materials.Count ? pot.Materials[i] : null);
            }
        }

        private PotSlotUI CreateSlot(int index)
        {
            PotSlotUI slot = Instantiate(slotPrefab, slotArea);
            slot.Clicked += () => pot.TakeOut(index);
            return slot;
        }
    }
}
