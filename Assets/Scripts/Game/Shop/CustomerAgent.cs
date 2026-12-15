using ThirtyDays.Core;
using TMPro;
using UnityEngine;

namespace ThirtyDays.Shop
{
    /// <summary>
    /// The picture of one customer. It has no rules and no timer: ShopFloor tells it where to stand and what to show.
    /// Above the head is a bubble: what the customer is looking for, then what they took (or that they found nothing).
    /// </summary>
    public class CustomerAgent : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer body;
        [SerializeField] private GameObject bubble;
        [Tooltip("Shows an emoji. Used when the product has no sprite.")]
        [SerializeField] private TextMeshPro bubbleText;
        [Tooltip("Shows the product's sprite when it has one.")]
        [SerializeField] private SpriteRenderer bubbleSprite;
        [SerializeField] private Vector2 bubbleSpriteBox = new Vector2(0.5f, 0.5f);

        public int Id { get; set; }

        public void SetLook(Color tint, int sortingOrder)
        {
            body.color = tint;
            body.sortingOrder = sortingOrder;
            bubbleText.sortingLayerID = body.sortingLayerID;
            bubbleText.sortingOrder = sortingOrder + 100;
            bubbleSprite.sortingLayerID = body.sortingLayerID;
            bubbleSprite.sortingOrder = sortingOrder + 100;
        }

        public void SetFacing(bool faceLeft) => body.flipX = faceLeft;

        public void HideBubble() => bubble.SetActive(false);

        /// <summary>"Looking for": the kind of product and how many.</summary>
        public void ShowWanted(ProductCategory category, int quantity) =>
            ShowEmoji($"{(category == ProductCategory.Food ? "🍲" : "🧪")}×{quantity}");

        /// <summary>"Got it": what the customer took.</summary>
        public void ShowTaken(ProductDefinition product, int quantity)
        {
            if (product == null)
            {
                ShowEmoji($"📦×{quantity}");
            }
            else if (product.HasSprite)
            {
                bubble.SetActive(true);
                bubbleText.gameObject.SetActive(false);
                bubbleSprite.gameObject.SetActive(true);
                bubbleSprite.sprite = product.iconSprite;
                Vector2 size = product.iconSprite.bounds.size;
                float scale = Mathf.Min(bubbleSpriteBox.x / size.x, bubbleSpriteBox.y / size.y);
                bubbleSprite.transform.localScale = new Vector3(scale, scale, 1f);
            }
            else
            {
                ShowEmoji($"{product.icon}×{quantity}");
            }
        }

        /// <summary>"Nothing here."</summary>
        public void ShowNothing() => ShowEmoji("💭❌");

        private void ShowEmoji(string text)
        {
            bubble.SetActive(true);
            bubbleSprite.gameObject.SetActive(false);
            bubbleText.gameObject.SetActive(true);
            bubbleText.text = text;
        }
    }
}
