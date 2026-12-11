using System.Collections.Generic;
using UnityEngine;

namespace ShapeDrawing
{
    /// <summary>
    /// Shows a ShapePath on screen: the dots, the start marker and the direction arrow.
    /// </summary>
    public class PathVisual : MonoBehaviour
    {
        // Where the arrow stops. Just before 1, so it still points the way the player arrives.
        private const float ArrowEnd = 0.995f;

        [SerializeField] private GameObject dotPrefab;
        [SerializeField] private Transform startMarker;
        [SerializeField] private Transform directionArrow;

        [Tooltip("How far ahead of the player's progress the arrow sits. 0.08 means 8% of the way around.")]
        [SerializeField, Range(0f, 0.5f)] private float arrowPosition = 0.08f;

        private readonly List<GameObject> dots = new List<GameObject>();

        public void Show(ShapePath path, int dotCount)
        {
            // Reuse the dots we already have and only create the missing ones.
            while (dots.Count < dotCount)
                dots.Add(Instantiate(dotPrefab, transform));

            // An open shape needs a dot on its end point. On a closed one, that's the start again.
            float gaps = path.IsClosed ? dotCount : dotCount - 1;

            for (int i = 0; i < dots.Count; i++)
            {
                bool isUsed = i < dotCount;
                dots[i].SetActive(isUsed);

                if (isUsed)
                    dots[i].transform.localPosition = path.GetPoint(i / gaps);
            }

            startMarker.localPosition = path.StartPoint;
            MoveArrow(path, 0f);
            SetVisible(true);
        }

        public void Hide()
        {
            SetVisible(false);
        }

        /// <summary>
        /// Keeps the arrow just ahead of the player, to show where to continue and which way.
        /// It stops at the end point, so it never starts around the shape again.
        /// </summary>
        public void MoveArrow(ShapePath path, float progress)
        {
            float position = Mathf.Min(progress + arrowPosition, ArrowEnd);
            directionArrow.localPosition = path.GetPoint(position);

            Vector2 direction = path.GetDirection(position);
            float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
            directionArrow.localRotation = Quaternion.Euler(0f, 0f, angle);
        }

        private void SetVisible(bool isVisible)
        {
            gameObject.SetActive(isVisible);
            startMarker.gameObject.SetActive(isVisible);
            directionArrow.gameObject.SetActive(isVisible);
        }
    }
}
