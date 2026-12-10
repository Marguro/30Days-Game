using UnityEngine;

namespace MeldingPot
{
    /// <summary>
    /// The shape the player has to follow, stored as evenly spaced points in order:
    /// point 0 is the start, and the order is the required direction.
    /// Every shape is closed, so the path ends where it started.
    /// Plain C# (no MonoBehaviour), because it is only math.
    /// Points are local to the pot, so moving or scaling the pot moves the path with it.
    /// </summary>
    public class MeldPath
    {
        // Divides evenly by 3, 4 and 10 sides, so the corners of every shape stay sharp.
        private const int PointCount = 240;

        private readonly Vector2[] points;

        private MeldPath(Vector2[] points)
        {
            this.points = points;

            for (int i = 0; i < points.Length; i++)
                Length += Vector2.Distance(points[i], points[(i + 1) % points.Length]);
        }

        public Vector2 StartPoint => points[0];

        /// <summary>Distance all the way around.</summary>
        public float Length { get; }

        public static MeldPath Create(MeldingPotSettings settings)
        {
            // To add a shape: add it to MeldShape, then add a case here.
            switch (settings.shape)
            {
                // The angle is where the first corner goes: 90 is the top, 135 is the top left.
                case MeldShape.Triangle:
                    return new MeldPath(CreatePolygon(3, 90f, settings, 1f));
                case MeldShape.Square:
                    return new MeldPath(CreatePolygon(4, 135f, settings, 1f));
                case MeldShape.Star:
                    return new MeldPath(CreatePolygon(10, 90f, settings, 0.5f));
                case MeldShape.Circle:
                default:
                    return new MeldPath(CreatePolygon(PointCount, 90f, settings, 1f));
            }
        }

        /// <summary>Position along the path. 0 is the start, 0.5 is halfway, 1 is back at the start.</summary>
        public Vector2 GetPoint(float progress)
        {
            float position = Mathf.Repeat(progress, 1f) * points.Length;
            int index = Mathf.FloorToInt(position);

            Vector2 from = points[index % points.Length];
            Vector2 to = points[(index + 1) % points.Length];
            return Vector2.Lerp(from, to, position - index);
        }

        /// <summary>Which way the player should be moving at this position (length is 1).</summary>
        public Vector2 GetDirection(float progress)
        {
            const float step = 0.5f / PointCount;
            return (GetPoint(progress + step) - GetPoint(progress - step)).normalized;
        }

        /// <summary>The opposite of GetPoint: the position (0 to 1) on the path closest to a point.</summary>
        public float GetClosestPosition(Vector2 point, out float distance)
        {
            float bestPosition = 0f;
            float bestSqrDistance = float.MaxValue;

            for (int i = 0; i < points.Length; i++)
            {
                Vector2 from = points[i];
                Vector2 line = points[(i + 1) % points.Length] - from;

                // How far along this small piece the closest spot is (0 = start, 1 = end).
                float along = Mathf.Clamp01(Vector2.Dot(point - from, line) / line.sqrMagnitude);
                float sqrDistance = (from + line * along - point).sqrMagnitude;

                if (sqrDistance < bestSqrDistance)
                {
                    bestSqrDistance = sqrDistance;
                    bestPosition = (i + along) / points.Length;
                }
            }

            distance = Mathf.Sqrt(bestSqrDistance);
            return Mathf.Repeat(bestPosition, 1f);
        }

        /// <summary>
        /// Places corners around a circle and joins them with straight lines.
        /// A star is the same thing with every second corner pulled in (innerSize below 1),
        /// and a circle is one with so many corners that it looks round.
        /// </summary>
        private static Vector2[] CreatePolygon(int cornerCount, float startAngle, MeldingPotSettings settings, float innerSize)
        {
            float turn = settings.direction == MeldDirection.Clockwise ? -1f : 1f;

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
    }
}
