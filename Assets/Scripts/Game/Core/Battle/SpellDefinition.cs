using UnityEngine;

namespace ThirtyDays.Core
{
    public enum Element
    {
        Fire,
        Water,
        Wind,
        Earth
    }

    public enum SpellType
    {
        Damage,
        Shield,
        Heal,
        Debuff
    }

    /// <summary>Auto spells are cast by the party by themselves. Active ones wait for the player.</summary>
    public enum SpellMode
    {
        Auto,
        Active
    }

    /// <summary>What a spell does. BattleSystem holds the rule of each.</summary>
    public enum SpellEffect
    {
        Damage,
        DamageAll,
        TeamShield,
        Provoke,
        Ward,
        Heal,
        HealAll,
        Revive,
        Slow,
        Sunder,
        Poison
    }

    /// <summary>
    /// One spell of the catalogue: a type and a tier. The element comes from the scroll it is written on.
    /// </summary>
    [CreateAssetMenu(fileName = "SPELL_new", menuName = "Thirty Days/Battle/Spell")]
    public class SpellDefinition : ScriptableObject
    {
        public SpellType type;
        [Range(1, 3)] public int tier = 1;
        public SpellMode mode;
        public SpellEffect effect;
        [Min(0.1f)] public float cooldown = 3f;
        [Tooltip("Multiplies the base number of its type (damage, heal or shield).")]
        [Min(0f)] public float power = 1f;
        [Tooltip("One name, or four: fire, water, wind, earth.")]
        public string[] names = { "-" };

        public string Name(Element element) => names.Length == 4 ? names[(int)element] : names[0];
    }
}
