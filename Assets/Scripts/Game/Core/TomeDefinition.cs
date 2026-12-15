using UnityEngine;

namespace ThirtyDays.Core
{
    /// <summary>
    /// A book that teaches a spell: bought at a stall, then studied for some nights (the studying is a separate feature).
    /// Its ID is the key the spell system will use.
    /// </summary>
    [CreateAssetMenu(fileName = "TOME_new", menuName = "Thirty Days/Spell Tome")]
    public class TomeDefinition : ScriptableObject
    {
        [Tooltip("Stable ID that code and saves use, for example dmg_2. Never change it after release.")]
        public string id;
        [Tooltip("The spell the book teaches, as shown in the stall.")]
        public string displayName;
        [Tooltip("An emoji for the kind of spell.")]
        public string typeIcon = "📕";
        [Tooltip("AUTO, ACTIVE or AUTO+ACTIVE: whether the party casts it by itself or the player presses it.")]
        public string modeTag = "AUTO";
        [Min(1)] public int basePrice = 1;
        [Min(0)] public int requiredPeakReputation;
        [Min(0)] public int studyNights = 1;
    }
}
