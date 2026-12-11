using System;
using System.Collections.Generic;
using System.Linq;
using Items;
using UnityEngine;

namespace MeldingPot
{
    /// <summary>
    /// One box of materials, like Food or Herbs. It fills itself with every item in the inventory
    /// that has one of its types. For another box, copy this one and choose other types.
    /// </summary>
    public class IngredientBoxUI : MonoBehaviour
    {
        [Tooltip("The item types in this box, in the order they are shown.")]
        [SerializeField] private List<ItemType> types = new List<ItemType>();
        [SerializeField] private Transform grid;
        [SerializeField] private IngredientButtonUI buttonPrefab;

        private readonly List<IngredientButtonUI> buttons = new List<IngredientButtonUI>();

        public event Action<Item> ItemClicked;

        public void Show(Inventory inventory)
        {
            // Sorted by type. Items of the same type stay in the order of the inventory.
            List<ItemAmount> shown = inventory.Items
                .Where(entry => entry.item != null && types.Contains(entry.item.type))
                .OrderBy(entry => types.IndexOf(entry.item.type))
                .ToList();

            while (buttons.Count < shown.Count)
                buttons.Add(CreateButton());

            for (int i = 0; i < buttons.Count; i++)
            {
                bool isUsed = i < shown.Count;
                buttons[i].gameObject.SetActive(isUsed);

                if (isUsed)
                    buttons[i].Show(shown[i].item, shown[i].amount);
            }
        }

        private IngredientButtonUI CreateButton()
        {
            IngredientButtonUI button = Instantiate(buttonPrefab, grid);
            button.Clicked += item => ItemClicked?.Invoke(item);
            return button;
        }
    }
}
