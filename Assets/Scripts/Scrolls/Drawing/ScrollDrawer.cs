using System;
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

        // The points of all the lines together.
        private readonly List<Vector2> allPoints = new List<Vector2>();

        // The line the player is drawing now, or null.
        private RoundLine currentLine;
        private bool hasNewPoints;
        private Color inkColor = Color.black;

        /// <summary>A line was finished, or everything was removed.</summary>
        public event Action DrawingChanged;

        /// <summary>Everything the player has drawn, as points. They are local to this object.</summary>
        public IReadOnlyList<Vector2> Points => allPoints;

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

        /// <summary>Changes the color of everything on the paper, and of the next lines.</summary>
        public void SetInkColor(Color color)
        {
            inkColor = color;
            foreach (RoundLine line in lines)
                line.SetColor(color);
        }

        /// <summary>Removes everything the player has drawn.</summary>
        public void Clear()
        {
            foreach (RoundLine line in lines)
                Destroy(line.gameObject);

            lines.Clear();
            points.Clear();
            allPoints.Clear();
            currentLine = null;
            hasNewPoints = false;
            DrawingChanged?.Invoke();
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
            allPoints.Add(point);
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
            // Nothing to stop, for example when the player lets go outside the paper.
            if (currentLine == null)
                return;

            // The last points may not be drawn yet.
            if (hasNewPoints)
                DrawCurrentLine();

            currentLine = null;
            DrawingChanged?.Invoke();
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
