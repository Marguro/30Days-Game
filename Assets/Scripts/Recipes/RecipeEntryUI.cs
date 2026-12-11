using System;
using Items;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Recipes
{
    /// <summary>
    /// One recipe row in the book. An unlocked recipe shows how to make it,
    /// and a locked one only shows the shape of the food.
    /// It only shows things: it doesn't decide which recipes are unlocked.
    /// </summary>
    public class RecipeEntryUI : MonoBehaviour
    {
        [Header("Food picture")]
        [SerializeField] private Image foodIcon;
        [Tooltip("Black with some transparency turns any icon into a grey shape.")]
        [SerializeField] private Color lockedColor = new Color(0f, 0f, 0f, 0.4f);

        [Header("Unlocked")]
        [SerializeField] private GameObject unlockedPart;
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private TMP_Text priceText;
        [SerializeField] private TMP_Text hintText;
        [SerializeField] private MaterialRowUI materialRow;
        [SerializeField] private Image resultIcon;
        [SerializeField] private Button useButton;

        [Header("Locked")]
        [SerializeField] private GameObject lockedPart;

        [Header("Testing")]
        [Tooltip("Press Play to see this recipe in the row. Leave it empty in the real book.")]
        [SerializeField] private Recipe testRecipe;
        [SerializeField] private bool testUnlocked = true;

        private Recipe recipe;
        private bool isUnlocked;

        /// <summary>The player pressed "Use this" on this recipe.</summary>
        public event Action<Recipe> UseClicked;

        private void Awake()
        {
            useButton.onClick.AddListener(() => UseClicked?.Invoke(recipe));
        }

        private void Update()
        {
            // Only for testing: follow the Inspector while playing.
            if (testRecipe != null && (recipe != testRecipe || isUnlocked != testUnlocked))
                Show(testRecipe, testUnlocked, 1, true);
        }

        /// <summary>canUse is false when the player doesn't have the materials. "Use this" is then grey.</summary>
        public void Show(Recipe newRecipe, bool unlocked, int timesCooked, bool canUse)
        {
            recipe = newRecipe;
            isUnlocked = unlocked;

            Item food = recipe.result;
            foodIcon.sprite = food.icon;
            foodIcon.color = unlocked ? Color.white : lockedColor;

            unlockedPart.SetActive(unlocked);
            lockedPart.SetActive(!unlocked);

            if (!unlocked)
                return;

            nameText.text = food.displayName;
            priceText.text = food.sellPrice.ToString();
            if (timesCooked > 0)
                priceText.text += $" · cooked {timesCooked}";

            hintText.text = recipe.Hint;
            resultIcon.sprite = food.icon;
            materialRow.Show(recipe.materials);
            useButton.interactable = canUse;
        }
    }
}
