using TMPro;
using UnityEngine;

namespace ThirtyDays.Town
{
    /// <summary>
    /// One piece of the stall's surroundings, such as the background or the vendor. It shows the sprite it is given.
    /// Without a sprite it shows a placeholder: its emoji label when it has one, otherwise a flat colour.
    /// The art is fitted into <see cref="size"/>, so sprites of any resolution land in the same place.
    /// </summary>
    public class StallPart : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer picture;
        [Tooltip("Placeholder for parts drawn as emoji. Leave empty for parts drawn as a flat colour.")]
        [SerializeField] private TextMeshPro emoji;
        [Tooltip("A plain white sprite, tinted for the flat colour placeholder.")]
        [SerializeField] private Sprite plain;
        [Tooltip("The space the art is fitted into, in world units.")]
        [SerializeField] private Vector2 size = Vector2.one;
        [Tooltip("On: a sprite fills the whole space and may be cropped. Off: the whole sprite fits inside it.")]
        [SerializeField] private bool cover;

        public Vector2 Size
        {
            get => size;
            set => size = value;
        }

        public void Show(Sprite art, Color color, string placeholder = "")
        {
            bool asEmoji = art == null && emoji != null;
            picture.gameObject.SetActive(!asEmoji);
            if (emoji != null)
            {
                emoji.gameObject.SetActive(asEmoji);
                emoji.text = placeholder;
            }

            if (asEmoji)
                return;

            picture.sprite = art != null ? art : plain;
            picture.color = art != null ? Color.white : color;
            Fit(keepShape: art != null);
        }

        private void Fit(bool keepShape)
        {
            Bounds bounds = picture.sprite.bounds;
            var scale = new Vector2(size.x / bounds.size.x, size.y / bounds.size.y);
            if (keepShape)
                scale = Vector2.one * (cover ? Mathf.Max(scale.x, scale.y) : Mathf.Min(scale.x, scale.y));

            picture.transform.localScale = new Vector3(scale.x, scale.y, 1f);
            picture.transform.localPosition = new Vector3(-bounds.center.x * scale.x, -bounds.center.y * scale.y, 0f);
        }

        // Shows the space in the Scene view, to help place and size the part.
        private void OnDrawGizmosSelected()
        {
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.DrawWireCube(Vector3.zero, size);
        }
    }
}
