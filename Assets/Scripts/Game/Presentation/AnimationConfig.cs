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
    }
}
