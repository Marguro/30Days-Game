using System.Collections.Generic;
using ShapeDrawing;
using UnityEngine;

namespace Scrolls
{
    /// <summary>
    /// The light shapes on the paper that the player draws over. There are two:
    /// the big one is the type of the spell, and the small one is its element.
    /// The shape, size, place and color come from the SpellType and SpellElement assets.
    /// It also runs outside Play mode, so you can see the guide in the Scene view.
    /// </summary>
    [ExecuteAlways]
    public class ScrollGuide : MonoBehaviour
    {
        // The same as the points in a ShapePath, so every corner stays sharp.
        private const int PointCount = 240;

        [Header("Spell")]
        [Tooltip("Only to look at it before you press Play. In Play mode the Spell object picks it.")]
        [SerializeField] private SpellType type;
        [Tooltip("Only to look at it before you press Play. In Play mode the Spell object picks it.")]
        [SerializeField] private SpellElement element;

        [Header("Look")]
        [SerializeField, Min(0.01f)] private float lineWidth = 0.28f;

        [Header("Parts of the prefab")]
        [SerializeField] private RoundLine outerLine;
        [SerializeField] private RoundLine innerLine;

        private readonly List<Vector2> outerPoints = new List<Vector2>();
        private readonly List<Vector2> innerPoints = new List<Vector2>();

        private bool needsRedraw;
        private int usedVersion;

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
            if (needsRedraw || usedVersion != GetVersion())
                Redraw();
        }

        /// <summary>Shows another spell.</summary>
        public void Show(SpellType newType, SpellElement newElement)
        {
            type = newType;
            element = newElement;
            Redraw();
        }

        private void Redraw()
        {
            // Not linked yet.
            if (type == null || element == null || outerLine == null || innerLine == null)
                return;

            needsRedraw = false;
            usedVersion = GetVersion();

            SetPoints(outerPoints, type.pattern, type.size, type.offset);
            SetPoints(innerPoints, element.pattern, element.size, element.offset);
            outerLine.Draw(outerPoints, lineWidth, element.guideColor);
            innerLine.Draw(innerPoints, lineWidth, element.guideColor);
        }

        private static void SetPoints(List<Vector2> points, ShapePattern pattern, float size, Vector2 offset)
        {
            points.Clear();
            if (pattern == null)
                return;

            ShapePath path = ShapePath.Create(pattern);

            // The pattern has its own size for the Melding Pot, so change it to the size we want.
            float scale = size / pattern.radius;

            // On a closed shape the last point is the first one again, so the line ends where it started.
            for (int i = 0; i <= PointCount; i++)
                points.Add(path.GetPoint((float)i / PointCount) * scale + offset);
        }

        // Goes up when the type or the element is changed in the Inspector.
        private int GetVersion()
        {
            return type == null || element == null ? 0 : type.Version + element.Version;
        }
    }
}
