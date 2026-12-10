using UnityEngine;

namespace MeldingPot
{
    /// <summary>
    /// Works out how much of one shape the player has followed,
    /// and whether they are going the wrong way. Plain C#, only math.
    /// </summary>
    public class MeldProgress
    {
        // The player has to continue from where they got to. This is how far past that
        // point still counts (0.15 = 15% of the shape), so cutting a corner is fine
        // but nobody can skip a big part.
        private const float MaxSkip = 0.15f;

        // Going backwards this far counts as "wrong way". Ignores small shakes of the hand.
        private const float WrongWayDistance = 0.03f;

        // The last point can land just short of the end, so 98% counts as done.
        private const float FinishedAt = 0.98f;

        // Drawing on the inside of a curve covers the guide faster than the pointer moves.
        // Anything faster than this is a jump over a corner, not drawing.
        private const float MaxSpeedUp = 3f;

        private readonly MeldPath path;
        private readonly float followDistance;

        private bool hasLastPoint;
        private Vector2 lastPoint;
        private float lastPosition;
        private float backwardDistance;
        private float reached;
        private float skipped;

        public MeldProgress(MeldPath path, float followDistance)
        {
            this.path = path;
            this.followDistance = followDistance;
        }

        public bool IsComplete => reached >= FinishedAt;

        /// <summary>0 to 1: how far along the shape the player got.</summary>
        public float Value => IsComplete ? 1f : reached;

        /// <summary>0 to 1: how much of the shape was really drawn. Like Value, but without the gaps the player skipped.</summary>
        public float Coverage => Mathf.Clamp01(Value - skipped);

        public bool IsWrongWay => backwardDistance >= WrongWayDistance;

        /// <summary>Call when the line starts or comes back to the guide, so a jump to a new place isn't counted as movement.</summary>
        public void StartLine()
        {
            hasLastPoint = false;
            backwardDistance = 0f;
        }

        public void AddPoint(Vector2 point)
        {
            // The end is reached, so there is nothing more to follow.
            if (IsComplete)
                return;

            float position = path.GetClosestPosition(point, out float distance);

            // Too far from the guide: this point doesn't count.
            if (distance > followDistance)
            {
                StartLine();
                return;
            }

            if (hasLastPoint)
                Move(position, Vector2.Distance(lastPoint, point));

            lastPoint = point;
            lastPosition = position;
            hasLastPoint = true;
        }

        private void Move(float position, float drawnDistance)
        {
            float moved = Difference(lastPosition, position);

            if (moved < 0f)
            {
                backwardDistance -= moved;
                return;
            }

            if (moved > 0f)
                backwardDistance = 0f;

            // Only new ground counts, and only when it continues from where the player got to.
            float ahead = Difference(reached, position);
            if (ahead > 0f && ahead <= MaxSkip)
            {
                reached += ahead;

                // Progress can jump over a small gap, but the gap itself wasn't drawn.
                float drawn = Mathf.Min(moved, MaxSpeedUp * drawnDistance / path.Length);
                skipped += Mathf.Max(0f, ahead - drawn);
            }
        }

        /// <summary>Shortest way from one position to another on a closed path: 0.9 to 0.1 is +0.2, not -0.8.</summary>
        private static float Difference(float from, float to)
        {
            return Mathf.Repeat(to - from + 0.5f, 1f) - 0.5f;
        }
    }
}
