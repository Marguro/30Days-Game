using UnityEngine;

namespace ThirtyDays.Core
{
    /// <summary>An ink for writing scrolls, sold by one vendor. It unlocks by reputation and, for the best, closeness.</summary>
    [CreateAssetMenu(fileName = "INK_new", menuName = "Thirty Days/Ink")]
    public class InkDefinition : ScriptableObject
    {
        [Tooltip("Stable ID that code and saves use. Never change it after release.")]
        public string id;
        public string displayName;
        [Tooltip("How much stronger scrolls written with it are. 1 = normal.")]
        public float power = 1f;
        [Min(1)] public int basePrice = 1;
        [Tooltip("Shown as a dot in front of the name.")]
        public Color color = Color.black;
        [Tooltip("The highest reputation the player has ever had must reach this (it never goes down).")]
        [Min(0)] public int requiredPeakReputation;
        [Tooltip("Closeness with the vendor that sells it. 0 = no need.")]
        [Min(0)] public int requiredCloseness;
    }
}
