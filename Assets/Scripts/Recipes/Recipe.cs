using System.Collections.Generic;
using System.Linq;
using Items;
using UnityEngine;

namespace Recipes
{
    /// <summary>
    /// How to make one item: these materials give this result.
    /// The book shows the icon, name and price of the result, so they are not stored here.
    /// New recipes are added to the RecipeList by themselves.
    /// </summary>
    [CreateAssetMenu(fileName = "Recipe", menuName = "Scriptable Objects/Recipe")]
    public class Recipe : ScriptableObject
    {
        [Tooltip("What goes in the pot. The order doesn't matter. Add an item twice if the recipe needs two of it.")]
        public List<Item> materials = new List<Item>();

        [Tooltip("The item the player gets.")]
        public Item result;

        [Tooltip("The most the player can get from one pot. The drawing score decides how much of it they really get.")]
        [Min(1)] public int maxAmount = 4;

        /// <summary>The material names, like "Meat + Grain". Made from the list, so it is never out of date.</summary>
        public string Hint => GetNames(materials);

        public static string GetNames(IEnumerable<Item> items)
        {
            return string.Join(" + ", items.Where(item => item != null).Select(item => item.displayName));
        }

        /// <summary>False while the recipe is still being filled in. The book skips those.</summary>
        public bool IsComplete => result != null && materials.Count > 0 && !materials.Contains(null);

        /// <summary>
        /// True when both lists have the same items, the same number of times, in any order.
        /// </summary>
        public static bool AreSameMaterials(IReadOnlyList<Item> first, IReadOnlyList<Item> second)
        {
            if (first.Count != second.Count)
                return false;

            // Cross off one matching item at a time, so "meat, meat" is not the same as "meat, grain".
            var left = new List<Item>(second);
            foreach (Item item in first)
            {
                if (!left.Remove(item))
                    return false;
            }

            return true;
        }
    }
}
