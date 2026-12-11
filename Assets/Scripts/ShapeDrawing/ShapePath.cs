using UnityEngine;

namespace ShapeDrawing
{
    /// <summary>
    /// The shape the player has to follow, stored as evenly spaced points in order:
    /// point 0 is the start, and the order is the required direction.
    /// A closed shape (circle, star) ends where it started. An open one (W) has its own end point.
    /// Plain C# (no MonoBehaviour), because it is only math.
    /// Points are local to the ShapeDrawer, so moving or scaling it moves the path with it.
    /// </summary>
    public class ShapePath
    {
        // Divides evenly by 3, 4 and 10 sides, so the corners of every shape stay sharp.
        private const int PointCount = 240;

        // Left to right, for a radius of 1. All four lines are the same length, so the dots are evenly spaced.
        private static readonly Vector2[] WCorners =
        {
            new Vector2(-0.866f, 0.5f),
            new Vector2(-0.433f, -0.6f),
            new Vector2(0f, 0.5f),
            new Vector2(0.433f, -0.6f),
            new Vector2(0.866f, 0.5f)
        };

        private readonly Vector2[] points;
        private readonly bool isClosed;

        // The small lines between the points. A closed shape has one more, from the last point back to the first.
        private readonly int lineCount;

        private ShapePath(Vector2[] points, bool isClosed)
        {
            this.points = points;
            this.isClosed = isClosed;
            lineCount = isClosed ? points.Length : points.Length - 1;

            for (int i = 0; i < lineCount; i++)
                Length += Vector2.Distance(points[i], points[(i + 1) % points.Length]);
        }

        public bool IsClosed => isClosed;

        public Vector2 StartPoint => points[0];

        /// <summary>Distance from the start to the end.</summary>
        public float Length { get; }

        public static ShapePath Create(ShapePattern settings)
        {
            // To add a shape: add it to ShapeType, then add a case here.
            switch (settings.shape)
            {
                // The angle is where the first corner goes: 90 is the top, 135 is the top left.
                case ShapeType.Triangle:
                    return new ShapePath(CreatePolygon(3, 90f, settings, 1f), true);
                case ShapeType.Square:
                    return new ShapePath(CreatePolygon(4, 135f, settings, 1f), true);
                case ShapeType.Star:
                    return new ShapePath(CreatePolygon(10, 90f, settings, 0.5f), true);
                case ShapeType.W:
                    return new ShapePath(CreateOpenLine(WCorners, settings), false);
                case ShapeType.Circle:
                default:
                    return new ShapePath(CreatePolygon(PointCount, 90f, settings, 1f), true);
            }
        }

        /// <summary>Position along the path. 0 is the start, 0.5 is halfway, 1 is the end.</summary>
        public Vector2 GetPoint(float progress)
        {
            // Past the end, a closed shape goes around again and an open one stays at its end point.
            float position = (isClosed ? Mathf.Repeat(progress, 1f) : Mathf.Clamp01(progress)) * lineCount;
            int index = Mathf.Min(Mathf.FloorToInt(position), lineCount - 1);

            Vector2 from = points[index];
            Vector2 to = points[(index + 1) % points.Length];
            return Vector2.Lerp(from, to, position - index);
        }

        /// <summary>Which way the player should be moving at this position (length is 1).</summary>
        public Vector2 GetDirection(float progress)
        {
            const float step = 0.5f / PointCount;
            return (GetPoint(progress + step) - GetPoint(progress - step)).normalized;
        }

        /// <summary>
        /// How far it is from one position to another. Negative means backwards.
        /// A closed shape uses the shortest way around: 0.9 to 0.1 is +0.2, not -0.8.
        /// </summary>
        public float GetDifference(float from, float to)
        {
            return isClosed ? Mathf.Repeat(to - from + 0.5f, 1f) - 0.5f : to - from;
        }

        /// <summary>The opposite of GetPoint: the position (0 to 1) on the path closest to a point.</summary>
        public float GetClosestPosition(Vector2 point, out float distance)
        {
            float bestPosition = 0f;
            float bestSqrDistance = float.MaxValue;

            for (int i = 0; i < lineCount; i++)
            {
                Vector2 from = points[i];
                Vector2 line = points[(i + 1) % points.Length] - from;

                // How far along this small piece the closest spot is (0 = start, 1 = end).
                float along = Mathf.Clamp01(Vector2.Dot(point - from, line) / line.sqrMagnitude);
                float sqrDistance = (from + line * along - point).sqrMagnitude;

                if (sqrDistance < bestSqrDistance)
                {
                    bestSqrDistance = sqrDistance;
                    bestPosition = (i + along) / lineCount;
                }
            }

            distance = Mathf.Sqrt(bestSqrDistance);
            return isClosed ? Mathf.Repeat(bestPosition, 1f) : bestPosition;
        }

        /// <summary>
        /// Places corners around a circle and joins them with straight lines.
        /// A star is the same thing with every second corner pulled in (innerSize below 1),
        /// and a circle is one with so many corners that it looks round.
        /// </summary>
        private static Vector2[] CreatePolygon(int cornerCount, float startAngle, ShapePattern settings, float innerSize)
        {
            float turn = settings.direction == DrawDirection.Clockwise ? -1f : 1f;

            var corners = new Vector2[cornerCount];
            for (int i = 0; i < cornerCount; i++)
            {
                float angle = (startAngle + turn * 360f * i / cornerCount) * Mathf.Deg2Rad;
                float size = i % 2 == 0 ? settings.radius : settings.radius * innerSize;
                corners[i] = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * size;
            }

            var result = new Vector2[PointCount];
            int pointsPerSide = PointCount / cornerCount;
            for (int i = 0; i < PointCount; i++)
            {
                int side = i / pointsPerSide;
                float along = (float)(i % pointsPerSide) / pointsPerSide;
                result[i] = Vector2.Lerp(corners[side], corners[(side + 1) % cornerCount], along);
            }

            return result;
        }

        /// <summary>Joins corners with straight lines, from the first to the last, without going back to the start.</summary>
        private static Vector2[] CreateOpenLine(Vector2[] corners, ShapePattern settings)
        {
            var result = new Vector2[PointCount + 1];
            for (int i = 0; i <= PointCount; i++)
            {
                float position = (float)i * (corners.Length - 1) / PointCount;
                int line = Mathf.Min(Mathf.FloorToInt(position), corners.Length - 2);
                result[i] = Vector2.Lerp(corners[line], corners[line + 1], position - line) * settings.radius;
            }

            if (settings.direction == DrawDirection.CounterClockwise)
                System.Array.Reverse(result);

            return result;
        }
    }
}
