using System;
using System.Collections.Generic;
using System.Linq;
using Items;
using UnityEngine;

namespace MeldingPot
{
    /// <summary>
    /// One box of materials, like Food or Herbs. It fills itself with every item in the inventory
    /// that has its type. For another box, copy this one and choose another type.
    /// </summary>
    public class IngredientBoxUI : MonoBehaviour
    {
        [Tooltip("The type of the items in this box.")]
        [SerializeField] private ItemType type;
        [SerializeField] private Color cardColor = Color.white;
        [SerializeField] private Transform grid;
        [SerializeField] private IngredientButtonUI buttonPrefab;

        private readonly List<IngredientButtonUI> buttons = new List<IngredientButtonUI>();

        public event Action<Item> ItemClicked;

        private void Awake()
        {
            // Use the buttons that are already in the prefab. Show only adds the missing ones.
            foreach (IngredientButtonUI button in grid.GetComponentsInChildren<IngredientButtonUI>(true))
                AddButton(button);
        }

        public void Show(Inventory inventory)
        {
            // The items are shown in the order of the inventory.
            List<ItemAmount> shown = inventory.Items
                .Where(entry => entry.item != null && entry.item.type == type)
                .ToList();

            while (buttons.Count < shown.Count)
                AddButton(Instantiate(buttonPrefab, grid));

            for (int i = 0; i < buttons.Count; i++)
            {
                bool isUsed = i < shown.Count;
                buttons[i].gameObject.SetActive(isUsed);

                if (isUsed)
                    buttons[i].Show(shown[i].item, shown[i].amount);
            }
        }

        private void AddButton(IngredientButtonUI button)
        {
            button.SetCardColor(cardColor);
            button.Clicked += item => ItemClicked?.Invoke(item);
            buttons.Add(button);
        }
    }
}
