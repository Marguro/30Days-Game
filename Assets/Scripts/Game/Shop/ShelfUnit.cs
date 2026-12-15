using System.Collections.Generic;
using ThirtyDays.Core;
using TMPro;
using UnityEngine;

namespace ThirtyDays.Shop
{
    /// <summary>
    /// One shelf in the shop. Shows one picture per item in a grid on its shelf boards: the product's sprite if it
    /// has one, otherwise its emoji.
    /// </summary>
    public class ShelfUnit : MonoBehaviour
    {
        /// <summary>The emoji for an item whose product is unknown, for example one removed since the save was made.</summary>
        public const string UnknownIcon = "📦";

        [Tooltip("The shelf picture. Item icons are drawn just above it.")]
        [SerializeField] private SpriteRenderer body;
        [Tooltip("The font of the emoji. It needs an emoji font as a fallback (the project's Thai font has one).")]
        [SerializeField] private TMP_FontAsset font;
        [Tooltip("The first shop level that shows this shelf.")]
        [SerializeField, Min(1)] private int visibleFromLevel = 1;

        [Header("Item grid (local units, from the top-left slot)")]
        [SerializeField, Min(1)] private int columns = 3;
        [SerializeField, Min(1)] private int rows = 4;
        [SerializeField] private Vector2 firstSlot = new Vector2(-0.445f, 0.74f);
        [SerializeField] private Vector2 slotSpacing = new Vector2(0.44f, -0.5f);
        [SerializeField, Min(0.1f)] private float emojiSize = 3.5f;
        [Tooltip("Largest width and height of a sprite icon, in local units. Sprites are scaled down to fit.")]
        [SerializeField] private Vector2 spriteBox = new Vector2(0.4f, 0.4f);

        private sealed class Slot
        {
            public GameObject root;
            public TextMeshPro emoji;
            public SpriteRenderer picture;
        }

        private readonly List<Slot> slots = new List<Slot>();

        public int VisibleFromLevel => visibleFromLevel;
        public int Slots => columns * rows;

        /// <summary>Shows one icon per product, in grid order. A null product shows the unknown icon. Extra entries are ignored.</summary>
        public void Show(IReadOnlyList<ProductDefinition> products)
        {
            int count = Mathf.Min(products.Count, Slots);
            while (slots.Count < count)
                slots.Add(CreateSlot());

            for (int i = 0; i < slots.Count; i++)
            {
                bool used = i < count;
                slots[i].root.SetActive(used);
                if (used)
                    Fill(slots[i], products[i]);
            }
        }

        private void Fill(Slot slot, ProductDefinition product)
        {
            bool sprite = product != null && product.HasSprite;
            slot.emoji.gameObject.SetActive(!sprite);
            slot.picture.gameObject.SetActive(sprite);

            if (!sprite)
            {
                slot.emoji.text = product != null && !string.IsNullOrEmpty(product.icon) ? product.icon : UnknownIcon;
                return;
            }

            slot.picture.sprite = product.iconSprite;
            Vector2 size = product.iconSprite.bounds.size;
            float scale = Mathf.Min(spriteBox.x / size.x, spriteBox.y / size.y);
            slot.picture.transform.localScale = new Vector3(scale, scale, 1f);
        }

        private Slot CreateSlot()
        {
            int index = slots.Count;
            var root = new GameObject("Item " + index);
            root.transform.SetParent(transform, false);
            root.transform.localPosition = new Vector3(
                firstSlot.x + slotSpacing.x * (index % columns),
                firstSlot.y + slotSpacing.y * (index / columns), 0f);

            var emojiObject = new GameObject("Emoji", typeof(TextMeshPro));
            emojiObject.transform.SetParent(root.transform, false);
            TextMeshPro emoji = emojiObject.GetComponent<TextMeshPro>();
            emoji.font = font;
            emoji.fontSize = emojiSize;
            emoji.alignment = TextAlignmentOptions.Center;
            emoji.textWrappingMode = TextWrappingModes.NoWrap;
            emoji.rectTransform.sizeDelta = new Vector2(Mathf.Abs(slotSpacing.x), Mathf.Abs(slotSpacing.y));
            emoji.sortingLayerID = body.sortingLayerID;
            emoji.sortingOrder = body.sortingOrder + 1;

            var pictureObject = new GameObject("Sprite", typeof(SpriteRenderer));
            pictureObject.transform.SetParent(root.transform, false);
            SpriteRenderer picture = pictureObject.GetComponent<SpriteRenderer>();
            picture.sortingLayerID = body.sortingLayerID;
            picture.sortingOrder = body.sortingOrder + 1;

            return new Slot { root = root, emoji = emoji, picture = picture };
        }
    }
}
