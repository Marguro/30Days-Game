using UnityEngine;

namespace ThirtyDays.Core
{
    public enum ProductCategory
    {
        Food,
        Potion
    }

    /// <summary>
    /// Something the shop can sell. A new product is a new asset (Create > Thirty Days > Product) added to
    /// GameConfig.products: nothing else in the code needs to change.
    /// </summary>
    [CreateAssetMenu(fileName = "PRD_new", menuName = "Thirty Days/Product")]
    public class ProductDefinition : ScriptableObject
    {
        [Tooltip("Stable ID that code and saves use. Never change it after release.")]
        public string id;
        public string displayName;
        [Tooltip("An emoji, used when there is no sprite.")]
        public string icon = "📦";
        [Tooltip("Optional picture. When set, it is shown instead of the emoji on the shelf and in the shelf window.")]
        public Sprite iconSprite;
        public ProductCategory category;
        [Min(0)] public int sellPrice;

        public bool HasSprite => iconSprite != null;
    }
}
