using UnityEngine;

namespace ShapeDrawing
{
    public enum ShapeType
    {
        Circle,
        Triangle,
        Square,
        Star,
        W
    }

    public enum DrawDirection
    {
        Clockwise,
        CounterClockwise
    }

    /// <summary>
    /// One pattern the player can be asked to draw, with every value you can tune for it.
    /// Make one asset per pattern and add it to the Patterns list on a ShapeDrawer.
    /// </summary>
    [CreateAssetMenu(fileName = "ShapePattern", menuName = "Scriptable Objects/Shape Pattern")]
    public class ShapePattern : ScriptableObject
    {
        [Header("Shape")]
        public ShapeType shape = ShapeType.Circle;

        [Tooltip("Size of the guide, measured from the centre of the shape to the edge or corners.")]
        [Min(0.1f)] public float radius = 2f;

        [Tooltip("The way the player has to move along the guide. For a W, Clockwise is left to right.")]
        public DrawDirection direction = DrawDirection.Clockwise;

        [Header("Guide")]
        [Tooltip("How many dots make up the guide line.")]
        [Range(8, 100)] public int dotCount = 32;

        [Header("Drawing")]
        [Tooltip("Seconds to draw this shape. 0 means no time limit.")]
        [Min(0f)] public float timeLimit = 0f;

        [Tooltip("Progress stops when the player is further than this from the guide. This is separate from the score.")]
        [Min(0.1f)] public float followDistance = 1f;

        [Header("Score")]
        [Tooltip("Drawing this close to the guide gets full marks. Raise it to make the game easier.")]
        [Min(0f)] public float fullScoreDistance = 0.1f;

        [Tooltip("Drawing this far from the guide gets no marks. In between, marks drop evenly.")]
        [Min(0.01f)] public float noScoreDistance = 0.6f;

        [Tooltip("A finished shape that scores below this is wrong, and the player has to draw it again. 0 accepts every finished shape.")]
        [Range(0, 100)] public int passScore = 75;

        [Tooltip("Points taken off this shape's score for every wrong try. 0 makes retries free.")]
        [Range(0, 100)] public int wrongTryPenalty = 10;

        /// <summary>Goes up every time a value changes in the Inspector, so the guide knows to redraw.</summary>
        public int Version { get; private set; }

        private void OnValidate()
        {
            // "No marks" has to be further away than "full marks".
            noScoreDistance = Mathf.Max(noScoreDistance, fullScoreDistance + 0.01f);

            Version++;
        }
    }
}
