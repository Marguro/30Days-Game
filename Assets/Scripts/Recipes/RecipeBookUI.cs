using System;
using System.Collections.Generic;
using System.Linq;
using Items;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Recipes
{
    /// <summary>
    /// The recipe book: a small button opens it, and it shows every recipe in the RecipeList, two pages at a time.
    /// The failed experiments come after the recipes, on the last page.
    /// It only shows recipes and reports which one the player chose. It doesn't cook anything.
    /// </summary>
    public class RecipeBookUI : MonoBehaviour
    {
        [Header("Recipes")]
        [SerializeField] private RecipeList recipeList;
        [SerializeField] private RecipeProgress progress;
        [SerializeField, Range(1, 5)] private int recipesPerPage = 3;
        [SerializeField, Range(1, 8)] private int failedPerPage = 6;

        [Header("Keys")]
        [SerializeField] private Key openKey = Key.B;
        [SerializeField] private Key closeKey = Key.Escape;

        [Header("Book button")]
        [SerializeField] private Button openButton;
        [SerializeField] private TMP_Text openButtonCount;
        [Tooltip("Shows which key opens the book. Hidden on a phone, because it has no keyboard.")]
        [SerializeField] private TMP_Text openKeyText;

        [Header("Book")]
        [SerializeField] private GameObject book;
        [SerializeField] private BookPageUI leftPage;
        [SerializeField] private BookPageUI rightPage;
        [SerializeField] private Button previousButton;
        [SerializeField] private Button nextButton;
        [SerializeField] private Button closeButton;

        [Header("Testing")]
        [Tooltip("Shows every recipe, even the ones that are not cooked yet.")]
        [SerializeField] private bool unlockAll;
        [Tooltip("Press Play, then use the button below to cook these.")]
        [SerializeField] private List<Item> testMaterials = new List<Item>();

        private List<Recipe> recipes = new List<Recipe>();

        // The page on the left, counting from 0. The book turns two pages at a time, so this is always even.
        private int leftPageIndex;
        private bool needsRefresh = true;
        private bool canOpen = true;

        public bool IsOpen => book.activeSelf;
        public RecipeProgress Progress => progress;

        /// <summary>Set it to false to close the book and hide its button.</summary>
        public bool CanOpen
        {
            get => canOpen;
            set
            {
                if (canOpen == value)
                    return;

                canOpen = value;
                Close();
            }
        }

        /// <summary>The player pressed "Use this" on a recipe.</summary>
        public event Action<Recipe> RecipeChosen;

        /// <summary>
        /// Decides if "Use this" can be pressed for a recipe. The book doesn't know what the player has,
        /// so someone else can set this. Without it, every unlocked recipe can be used.
        /// </summary>
        public Func<Recipe, bool> CanUse { get; set; } = recipe => true;

        private void Awake()
        {
            openButton.onClick.AddListener(Open);
            closeButton.onClick.AddListener(Close);
            previousButton.onClick.AddListener(() => TurnPage(-2));
            nextButton.onClick.AddListener(() => TurnPage(2));
            leftPage.UseClicked += ChooseRecipe;
            rightPage.UseClicked += ChooseRecipe;
            progress.Changed += RefreshSoon;

            Close();
        }

        private void OnDestroy()
        {
            progress.Changed -= RefreshSoon;
        }

        // Runs when a value changes in the Inspector, so you can test while playing.
        private void OnValidate()
        {
            RefreshSoon();
        }

        // Waits for the next Update, so many changes at once only refresh the book one time.
        private void RefreshSoon()
        {
            needsRefresh = true;
        }

        private void Update()
        {
            CheckKeys();

            if (needsRefresh)
                Refresh();
        }

        public void Open()
        {
            if (!canOpen)
                return;

            book.SetActive(true);
            openButton.gameObject.SetActive(false);

            // Recipes may have been added or unlocked since last time.
            Refresh();
        }

        public void Close()
        {
            book.SetActive(false);
            openButton.gameObject.SetActive(canOpen);
        }

        /// <summary>For testing: does what the pot will do, without drawing.</summary>
        public void CookTestMaterials()
        {
            Recipe recipe = recipeList.FindRecipe(testMaterials);
            if (recipe != null)
                progress.AddCooked(recipe);
            else
                progress.AddFailed(testMaterials);
        }

        private void CheckKeys()
        {
            // A phone has no keyboard.
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null)
                return;

            if (IsOpen && (keyboard[openKey].wasPressedThisFrame || keyboard[closeKey].wasPressedThisFrame))
                Close();
            else if (!IsOpen && keyboard[openKey].wasPressedThisFrame)
                Open();
        }

        private void TurnPage(int pages)
        {
            leftPageIndex += pages;
            Refresh();
        }

        private void ChooseRecipe(Recipe recipe)
        {
            Close();
            RecipeChosen?.Invoke(recipe);
        }

        private void Refresh()
        {
            needsRefresh = false;

            // Skip recipes that are not filled in yet.
            recipes = recipeList.Recipes.Where(recipe => recipe != null && recipe.IsComplete).ToList();

            int recipePages = GetPageCount(recipes.Count, recipesPerPage);
            int pageCount = recipePages + GetPageCount(progress.FailedMixes.Count, failedPerPage);

            // The last page can move when the number of recipes changes.
            int lastLeftPage = (pageCount - 1) / 2 * 2;
            leftPageIndex = Mathf.Clamp(leftPageIndex, 0, lastLeftPage);

            openButtonCount.text = GetUnlockedCount();
            openKeyText.text = $"Press {openKey}";
            openKeyText.gameObject.SetActive(Keyboard.current != null);

            ShowPage(leftPage, leftPageIndex, recipePages, pageCount);
            ShowPage(rightPage, leftPageIndex + 1, recipePages, pageCount);

            previousButton.interactable = leftPageIndex > 0;
            nextButton.interactable = leftPageIndex < lastLeftPage;
        }

        // Rounded up: 4 recipes with 3 on a page need 2 pages. There is always at least one page.
        private static int GetPageCount(int rows, int rowsPerPage)
        {
            return Mathf.Max(1, Mathf.CeilToInt((float)rows / rowsPerPage));
        }

        private void ShowPage(BookPageUI page, int pageIndex, int recipePages, int pageCount)
        {
            if (pageIndex < recipePages)
                ShowRecipePage(page, pageIndex);
            else if (pageIndex < pageCount)
                ShowFailedPage(page, pageIndex, pageIndex - recipePages);
            else
                page.ShowBlank();
        }

        private void ShowRecipePage(BookPageUI page, int pageIndex)
        {
            page.ShowTitle($"Page {pageIndex + 1}", $"{GetUnlockedCount()} recipes", pageIndex + 1);

            int first = pageIndex * recipesPerPage;
            for (int row = 0; row < recipesPerPage && first + row < recipes.Count; row++)
            {
                Recipe recipe = recipes[first + row];
                page.ShowRecipe(row, recipesPerPage, recipe, IsUnlocked(recipe), progress.GetTimesCooked(recipe), CanUse(recipe));
            }
        }

        private void ShowFailedPage(BookPageUI page, int pageIndex, int failedPageIndex)
        {
            IReadOnlyList<FailedMix> mixes = progress.FailedMixes;
            page.ShowTitle("Failed", $"{mixes.Count} tried", pageIndex + 1);

            if (mixes.Count == 0)
                page.ShowEmptyText();

            // The newest one is at the end of the list, and it comes first in the book.
            int first = failedPageIndex * failedPerPage;
            for (int row = 0; row < failedPerPage && first + row < mixes.Count; row++)
                page.ShowFailedMix(row, failedPerPage, mixes[mixes.Count - 1 - first - row]);
        }

        private string GetUnlockedCount()
        {
            return $"{recipes.Count(IsUnlocked)}/{recipes.Count}";
        }

        private bool IsUnlocked(Recipe recipe)
        {
            return unlockAll || progress.IsUnlocked(recipe);
        }
    }
}
