using System;
using System.Collections.Generic;
using UnityEngine;

namespace ThirtyDays.Presentation
{
    public enum VfxShape
    {
        Star,
        Dot
    }

    /// <summary>One burst of particles. Sizes and speeds are in UI units (the screen is 1920 × 1080).</summary>
    [Serializable]
    public class VfxEffect
    {
        [Tooltip("The name code asks for.")]
        public string id;
        [Tooltip("Which of the player's switches turns it off.")]
        public MotionKind kind = MotionKind.Particles;
        [Tooltip("Own picture. Empty uses the shape below.")]
        public Sprite sprite;
        public VfxShape shape = VfxShape.Star;
        public Color colorA = Color.white;
        [Tooltip("Each particle gets a colour between A and B.")]
        public Color colorB = Color.white;
        [Range(1, 200)] public int count = 10;
        [Tooltip("Seconds, shortest and longest.")]
        public Vector2 lifetime = new Vector2(0.3f, 0.6f);
        public Vector2 size = new Vector2(14f, 28f);
        public Vector2 speed = new Vector2(80f, 240f);
        [Tooltip("Degrees. 90 is up.")]
        public float direction = 90f;
        [Range(0f, 360f)] public float spread = 360f;
        [Tooltip("Pull downwards, per second.")]
        public float gravity = 200f;
        [Tooltip("Degrees per second, either way.")]
        public float spin = 180f;
        [Tooltip("Particles start anywhere inside this box around the point.")]
        public Vector2 area;
    }

    /// <summary>Every particle effect in the game. Add or tune effects here; code refers to them by id.</summary>
    [CreateAssetMenu(menuName = "Thirty Days/VFX Config")]
    public class VfxConfig : ScriptableObject
    {
        [Tooltip("The most particles of one picture alive at once; further ones are not made.")]
        [Min(16)] public int maxParticles = 300;
        public List<VfxEffect> effects = new List<VfxEffect>();

        public VfxEffect Find(string id) => effects.Find(effect => effect.id == id);
    }
}
