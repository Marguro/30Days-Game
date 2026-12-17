using ThirtyDays.Core;
using UnityEngine;

namespace ThirtyDays.Town
{
    /// <summary>One vendor's building in the town: walls and a roof in their colour, or their own picture.</summary>
    public class TownHouse : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer walls;
        [SerializeField] private SpriteRenderer roof;
        [Tooltip("The space a vendor's own building picture is fitted into, standing on the same ground.")]
        [SerializeField] private Vector2 size = new Vector2(2.6f, 2.05f);

        public void Show(VendorDefinition vendor)
        {
            Sprite own = vendor.mapBuildingSprite;
            roof.gameObject.SetActive(own == null);
            roof.color = vendor.awningColor;
            if (own == null)
                return;

            Bounds bounds = own.bounds;
            float scale = Mathf.Min(size.x / bounds.size.x, size.y / bounds.size.y);
            walls.sprite = own;
            walls.transform.localScale = new Vector3(scale, scale, 1f);
            walls.transform.localPosition = new Vector3(-bounds.center.x * scale, -size.y / 2f - bounds.min.y * scale, 0f);
        }
    }
}
