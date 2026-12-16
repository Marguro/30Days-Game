using ThirtyDays.Core;
using UnityEngine;

namespace ThirtyDays.Town
{
    /// <summary>
    /// The surroundings of a stall, as world objects in front of the shop: background, awning, vendor, counter and
    /// goods. One scene serves every vendor; the art comes from the VendorDefinition. StallPanelView shows and hides
    /// it, and draws the UI on top.
    /// </summary>
    public class StallScene : MonoBehaviour
    {
        [SerializeField] private Camera view;
        [Tooltip("Holds every part. It is hidden until a stall is open, so it can be left ticked to preview.")]
        [SerializeField] private GameObject parts;
        [SerializeField] private StallPart background;
        [SerializeField] private StallPart awning;
        [SerializeField] private StallPart character;
        [SerializeField] private StallPart counter;
        [SerializeField] private StallPart goods;

        private VendorDefinition shown;
        private float shownAspect;

        private void Awake() => parts.SetActive(false);

        private void LateUpdate()
        {
            // The window can change shape while a stall is open.
            if (shown != null && !Mathf.Approximately(view.aspect, shownAspect))
                Show(shown);
        }

        public void Show(VendorDefinition vendor)
        {
            shown = vendor;
            shownAspect = view.aspect;
            parts.SetActive(true);

            // The background and awning reach across the screen, whatever its shape.
            float height = view.orthographicSize * 2f;
            float width = height * shownAspect;
            background.Size = new Vector2(width, height);
            awning.Size = new Vector2(width, awning.Size.y);

            Color wood = vendor.awningColor * 0.6f;
            wood.a = 1f;

            background.Show(vendor.backgroundSprite, vendor.backdropColor);
            awning.Show(vendor.awningSprite, vendor.awningColor);
            character.Show(vendor.characterSprite, Color.white, vendor.face);
            counter.Show(vendor.counterSprite, wood);
            goods.Show(vendor.goodsSprite, Color.white, vendor.goodsOnCounter);
        }

        public void Hide()
        {
            shown = null;
            parts.SetActive(false);
        }
    }
}
