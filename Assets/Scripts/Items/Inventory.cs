using System;
using System.Collections.Generic;
using UnityEngine;

namespace Items
{
    /// <summary>An item and how many of it the player has.</summary>
    [Serializable]
    public class ItemAmount
    {
        public Item item;
        [Min(0)] public int amount = 1;
    }

    /// <summary>
    /// What the player has, and how many of each. The amounts in the Inspector are the starting amounts.
    /// An item that runs out stays in the list with 0, so it doesn't jump around in the UI.
    /// </summary>
    public class Inventory : MonoBehaviour
    {
        [SerializeField] private List<ItemAmount> items = new List<ItemAmount>();

        public IReadOnlyList<ItemAmount> Items => items;

        /// <summary>An amount changed.</summary>
        public event Action Changed;

        public int GetAmount(Item item)
        {
            ItemAmount entry = Find(item);
            return entry != null ? entry.amount : 0;
        }

        public void Add(Item item, int amount = 1)
        {
            ItemAmount entry = Find(item);
            if (entry != null)
                entry.amount += amount;
            else
                items.Add(new ItemAmount { item = item, amount = amount });

            Changed?.Invoke();
        }

        /// <summary>Takes one of this item. False if there is none left.</summary>
        public bool TryTake(Item item)
        {
            if (GetAmount(item) <= 0)
                return false;

            Find(item).amount--;
            Changed?.Invoke();
            return true;
        }

        private ItemAmount Find(Item item)
        {
            return items.Find(entry => entry.item == item);
        }

        // Runs when a value changes in the Inspector, so the UI follows it while playing.
        private void OnValidate()
        {
            Changed?.Invoke();
        }
    }
}
