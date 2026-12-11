using UnityEngine;

namespace Items
{
    /// <summary>
    /// What kind of item it is. Only used to group items in the UI.
    /// Add new types at the end: items save the type as a number, so a new one in the middle changes the others.
    /// </summary>
    public enum ItemType
    {
        Food,
        Herb,
        /// <summary>What the pot makes, like Porridge. It is not shown in the ingredient boxes.</summary>
        Product
    }

    /// <summary>
    /// One thing the player can own, cook with or sell. A material and a cooked food are both items,
    /// so a food can also be a material in another recipe.
    /// </summary>
    [CreateAssetMenu(fileName = "Item", menuName = "Scriptable Objects/Item")]
    public class Item : ScriptableObject
    {
        [Tooltip("The name the player sees.")]
        public string displayName;

        public Sprite icon;

        [Tooltip("Only used to group items in the UI. Recipes always check for the exact item.")]
        public ItemType type = ItemType.Food;

        [Min(0)] public int sellPrice;
    }
}
