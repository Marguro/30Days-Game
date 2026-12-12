using UnityEngine;

namespace MeldingPot
{
    /// <summary>
    /// Keeps a picture in the middle of the camera and big enough to fill the screen, like the kitchen wood.
    /// ExecuteAlways makes it also work before Play, so you see where it will be.
    /// </summary>
    [ExecuteAlways]
    public class BackgroundView : MonoBehaviour
    {
        [Tooltip("How high the camera's view is when the picture has its normal size. With a bigger view it grows too.")]
        [SerializeField, Min(0.1f)] private float normalViewHeight = 10f;

        // LateUpdate, so the camera has already moved this frame.
        private void LateUpdate()
        {
            Camera cam = Camera.main;
            if (cam == null)
                return;

            Vector3 bottom = GetWorldPoint(cam, new Vector2(cam.pixelRect.center.x, cam.pixelRect.yMin));
            Vector3 top = GetWorldPoint(cam, new Vector2(cam.pixelRect.center.x, cam.pixelRect.yMax));

            float parentScale = transform.parent != null ? transform.parent.lossyScale.x : 1f;
            float scale = Vector3.Distance(bottom, top) / (normalViewHeight * parentScale);
            transform.position = (bottom + top) / 2f;
            transform.localScale = new Vector3(scale, scale, 1f);
        }

        private Vector3 GetWorldPoint(Camera cam, Vector3 screen)
        {
            screen.z = transform.position.z - cam.transform.position.z;
            return cam.ScreenToWorldPoint(screen);
        }
    }
}
