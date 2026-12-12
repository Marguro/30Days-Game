using UnityEngine;
using UnityEngine.UI;

namespace Upgrades
{
    /// <summary>
    /// Put this on a picture that looks different at a higher kitchen level, like the pot or the wall.
    /// It works on a Sprite Renderer or a UI Image, in any scene. It reads the level when it is shown,
    /// and changes again when the player buys a level. Set the pictures in KitchenLevels.
    /// </summary>
    public class KitchenPart : MonoBehaviour
    {
        [SerializeField] private KitchenProgress progress;
        [Tooltip("Which part this is. KitchenLevels uses this name to give it a picture.")]
        [SerializeField] private KitchenPartName part;

        private SpriteRenderer spriteRenderer;
        private Image image;

        // The picture it has in the scene. Used until a level gives it another one.
        private Sprite startSprite;

        private void Awake()
        {
            spriteRenderer = GetComponent<SpriteRenderer>();
            image = GetComponent<Image>();
            startSprite = spriteRenderer != null ? spriteRenderer.sprite : image != null ? image.sprite : null;

            if (spriteRenderer == null && image == null)
                Debug.LogWarning("Kitchen Part: put this on an object with a Sprite Renderer or an Image.", this);
        }

        private void OnEnable()
        {
            progress.Changed += Refresh;
            Refresh();
        }

        private void OnDisable()
        {
            progress.Changed -= Refresh;
        }

        private void Refresh()
        {
            Sprite sprite = progress.GetLook(part);
            if (sprite == null)
                sprite = startSprite;

            if (spriteRenderer != null)
                spriteRenderer.sprite = sprite;

            if (image != null)
                image.sprite = sprite;
        }
    }
}
