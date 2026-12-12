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
    /// What the player has, and how many of each. It is an asset, like the Wallet, so anything can use it
    /// without a link in the scene: the pot takes from it, and a shop can add to it.
    /// It starts again with Start Items every time the game starts.
    /// An item that runs out stays in the list with 0, so it doesn't jump around in the UI.
    /// </summary>
    [CreateAssetMenu(fileName = "Inventory", menuName = "Scriptable Objects/Inventory")]
    public class Inventory : ScriptableObject
    {
        [Tooltip("What the player has when the game starts.")]
        [SerializeField] private List<ItemAmount> startItems = new List<ItemAmount>();

        [Header("While playing (starts again when Play starts)")]
        [SerializeField] private List<ItemAmount> items = new List<ItemAmount>();

        [NonSerialized] private bool hasStarted;

        public IReadOnlyList<ItemAmount> Items
        {
            get
            {
                StartIfNeeded();
                return items;
            }
        }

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
            StartIfNeeded();
            return items.Find(entry => entry.item == item);
        }

        private void StartIfNeeded()
        {
            if (hasStarted)
                return;

            hasStarted = true;

            // Copy each entry, so playing never changes Start Items.
            items.Clear();
            foreach (ItemAmount entry in startItems)
                items.Add(new ItemAmount { item = entry.item, amount = entry.amount });
        }

        // Runs when a value changes in the Inspector, so the UI follows it while playing.
        private void OnValidate()
        {
            Changed?.Invoke();
        }

#if UNITY_EDITOR
        // Unity keeps an asset in memory between two tests, so start again each time Play is pressed.
        private void OnEnable()
        {
            UnityEditor.EditorApplication.playModeStateChanged -= OnPlayModeChanged;
            UnityEditor.EditorApplication.playModeStateChanged += OnPlayModeChanged;
        }

        private void OnPlayModeChanged(UnityEditor.PlayModeStateChange change)
        {
            if (change == UnityEditor.PlayModeStateChange.ExitingEditMode)
                hasStarted = false;
        }
#endif
    }
}
