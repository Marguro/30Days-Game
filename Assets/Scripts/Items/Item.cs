using UnityEngine;

namespace Items
{
    /// <summary>
    /// What kind of item it is. Only used to group and sort items in the UI, in this order.
    /// Add new types at the end: items save the type as a number, so a new one in the middle changes the others.
    /// </summary>
    public enum ItemType
    {
        Meat,
        Vegetable,
        Grain,
        Fruit,
        Liquid,
        Herb,
        CookedFood,
        Other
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

        [Tooltip("Only used to sort items in the UI. Recipes always check for the exact item.")]
        public ItemType type = ItemType.Other;

        [Min(0)] public int sellPrice;
    }
}
