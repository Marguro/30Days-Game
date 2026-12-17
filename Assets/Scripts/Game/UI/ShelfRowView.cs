using System;
using ThirtyDays.Core;
using ThirtyDays.Presentation;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ThirtyDays.UI
{
    /// <summary>One product in the shelf window: its picture and name, how many are in the warehouse and on the shelf, and its buttons.</summary>
    public class ShelfRowView : MonoBehaviour
    {
        [Tooltip("Shown when the product has a sprite.")]
        [SerializeField] private Image iconImage;
        [Tooltip("Shown when the product has no sprite: its emoji.")]
        [SerializeField] private TMP_Text iconText;
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private TMP_Text amountText;
        [SerializeField] private Button removeButton;
        [SerializeField] private Button addOneButton;
        [SerializeField] private Button addFiveButton;
        [SerializeField] private AnimationConfig animationConfig;

        /// <summary>The picture shown for this product, for effects that copy it.</summary>
        public Graphic Icon => iconImage.gameObject.activeSelf ? (Graphic)iconImage : iconText;

        /// <summary>Asked to move this many to the shelf (positive) or back to the warehouse (negative).</summary>
        public event Action<int> MoveRequested;

        private void Awake()
        {
            removeButton.onClick.AddListener(() => MoveRequested?.Invoke(-1));
            addOneButton.onClick.AddListener(() => MoveRequested?.Invoke(1));
            addFiveButton.onClick.AddListener(() => MoveRequested?.Invoke(5));
        }

        public void Show(ProductDefinition product, int inStorage, int onShelf, bool quiet)
        {
            iconImage.gameObject.SetActive(product.HasSprite);
            iconText.gameObject.SetActive(!product.HasSprite);
            if (product.HasSprite)
                iconImage.sprite = product.iconSprite;
            else
                iconText.text = product.icon;

            nameText.text = product.displayName;
            string amounts = $"คลัง {inStorage}  ชั้น {onShelf}";
            if (!quiet && amounts != amountText.text)
                Pop.On(amountText, animationConfig);
            amountText.text = amounts;
            removeButton.interactable = onShelf > 0;
            addOneButton.interactable = addFiveButton.interactable = inStorage > 0;
        }
    }
}
