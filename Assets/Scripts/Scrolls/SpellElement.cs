using ShapeDrawing;
using UnityEngine;

namespace Scrolls
{
    /// <summary>The element of a spell, for example Fire or Water. It is the small shape on the scroll.</summary>
    [CreateAssetMenu(fileName = "SpellElement", menuName = "Scriptable Objects/Spell Element")]
    public class SpellElement : ScriptableObject
    {
        [Tooltip("A short name for the save file, for example fire. The main game uses the same one, so don't change it.")]
        public string id;

        [Tooltip("The name the player sees.")]
        public string displayName;

        [Tooltip("The small shape the player has to draw.")]
        public ShapePattern pattern;

        [Tooltip("From the middle of the shape to its corners.")]
        [Min(0.1f)] public float size = 0.75f;

        [Tooltip("Moves the shape away from the middle of the paper.")]
        public Vector2 offset;

        [Tooltip("The color of the whole guide.")]
        [ColorUsage(false)] public Color guideColor = Color.gray;

        /// <summary>Goes up every time a value changes in the Inspector, so the guide knows to redraw.</summary>
        public int Version { get; private set; }

        private void OnValidate()
        {
            Version++;
        }
    }
}
