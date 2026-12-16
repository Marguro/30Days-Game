using UnityEngine;

namespace ShapeDrawing
{
    /// <summary>
    /// The shape the player has to follow, stored as evenly spaced points in order:
    /// point 0 is the start, and the order is the required direction.
    /// A closed shape (circle, star) ends where it started. An open one (W, spiral) has its own end point.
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

        // Clockwise from the top left, for a radius of 1. The top corners are the furthest from the middle.
        private static readonly Vector2[] ShieldCorners =
        {
            new Vector2(-0.67f, 0.74f),
            new Vector2(0.67f, 0.74f),
            new Vector2(0.67f, -0.11f),
            new Vector2(0f, -0.85f),
            new Vector2(-0.67f, -0.11f)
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
                case ShapeType.Drop:
                    return new ShapePath(CreateDrop(settings), true);
                case ShapeType.Spiral:
                    return new ShapePath(CreateSpiral(settings), false);
                case ShapeType.Shield:
                    return new ShapePath(CreateClosedLine(ShieldCorners, settings, true), true);
                case ShapeType.Diamond:
                    return new ShapePath(CreatePolygon(4, 90f, settings, 1f), true);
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

        /// <summary>A water drop: a point at the top, two straight sides, and a round bottom.</summary>
        private static Vector2[] CreateDrop(ShapePattern settings)
        {
            // For a radius of 1, the point is at 1 and the round bottom reaches -1.
            const float roundSize = 0.65f;
            const float roundCentre = roundSize - 1f;
            const int roundPoints = 60;

            // The angle where the straight sides touch the round part without a corner.
            float sideAngle = Mathf.Acos(roundSize / (1f - roundCentre));
            float startAngle = Mathf.PI / 2f - sideAngle;
            float turnAngle = 2f * Mathf.PI - 2f * sideAngle;

            var corners = new Vector2[roundPoints + 2];
            corners[0] = Vector2.up;
            for (int i = 0; i <= roundPoints; i++)
            {
                float angle = startAngle - turnAngle * i / roundPoints;
                float x = Mathf.Cos(angle) * roundSize;
                float y = Mathf.Sin(angle) * roundSize + roundCentre;
                corners[i + 1] = new Vector2(x, y);
            }

            return CreateClosedLine(corners, settings, false);
        }

        /// <summary>
        /// Joins corners with straight lines and goes back to the first one. The corners are clockwise, for a radius of 1.
        /// The shape has to be the same on both sides, because the other direction is only a flip.
        /// </summary>
        private static Vector2[] CreateClosedLine(Vector2[] corners, ShapePattern settings, bool hasSharpCorners)
        {
            float side = settings.direction == DrawDirection.Clockwise ? 1f : -1f;

            // One more than the corners, to go back to the start.
            var line = new Vector2[corners.Length + 1];
            for (int i = 0; i < line.Length; i++)
            {
                Vector2 corner = corners[i % corners.Length];
                line[i] = new Vector2(corner.x * side, corner.y) * settings.radius;
            }

            // The last point is the first one again, and a closed shape doesn't need it twice.
            Vector2[] result = SpaceEvenly(line);
            System.Array.Resize(ref result, PointCount);

            // Most corners are between two points. Move the closest point onto each one, so the corners stay sharp.
            // A round part doesn't need this.
            if (hasSharpCorners)
            {
                foreach (Vector2 corner in line)
                    result[GetClosestIndex(result, corner)] = corner;
            }

            return result;
        }

        private static int GetClosestIndex(Vector2[] points, Vector2 target)
        {
            int closest = 0;
            for (int i = 1; i < points.Length; i++)
            {
                if ((points[i] - target).sqrMagnitude < (points[closest] - target).sqrMagnitude)
                    closest = i;
            }

            return closest;
        }

        /// <summary>A line that turns around the middle and gets further away all the time.</summary>
        private static Vector2[] CreateSpiral(ShapePattern settings)
        {
            const float turns = 1.75f;
            const float endAngle = 110f; // just left of the top
            const int cornerCount = 200;

            float turn = settings.direction == DrawDirection.Clockwise ? -1f : 1f;

            var corners = new Vector2[cornerCount];
            for (int i = 0; i < cornerCount; i++)
            {
                float along = i / (cornerCount - 1f);
                float angle = (endAngle - turn * 360f * turns * (1f - along)) * Mathf.Deg2Rad;
                corners[i] = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * (along * settings.radius);
            }

            return SpaceEvenly(corners);
        }

        /// <summary>
        /// Walks along the corners and puts a point after every same distance.
        /// A curve has long and short pieces, and without this the dots would be closer together in some places.
        /// </summary>
        private static Vector2[] SpaceEvenly(Vector2[] corners)
        {
            float length = 0f;
            for (int i = 1; i < corners.Length; i++)
                length += Vector2.Distance(corners[i - 1], corners[i]);

            var result = new Vector2[PointCount + 1];
            int corner = 1;
            float walked = 0f; // the distance up to the start of this piece

            for (int i = 0; i <= PointCount; i++)
            {
                float target = length * i / PointCount;
                float piece = Vector2.Distance(corners[corner - 1], corners[corner]);

                // Go to the piece this point is on.
                while (walked + piece < target && corner < corners.Length - 1)
                {
                    walked += piece;
                    corner++;
                    piece = Vector2.Distance(corners[corner - 1], corners[corner]);
                }

                result[i] = Vector2.Lerp(corners[corner - 1], corners[corner], (target - walked) / piece);
            }

            return result;
        }
    }
}
