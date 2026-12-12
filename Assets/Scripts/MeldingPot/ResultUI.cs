using Items;
using PlayerEnergy;
using Recipes;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MeldingPot
{
    /// <summary>
    /// The card after a round. It shows the food and the score, and the player chooses what to do next:
    /// Next menu goes back to choosing materials, and Repeat also puts the same materials in the pot.
    /// </summary>
    public class ResultUI : MonoBehaviour
    {
        [Header("The pot (found by itself when empty)")]
        [SerializeField] private MeldingPotController controller;
        [SerializeField] private PotCooking cooking;
        [SerializeField] private PotContents pot;
        [SerializeField] private Energy energy;

        [Header("Card")]
        [Tooltip("Hidden until a round has finished.")]
        [SerializeField] private GameObject panel;
        [SerializeField] private Image foodIcon;
        [SerializeField] private TMP_Text foodName;
        [SerializeField] private TMP_Text amountText;
        [Tooltip("Hidden when the food can't be sold.")]
        [SerializeField] private GameObject price;
        [SerializeField] private TMP_Text priceText;
        [Tooltip("Hidden when nothing new was written in the recipe book.")]
        [SerializeField] private GameObject writtenInBook;
        [SerializeField] private TMP_Text energyText;
        [SerializeField] private TMP_Text scoreText;

        [Header("Buttons")]
        [SerializeField] private Button nextButton;
        [Tooltip("Grey after a wrong mix, or when there are not enough materials.")]
        [SerializeField] private Button repeatButton;
        [SerializeField] private Button leaveButton;

        private void Awake()
        {
            // The pot is in another prefab, so empty fields are filled with the one in the scene.
            if (controller == null)
                controller = FindAnyObjectByType<MeldingPotController>(FindObjectsInactive.Include);
            if (cooking == null)
                cooking = FindAnyObjectByType<PotCooking>(FindObjectsInactive.Include);
            if (pot == null)
                pot = FindAnyObjectByType<PotContents>(FindObjectsInactive.Include);

            nextButton.onClick.AddListener(GoToNextMenu);
            repeatButton.onClick.AddListener(Repeat);
            leaveButton.onClick.AddListener(Leave);
        }

        private void Update()
        {
            // Result is null until a round has finished.
            MeldResult result = controller.Result;
            panel.SetActive(result != null);

            if (result != null)
                Show(result);
        }

        private void Show(MeldResult result)
        {
            if (cooking.IsWrongMix)
            {
                ShowFood(cooking.WasteFood, $"x {cooking.WasteAmount}");
                scoreText.text = $"Wrong mix  ·  Score {result.Score}";
            }
            else
            {
                ShowFood(cooking.Recipe != null ? cooking.Recipe.result : null, $"x {result.Amount} / {result.PotYield}");
                scoreText.text = $"{result.TierName}  ·  Score {result.Score}";
            }

            // A wrong mix goes to the failed page. Without any food, nothing is written.
            writtenInBook.SetActive(cooking.IsWrongMix || result.Amount > 0);
            energyText.text = $"{energy.Current}/{energy.Max} left";
            repeatButton.interactable = CanRepeat();
        }

        // The food is null when the round was played without materials, which only happens in tests.
        private void ShowFood(Item food, string amount)
        {
            foodIcon.enabled = food != null;
            foodName.text = food != null ? food.displayName : "Food";
            amountText.text = amount;
            price.SetActive(food != null && food.sellPrice > 0);

            if (food == null)
                return;

            foodIcon.sprite = food.icon;
            priceText.text = $"{food.sellPrice} each";
        }

        private bool CanRepeat()
        {
            return cooking.Recipe != null && pot.CanFill(cooking.Recipe);
        }

        private void GoToNextMenu()
        {
            controller.Prepare();
        }

        private void Repeat()
        {
            if (!CanRepeat())
                return;

            controller.Prepare();
            pot.Fill(cooking.Recipe);
        }

        private void Leave()
        {
            // TODO: close the minigame here when there is a main game to go back to.
        }
    }
}
