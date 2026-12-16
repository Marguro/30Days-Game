using System.Collections.Generic;
using ShapeDrawing;
using UnityEngine;

namespace Scrolls
{
    /// <summary>
    /// Lets the player draw on the paper with the mouse or a finger, with as many lines as they want.
    /// It only draws. It doesn't know which spell is on the guide.
    /// </summary>
    public class ScrollDrawer : MonoBehaviour
    {
        [Header("Ink")]
        [Tooltip("A change here is used for the next line.")]
        [SerializeField, Min(0.01f)] private float inkWidth = 0.18f;
        [Tooltip("It can't be see-through. A change here is used for the next line.")]
        [SerializeField, ColorUsage(false)] private Color inkColor = Color.black;

        [Header("Paper")]
        [Tooltip("The part of the paper the player can draw on. It is the yellow box in the Scene view.")]
        [SerializeField] private Vector2 drawingSize = new Vector2(5.4f, 5.4f);

        [Header("Parts of the prefab")]
        [SerializeField] private PointerInput pointerInput;
        [Tooltip("Copied for every line the player draws.")]
        [SerializeField] private RoundLine inkLinePrefab;

        private readonly List<RoundLine> lines = new List<RoundLine>();

        // The points of the line the player is drawing now.
        private readonly List<Vector2> points = new List<Vector2>();

        // The line the player is drawing now, or null.
        private RoundLine currentLine;
        private bool hasNewPoints;

        private void OnEnable()
        {
            pointerInput.Pressed += AddPoint;
            pointerInput.Dragged += AddPoint;
            pointerInput.Released += StopLine;
        }

        private void OnDisable()
        {
            pointerInput.Pressed -= AddPoint;
            pointerInput.Dragged -= AddPoint;
            pointerInput.Released -= StopLine;
        }

        // A fast drag gives many points in one frame, so draw them together at the end of the frame.
        private void LateUpdate()
        {
            if (hasNewPoints)
                DrawCurrentLine();
        }

        /// <summary>Removes everything the player has drawn.</summary>
        public void Clear()
        {
            foreach (RoundLine line in lines)
                Destroy(line.gameObject);

            lines.Clear();
            points.Clear();
            currentLine = null;
            hasNewPoints = false;
        }

        private void AddPoint(Vector2 point)
        {
            // Going off the paper ends the line. Coming back starts a new one.
            if (!IsOnPaper(point))
            {
                StopLine();
                return;
            }

            if (currentLine == null)
                StartLine();

            points.Add(point);
            hasNewPoints = true;
        }

        private void StartLine()
        {
            points.Clear();
            currentLine = Instantiate(inkLinePrefab, transform);
            lines.Add(currentLine);
        }

        private void StopLine()
        {
            // The last points may not be drawn yet.
            if (hasNewPoints)
                DrawCurrentLine();

            currentLine = null;
        }

        private void DrawCurrentLine()
        {
            currentLine.Draw(points, inkWidth, inkColor);
            hasNewPoints = false;
        }

        private bool IsOnPaper(Vector2 point)
        {
            return Mathf.Abs(point.x) <= drawingSize.x / 2f
                && Mathf.Abs(point.y) <= drawingSize.y / 2f;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireCube(Vector3.zero, drawingSize);
        }
    }
}
