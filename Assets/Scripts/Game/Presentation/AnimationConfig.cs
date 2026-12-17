using DG.Tweening;
using UnityEngine;

namespace ThirtyDays.Presentation
{
    /// <summary>
    /// The timing and sizes of the UI animations, in one place. Change them in the Inspector, also while the game
    /// is playing. Effects made of particles are in <see cref="VfxConfig"/>.
    /// </summary>
    [CreateAssetMenu(menuName = "Thirty Days/Animation Config")]
    public class AnimationConfig : ScriptableObject
    {
        [Header("Buttons")]
        [Min(1f)] public float buttonHoverScale = 1.05f;
        [Range(0.5f, 1f)] public float buttonPressScale = 0.94f;
        [Min(0f)] public float buttonDuration = 0.12f;
        public Ease buttonEase = Ease.OutQuad;
        [Tooltip("Effect in the VFX config shown where a button is clicked. Empty for none.")]
        public string buttonClickEffect = "click";

        [Header("Windows and messages")]
        [Min(0f)] public float panelDuration = 0.22f;
        [Min(0f)] public float closeDuration = 0.14f;
        [Range(0.5f, 1f)] public float panelStartScale = 0.92f;
        public Ease panelEase = Ease.OutCubic;
        [Tooltip("How far a message slides up, in UI units.")]
        [Min(0f)] public float slideDistance = 40f;

        [Header("Pop-up book (going into and out of a town shop)")]
        [Tooltip("How long one thing takes to fold flat.")]
        [Min(0.05f)] public float popFoldSeconds = 0.3f;
        [Tooltip("How long one thing takes to stand up.")]
        [Min(0.05f)] public float popStandSeconds = 0.55f;
        [Tooltip("How long after the one before it each thing starts.")]
        [Min(0f)] public float popStagger = 0.05f;
        public Ease popFoldEase = Ease.InQuad;
        [Tooltip("OutBack goes a little past upright and settles, like stiff paper.")]
        public Ease popStandEase = Ease.OutBack;
        [Tooltip("How much wider a thing gets as it lies down.")]
        [Range(0f, 0.3f)] public float popWidthSqueeze = 0.06f;
        [Min(0.01f)] public float popUiFadeSeconds = 0.15f;
        [Tooltip("Effect in the VFX config played when the new place is up. Empty for none.")]
        public string popEffect = "sparkle";

        [Header("Numbers and banners")]
        [Min(0.05f)] public float countSeconds = 0.6f;
        [Tooltip("How much a number swells when it changes.")]
        [Range(0f, 1f)] public float pulseScale = 0.22f;
        public Color gainColor = new Color(0.12f, 0.52f, 0.24f, 1f);
        public Color lossColor = new Color(0.78f, 0.18f, 0.16f, 1f);
        [Tooltip("How long the day and phase ribbon stays.")]
        [Min(0.3f)] public float bannerSeconds = 1.6f;

        [Header("Lists and items")]
        [Min(0.01f)] public float rowSeconds = 0.22f;
        [Min(0f)] public float rowStagger = 0.06f;
        [Range(0.5f, 1f)] public float rowStartScale = 0.9f;
        [Tooltip("How much a count swells when it changes.")]
        [Range(0f, 1f)] public float popScale = 0.3f;
        [Min(0.05f)] public float popSeconds = 0.3f;
        [Tooltip("How long a bought or stocked item flies.")]
        [Min(0.05f)] public float flySeconds = 0.55f;
        [Tooltip("How high it arcs, in UI units.")]
        public float flyArc = 160f;
    }
}
