using System;
using System.Collections.Generic;
using ShapeDrawing;
using UnityEngine;

namespace Scrolls
{
    /// <summary>
    /// Compares the drawing with the guide and gives a score, every time the player finishes a line.
    /// The total is the average of the two shapes, so the player has to draw both.
    /// The direction and the order of the lines don't matter.
    /// </summary>
    public class ScrollScore : MonoBehaviour
    {
        [Header("How strict it is")]
        [Tooltip("Ink this close to the guide gets full marks. Raise it to make the game easier.")]
        [SerializeField, Min(0f)] private float fullScoreDistance = 0.03f;
        [Tooltip("Ink this far from the guide gets no marks. In between, marks drop evenly.")]
        [SerializeField, Min(0.01f)] private float noScoreDistance = 0.25f;
        [Tooltip("A part of the guide is covered when there is ink this close to it.")]
        [SerializeField, Min(0.01f)] private float coverDistance = 0.15f;

        [Header("Parts of the prefab")]
        [SerializeField] private ScrollGuide guide;
        [SerializeField] private ScrollDrawer drawer;

        /// <summary>The total is ready to read again.</summary>
        public event Action ScoreChanged;

        /// <summary>0 to 100: the average of the two shapes.</summary>
        public int Total { get; private set; }

        private void OnValidate()
        {
            // "No marks" has to be further away than "full marks".
            noScoreDistance = Mathf.Max(noScoreDistance, fullScoreDistance + 0.01f);
        }

        private void OnEnable()
        {
            drawer.DrawingChanged += CalculateScore;
        }

        private void OnDisable()
        {
            drawer.DrawingChanged -= CalculateScore;
        }

        private void CalculateScore()
        {
            // Every point of ink belongs to the shape it is closest to.
            var outerInk = new List<Vector2>();
            var innerInk = new List<Vector2>();

            foreach (Vector2 drawnPoint in drawer.Points)
            {
                Vector2 point = ToGuidePosition(drawnPoint);
                if (GetDistance(point, guide.OuterPoints) < GetDistance(point, guide.InnerPoints))
                    outerInk.Add(point);
                else
                    innerInk.Add(point);
            }

            int outerScore = GetShapeScore(outerInk, guide.OuterPoints);
            int innerScore = GetShapeScore(innerInk, guide.InnerPoints);
            Total = Mathf.RoundToInt((outerScore + innerScore) / 2f);
            ScoreChanged?.Invoke();
        }

        private int GetShapeScore(List<Vector2> ink, IReadOnlyList<Vector2> shape)
        {
            return TraceScorer.GetScore(GetAccuracy(ink, shape), GetCoverage(ink, shape));
        }

        // How close the ink is to the shape, from 0 to 1. It is the average of every point.
        private float GetAccuracy(List<Vector2> ink, IReadOnlyList<Vector2> shape)
        {
            if (ink.Count == 0)
                return 0f;

            float total = 0f;
            foreach (Vector2 point in ink)
                total += Mathf.InverseLerp(noScoreDistance, fullScoreDistance, GetDistance(point, shape));

            return total / ink.Count;
        }

        // How much of the shape has ink on it, from 0 to 1.
        private float GetCoverage(List<Vector2> ink, IReadOnlyList<Vector2> shape)
        {
            if (shape.Count == 0)
                return 0f;

            int covered = 0;
            foreach (Vector2 point in shape)
            {
                if (GetDistance(point, ink) <= coverDistance)
                    covered++;
            }

            return (float)covered / shape.Count;
        }

        // To the closest of the points.
        private static float GetDistance(Vector2 from, IReadOnlyList<Vector2> points)
        {
            float closest = float.MaxValue;
            for (int i = 0; i < points.Count; i++)
                closest = Mathf.Min(closest, (points[i] - from).sqrMagnitude);

            return Mathf.Sqrt(closest);
        }

        // The guide and the drawing are two objects, so this keeps working when one of them is moved.
        private Vector2 ToGuidePosition(Vector2 drawnPoint)
        {
            return guide.transform.InverseTransformPoint(drawer.transform.TransformPoint(drawnPoint));
        }
    }
}
