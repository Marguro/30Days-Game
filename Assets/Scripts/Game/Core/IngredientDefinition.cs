using UnityEngine;

namespace ThirtyDays.Core
{
    /// <summary>
    /// Something a stall sells and the cooking pot uses. A new ingredient is a new asset
    /// (Create > Thirty Days > Ingredient) added to GameConfig.ingredients and to a vendor's list.
    /// </summary>
    [CreateAssetMenu(fileName = "ING_new", menuName = "Thirty Days/Ingredient")]
    public class IngredientDefinition : ScriptableObject
    {
        [Tooltip("Stable ID that code and saves use. Never change it after release.")]
        public string id;
        public string displayName;
        [Tooltip("An emoji, used when there is no sprite.")]
        public string icon = "📦";
        [Tooltip("Optional picture. When set, it is shown instead of the emoji.")]
        public Sprite iconSprite;
        [Tooltip("The price before any discount from closeness.")]
        [Min(1)] public int basePrice = 1;

        public bool HasSprite => iconSprite != null;
    }
}
