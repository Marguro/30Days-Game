using System.Collections.Generic;
using UnityEngine;

namespace ShapeDrawing
{
    /// <summary>
    /// Turns what the player drew into a score. Plain C#, only math.
    /// </summary>
    public static class TraceScorer
    {
        /// <summary>
        /// How closely the drawn points follow the guide, from 0 to 1.
        /// Each point gets a mark for its distance to the guide, and this is the average.
        /// </summary>
        public static float GetAccuracy(List<Vector2> stroke, ShapePath path, float fullScoreDistance, float noScoreDistance)
        {
            if (stroke.Count == 0)
                return 0f;

            float total = 0f;
            foreach (Vector2 point in stroke)
            {
                path.GetClosestPosition(point, out float distance);

                // 1 when close enough, 0 when too far, and in between it drops evenly.
                total += Mathf.InverseLerp(noScoreDistance, fullScoreDistance, distance);
            }

            return total / stroke.Count;
        }

        /// <summary>
        /// The final score, 0 to 100. The two are multiplied, so drawing a tiny part
        /// perfectly, or all of it badly, both score low.
        /// </summary>
        public static int GetScore(float accuracy, float coverage)
        {
            return Mathf.RoundToInt(Mathf.Clamp01(accuracy * coverage) * 100f);
        }
    }
}
