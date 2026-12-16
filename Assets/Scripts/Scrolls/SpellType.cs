using System.Collections.Generic;
using ShapeDrawing;
using UnityEngine;

namespace Scrolls
{
    /// <summary>What a spell does, for example Damage or Heal. It is the big shape on the scroll.</summary>
    [CreateAssetMenu(fileName = "SpellType", menuName = "Scriptable Objects/Spell Type")]
    public class SpellType : ScriptableObject
    {
        [Tooltip("A short name for the save file, for example dmg. The main game uses the same one, so don't change it.")]
        public string id;

        [Tooltip("The name the player sees.")]
        public string displayName;

        [Tooltip("The big shape the player has to draw.")]
        public ShapePattern pattern;

        [Tooltip("From the middle of the shape to its corners.")]
        [Min(0.1f)] public float size = 2.3f;

        [Tooltip("Moves the shape away from the middle of the paper.")]
        public Vector2 offset;

        [Tooltip("On for Heal: a scroll with this type can't have other types, and the other way around.")]
        public bool needsOwnScroll;

        [Tooltip("The first one is level 1. All levels use the same shape.")]
        public List<SpellLevel> levels = new List<SpellLevel>();

        /// <summary>Goes up every time a value changes in the Inspector, so the guide knows to redraw.</summary>
        public int Version { get; private set; }

        private void OnValidate()
        {
            Version++;
        }
    }
}
