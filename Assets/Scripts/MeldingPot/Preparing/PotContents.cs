using System;
using System.Collections.Generic;
using System.Linq;
using Items;
using Recipes;
using UnityEngine;

namespace MeldingPot
{
    /// <summary>
    /// The materials in the pot before melding. Putting one in takes it from the inventory,
    /// and taking it out gives it back. It has no UI.
    /// </summary>
    public class PotContents : MonoBehaviour
    {
        [SerializeField] private Inventory inventory;

        [Tooltip("Max Materials in this list is how many fit in the pot.")]
        [SerializeField] private RecipeList recipeList;

        private readonly List<Item> materials = new List<Item>();

        public IReadOnlyList<Item> Materials => materials;
        public int MaxMaterials => recipeList.MaxMaterials;
        public bool IsFull => materials.Count >= MaxMaterials;

        /// <summary>A material went in or out.</summary>
        public event Action Changed;

        /// <summary>Puts one in the pot. False if the pot is full or the player has none left.</summary>
        public bool TryAdd(Item item)
        {
            if (IsFull || !inventory.TryTake(item))
                return false;

            materials.Add(item);
            Changed?.Invoke();
            return true;
        }

        /// <summary>Gives one material back to the player. Slot 0 is the first one.</summary>
        public void TakeOut(int slot)
        {
            if (slot < 0 || slot >= materials.Count)
                return;

            Item item = materials[slot];
            materials.RemoveAt(slot);
            inventory.Add(item);
            Changed?.Invoke();
        }

        /// <summary>Gives everything back to the player.</summary>
        public void TakeOutAll()
        {
            while (materials.Count > 0)
                TakeOut(materials.Count - 1);
        }

        /// <summary>Empties the pot without giving anything back. Returns what was in it.</summary>
        public List<Item> UseUp()
        {
            var used = new List<Item>(materials);
            materials.Clear();
            Changed?.Invoke();
            return used;
        }

        /// <summary>Does the player have everything for this recipe? What is in the pot now counts too.</summary>
        public bool CanFill(Recipe recipe)
        {
            if (recipe.materials.Count > MaxMaterials)
                return false;

            foreach (Item item in recipe.materials)
            {
                int needed = recipe.materials.Count(material => material == item);
                int inPot = materials.Count(material => material == item);

                if (needed > inventory.GetAmount(item) + inPot)
                    return false;
            }

            return true;
        }

        /// <summary>Replaces what is in the pot with the materials of this recipe.</summary>
        public void Fill(Recipe recipe)
        {
            if (!CanFill(recipe))
                return;

            TakeOutAll();
            foreach (Item item in recipe.materials)
                TryAdd(item);
        }
    }
}
