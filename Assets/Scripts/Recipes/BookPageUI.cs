using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace Recipes
{
    /// <summary>
    /// One page of the book: a title and a few rows, all the same height.
    /// A page shows either recipes or failed experiments.
    /// </summary>
    public class BookPageUI : MonoBehaviour
    {
        [Tooltip("Everything on the page. Hidden when the page is blank.")]
        [SerializeField] private GameObject content;
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text countText;
        [SerializeField] private TMP_Text pageNumberText;
        [Tooltip("Shown when there are no failed experiments yet.")]
        [SerializeField] private GameObject emptyText;

        [Tooltip("The rows share this space, so more rows per page means smaller rows.")]
        [SerializeField] private RectTransform rowArea;
        [SerializeField] private RecipeEntryUI recipePrefab;
        [SerializeField] private FailedMixUI failedMixPrefab;

        private readonly List<RecipeEntryUI> recipeRows = new List<RecipeEntryUI>();
        private readonly List<FailedMixUI> failedRows = new List<FailedMixUI>();

        /// <summary>The player pressed "Use this" on a recipe on this page.</summary>
        public event Action<Recipe> UseClicked;

        /// <summary>Starts a page: shows the title and hides all the old rows.</summary>
        public void ShowTitle(string title, string count, int pageNumber)
        {
            content.SetActive(true);
            titleText.text = title;
            countText.text = count;
            pageNumberText.text = pageNumber.ToString();

            emptyText.SetActive(false);
            foreach (RecipeEntryUI row in recipeRows)
                row.gameObject.SetActive(false);
            foreach (FailedMixUI row in failedRows)
                row.gameObject.SetActive(false);
        }

        /// <summary>A page with nothing on it, like the last page of a book with an odd number of pages.</summary>
        public void ShowBlank()
        {
            content.SetActive(false);
        }

        public void ShowEmptyText()
        {
            emptyText.SetActive(true);
        }

        /// <summary>Row 0 is at the top. rowCount is how many rows fit on the page.</summary>
        public void ShowRecipe(int row, int rowCount, Recipe recipe, bool isUnlocked, int timesCooked, bool canUse)
        {
            while (recipeRows.Count <= row)
                recipeRows.Add(CreateRecipeRow());

            PlaceRow(recipeRows[row], row, rowCount);
            recipeRows[row].Show(recipe, isUnlocked, timesCooked, canUse);
        }

        public void ShowFailedMix(int row, int rowCount, FailedMix mix)
        {
            while (failedRows.Count <= row)
                failedRows.Add(Instantiate(failedMixPrefab, rowArea));

            PlaceRow(failedRows[row], row, rowCount);
            failedRows[row].Show(mix);
        }

        // Anchors are a part of the area from 0 (bottom) to 1 (top), so the row fits any page size.
        private static void PlaceRow(Component rowObject, int row, int rowCount)
        {
            var rect = (RectTransform)rowObject.transform;
            rect.anchorMin = new Vector2(0f, 1f - (row + 1f) / rowCount);
            rect.anchorMax = new Vector2(1f, 1f - (float)row / rowCount);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            rowObject.gameObject.SetActive(true);
        }

        private RecipeEntryUI CreateRecipeRow()
        {
            RecipeEntryUI row = Instantiate(recipePrefab, rowArea);
            row.UseClicked += recipe => UseClicked?.Invoke(recipe);
            return row;
        }
    }
}
