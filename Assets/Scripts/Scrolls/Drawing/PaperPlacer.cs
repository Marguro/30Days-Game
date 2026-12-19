using UnityEngine;

namespace Scrolls
{
    /// <summary>
    /// Puts the paper on top of the PaperSpot, an empty rectangle in ScrollUI.
    /// The paper is not UI, so without this the buttons could cover it on some screen sizes.
    /// Move or resize the PaperSpot to move or resize the paper. It also works before you press Play.
    /// </summary>
    [ExecuteAlways]
    public class PaperPlacer : MonoBehaviour
    {
        [Tooltip("The PaperSpot object inside ScrollUI.")]
        [SerializeField] private RectTransform spot;

        [Tooltip("How wide the paper is when it isn't scaled.")]
        [SerializeField, Min(0.1f)] private float paperWidth = 5.86f;

        // LateUpdate, so the UI is already in its place.
        private void LateUpdate()
        {
            Camera cam = Camera.main;
            if (cam == null || spot == null)
                return;

            // The UI is measured in pixels and the paper in world units, so convert both sides of the rectangle.
            Rect rect = spot.rect;
            Vector3 left = GetWorldPoint(cam, spot.TransformPoint(new Vector2(rect.xMin, rect.center.y)));
            Vector3 right = GetWorldPoint(cam, spot.TransformPoint(new Vector2(rect.xMax, rect.center.y)));

            float scale = Vector3.Distance(left, right) / paperWidth;
            transform.position = (left + right) / 2f;
            transform.localScale = new Vector3(scale, scale, 1f);
        }

        private Vector3 GetWorldPoint(Camera cam, Vector3 screen)
        {
            screen.z = transform.position.z - cam.transform.position.z;
            return cam.ScreenToWorldPoint(screen);
        }
    }
}
