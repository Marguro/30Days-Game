using System.Collections.Generic;
using ShapeDrawing;
using UnityEngine;

namespace Scrolls
{
    /// <summary>
    /// The light shapes on the paper that the player draws over. There are two:
    /// the outer one is the type of the spell, and the inner one is its element.
    /// It takes only the shape from a pattern. The sizes are set here, so one pattern can be used for both,
    /// and changing them never changes the Melding Pot.
    /// It also runs outside Play mode, so you can see the guide in the Scene view.
    /// </summary>
    [ExecuteAlways]
    public class ScrollGuide : MonoBehaviour
    {
        // The same as the points in a ShapePath, so every corner stays sharp.
        private const int PointCount = 240;

        [Header("Shapes")]
        [Tooltip("The big shape: the type of the spell.")]
        [SerializeField] private ShapePattern outerPattern;
        [Tooltip("The small shape in the middle: the element.")]
        [SerializeField] private ShapePattern innerPattern;

        [Header("Look")]
        [Tooltip("From the middle of the paper to the corners of the big shape.")]
        [SerializeField, Min(0.1f)] private float outerSize = 2.3f;
        [Tooltip("From the middle of the paper to the corners of the small shape.")]
        [SerializeField, Min(0.1f)] private float innerSize = 0.75f;
        [SerializeField, Min(0.01f)] private float lineWidth = 0.28f;
        [Tooltip("Both shapes use this color. It can't be see-through.")]
        [SerializeField, ColorUsage(false)] private Color color = Color.gray;

        [Header("Parts of the prefab")]
        [SerializeField] private RoundLine outerLine;
        [SerializeField] private RoundLine innerLine;

        private readonly List<Vector2> outerPoints = new List<Vector2>();
        private readonly List<Vector2> innerPoints = new List<Vector2>();

        private bool needsRedraw;

        /// <summary>The big shape as points, evenly spaced and local to this object.</summary>
        public IReadOnlyList<Vector2> OuterPoints => outerPoints;

        /// <summary>The small shape as points, evenly spaced and local to this object.</summary>
        public IReadOnlyList<Vector2> InnerPoints => innerPoints;

        private void OnEnable()
        {
            Redraw();
        }

        // Runs when a value changes in the Inspector. The drawing has to wait for Update.
        private void OnValidate()
        {
            needsRedraw = true;
        }

        private void Update()
        {
            if (needsRedraw)
                Redraw();
        }

        /// <summary>Shows other shapes, for example when the player picks another type or element.</summary>
        public void Show(ShapePattern outer, ShapePattern inner, Color newColor)
        {
            outerPattern = outer;
            innerPattern = inner;
            color = newColor;
            Redraw();
        }

        private void Redraw()
        {
            needsRedraw = false;
            DrawShape(outerLine, outerPoints, outerPattern, outerSize);
            DrawShape(innerLine, innerPoints, innerPattern, innerSize);
        }

        private void DrawShape(RoundLine line, List<Vector2> points, ShapePattern pattern, float size)
        {
            // Not linked yet.
            if (line == null)
                return;

            points.Clear();
            if (pattern != null)
            {
                ShapePath path = ShapePath.Create(pattern);

                // The pattern has its own size, so change it to the size we want.
                float scale = size / pattern.radius;

                // On a closed shape the last point is the first one again, so the line ends where it started.
                for (int i = 0; i <= PointCount; i++)
                    points.Add(path.GetPoint((float)i / PointCount) * scale);
            }

            line.Draw(points, lineWidth, color);
        }
    }
}
