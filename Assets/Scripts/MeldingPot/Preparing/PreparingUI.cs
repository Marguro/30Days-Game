using System.Collections.Generic;
using Items;
using Recipes;
using UnityEngine;
using UnityEngine.UI;

namespace MeldingPot
{
    /// <summary>
    /// The screen for choosing materials. It is only visible while the pot is in Preparing.
    /// Tap a material to put it in the pot, and tap a slot to take it out.
    /// "Use this" in the recipe book fills the slots, and the repeat button fills them with the last recipe.
    /// </summary>
    public class PreparingUI : MonoBehaviour
    {
        [SerializeField] private Inventory inventory;

        [Header("The pot and the book (found by itself when empty)")]
        [SerializeField] private MeldingPotController controller;
        [SerializeField] private PotContents pot;
        [SerializeField] private PotCooking cooking;
        [SerializeField] private RecipeBookUI book;

        [Header("UI")]
        [Tooltip("Hidden while melding.")]
        [SerializeField] private GameObject screen;
        [SerializeField] private List<IngredientBoxUI> boxes = new List<IngredientBoxUI>();
        [SerializeField] private Transform slotArea;
        [SerializeField] private PotSlotUI slotPrefab;
        [Tooltip("Puts the materials of the last recipe in the pot. Grey if there is no last recipe or something is missing.")]
        [SerializeField] private Button repeatButton;

        [Header("Start button")]
        [SerializeField] private Button startButton;
        [SerializeField] private Text startButtonText;
        [Tooltip("The \"Uses (energy) 1\" part. Hidden when cooking costs no energy.")]
        [SerializeField] private GameObject energyCost;
        [SerializeField] private Text energyCostText;

        private readonly List<PotSlotUI> slots = new List<PotSlotUI>();
        private bool needsRefresh = true;

        private void Awake()
        {
            // The pot and the book are other prefabs, so empty fields are filled with the ones in the scene.
            if (controller == null)
                controller = FindAnyObjectByType<MeldingPotController>(FindObjectsInactive.Include);
            if (pot == null)
                pot = FindAnyObjectByType<PotContents>(FindObjectsInactive.Include);
            if (cooking == null)
                cooking = FindAnyObjectByType<PotCooking>(FindObjectsInactive.Include);
            if (book == null)
                book = FindAnyObjectByType<RecipeBookUI>(FindObjectsInactive.Include);

            inventory.Changed += RefreshSoon;
            pot.Changed += RefreshSoon;
            book.RecipeChosen += UseRecipe;
            book.CanUse = CanUse;
            repeatButton.onClick.AddListener(RepeatLastRecipe);
            startButton.onClick.AddListener(cooking.StartCooking);

            foreach (IngredientBoxUI box in boxes)
                box.ItemClicked += AddToPot;

            // Use the slots that are already in the prefab. Refresh only adds the missing ones.
            foreach (PotSlotUI slot in slotArea.GetComponentsInChildren<PotSlotUI>(true))
                AddSlot(slot);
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

            // The book and its button are closed from Start until the player leaves the result.
            book.CanOpen = controller.State == MeldingPotState.Preparing;

            repeatButton.interactable = cooking.LastRecipe != null && CanUse(cooking.LastRecipe);

            // The start button is inside the screen, so it hides with it.
            startButton.interactable = cooking.CanStart;
            startButtonText.text = cooking.HasEnergy ? "Start" : "No energy";
            energyCost.SetActive(cooking.EnergyCost > 0);
            energyCostText.text = cooking.EnergyCost.ToString();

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

        private void RepeatLastRecipe()
        {
            if (cooking.LastRecipe != null)
                UseRecipe(cooking.LastRecipe);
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
                AddSlot(Instantiate(slotPrefab, slotArea));

            for (int i = 0; i < slots.Count; i++)
            {
                slots[i].gameObject.SetActive(i < pot.MaxMaterials);
                slots[i].Show(i < pot.Materials.Count ? pot.Materials[i] : null);
            }
        }

        private void AddSlot(PotSlotUI slot)
        {
            int index = slots.Count;
            slot.Clicked += () => pot.TakeOut(index);
            slots.Add(slot);
        }
    }
}
