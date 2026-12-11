using UnityEngine;

namespace ShapeDrawing
{
    /// <summary>
    /// Shows the line the player draws. There is only one line at a time.
    /// Change the look on the StrokeLine prefab.
    /// </summary>
    public class StrokeVisual : MonoBehaviour
    {
        [SerializeField] private LineRenderer linePrefab;
        [SerializeField, Min(0.01f)] private float width = 0.22f;

        private LineRenderer line;

        public void Clear()
        {
            if (line != null)
                line.positionCount = 0;
        }

        public void StartLine()
        {
            // Created once, then used again for every shape.
            if (line == null)
                line = Instantiate(linePrefab, transform);

            // A LineRenderer ignores the object's scale for its width, so apply it here.
            line.widthMultiplier = width * transform.lossyScale.x;
            line.positionCount = 0;
        }

        public void AddPoint(Vector2 point)
        {
            line.positionCount++;
            line.SetPosition(line.positionCount - 1, point);
        }
    }
}
