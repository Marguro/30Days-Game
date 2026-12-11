using System;
using Items;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MeldingPot
{
    /// <summary>One material the player can put in the pot, with how many are left.</summary>
    public class IngredientButtonUI : MonoBehaviour
    {
        [SerializeField] private Button button;
        [SerializeField] private Image icon;
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private TMP_Text amountText;

        [Tooltip("The icon color when there are none left.")]
        [SerializeField] private Color emptyColor = new Color(1f, 1f, 1f, 0.35f);

        private Item item;

        public event Action<Item> Clicked;

        private void Awake()
        {
            button.onClick.AddListener(() => Clicked?.Invoke(item));
        }

        /// <summary>The color of the card, so every box can have its own.</summary>
        public void SetCardColor(Color color)
        {
            button.image.color = color;
        }

        public void Show(Item newItem, int amount)
        {
            item = newItem;
            icon.sprite = item.icon;
            icon.color = amount > 0 ? Color.white : emptyColor;
            nameText.text = item.displayName;
            amountText.text = amount.ToString();
            button.interactable = amount > 0;
        }
    }
}
