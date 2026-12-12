using UnityEngine;

namespace MeldingPot
{
    /// <summary>
    /// Places the pot in front of the camera, so the prefab works anywhere in a scene.
    /// While preparing, the pot is small and sits on the PotSpot, a rectangle in the Preparing UI.
    /// It finds the PotSpot by itself, but you can also drag one into Small Spot.
    /// This keeps it above the slots on every screen size. While melding, it is big and in the middle,
    /// so the shapes are easy to draw with a finger.
    /// ExecuteAlways makes it also work before Play, so the pot follows Small Spot while you move it.
    /// </summary>
    [ExecuteAlways]
    public class PotView : MonoBehaviour
    {
        [Tooltip("Turn this off to keep the pot small while drawing too.")]
        [SerializeField] private bool growWhileMelding = true;

        [Tooltip("How wide the pot picture is when it isn't scaled.")]
        [SerializeField, Min(0.1f)] private float potWidth = 7f;

        [Tooltip("How high the camera's view is when the big pot and the fade have their normal size. With a bigger view they grow too.")]
        [SerializeField, Min(0.1f)] private float normalViewHeight = 10f;

        [Header("Parts of the prefab")]
        [SerializeField] private MeldingPotController controller;
        [Tooltip("The pot and everything on it, including the drawing.")]
        [SerializeField] private Transform pot;
        [Tooltip("Where the small pot sits. Leave empty to use the PotSpot in the scene. Move or resize it to change where the small pot is.")]
        [SerializeField] private RectTransform smallSpot;
        [Tooltip("Hidden while the pot is big, because it would be behind the text at the top.")]
        [SerializeField] private GameObject farSteam;
        [Tooltip("See-through wood in front of the pot. It fills the screen and makes the pot pale behind the result.")]
        [SerializeField] private GameObject resultFade;

        // The PotSpot found in the scene, when Small Spot is empty.
        private RectTransform foundSpot;

        // LateUpdate, so the UI is already in its place.
        private void LateUpdate()
        {
            Camera cam = Camera.main;
            if (cam == null)
                return;

            bool isBig = controller.State != MeldingPotState.Preparing && growWhileMelding;
            farSteam.SetActive(!isBig);
            resultFade.SetActive(controller.Result != null);

            PlaceInMiddle(cam, resultFade.transform);

            RectTransform spot = GetSmallSpot();
            if (isBig || spot == null)
                PlaceInMiddle(cam, pot);
            else
                PlaceOnSmallSpot(cam, spot);
        }

        private RectTransform GetSmallSpot()
        {
            if (smallSpot != null)
                return smallSpot;

            // The Preparing UI is another prefab, so look for its PotSpot in the scene.
            if (foundSpot == null)
            {
                PotSpot potSpot = FindAnyObjectByType<PotSpot>(FindObjectsInactive.Include);
                if (potSpot != null)
                    foundSpot = (RectTransform)potSpot.transform;
            }

            return foundSpot;
        }

        // Puts a part in the middle of the screen. It grows and shrinks with the camera's view.
        private void PlaceInMiddle(Camera cam, Transform part)
        {
            Vector3 bottom = GetWorldPoint(cam, new Vector2(cam.pixelRect.center.x, cam.pixelRect.yMin));
            Vector3 top = GetWorldPoint(cam, new Vector2(cam.pixelRect.center.x, cam.pixelRect.yMax));

            float scale = Vector3.Distance(bottom, top) / (normalViewHeight * part.parent.lossyScale.x);
            part.position = (bottom + top) / 2f;
            part.localScale = new Vector3(scale, scale, 1f);
        }

        private void PlaceOnSmallSpot(Camera cam, RectTransform spot)
        {
            // The UI is measured in pixels and the pot in world units, so convert both sides of the rectangle.
            Rect rect = spot.rect;
            Vector3 left = GetWorldPoint(cam, spot.TransformPoint(new Vector2(rect.xMin, rect.center.y)));
            Vector3 right = GetWorldPoint(cam, spot.TransformPoint(new Vector2(rect.xMax, rect.center.y)));

            float scale = Vector3.Distance(left, right) / (potWidth * pot.parent.lossyScale.x);
            pot.position = (left + right) / 2f;
            pot.localScale = new Vector3(scale, scale, 1f);
        }

        private Vector3 GetWorldPoint(Camera cam, Vector3 screen)
        {
            screen.z = pot.parent.position.z - cam.transform.position.z;
            return cam.ScreenToWorldPoint(screen);
        }
    }
}
