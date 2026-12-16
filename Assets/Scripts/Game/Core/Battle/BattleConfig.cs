using System.Collections.Generic;
using UnityEngine;

namespace ThirtyDays.Core
{
    /// <summary>Every number and every list of the party fight. Defaults match the web prototype.</summary>
    [CreateAssetMenu(fileName = "BattleConfig", menuName = "Thirty Days/Battle/Battle Config")]
    public class BattleConfig : ScriptableObject
    {
        [Header("Content")]
        public List<SpellDefinition> spells = new List<SpellDefinition>();
        public List<MonsterDefinition> monsters = new List<MonsterDefinition>();

        [Header("Spells: base numbers")]
        public float damage = 17f;
        public float heal = 20f;
        public float shield = 18f;
        [Tooltip("Power = ink power x (accuracyFloor + accuracyWeight x accuracy).")]
        public float accuracyFloor = 0.35f;
        public float accuracyWeight = 0.85f;

        [Header("Party")]
        [Min(1)] public int allyHp = 100;
        [Tooltip("Added for every day after day 2.")]
        public int allyHpPerDay = 3;
        [Tooltip("Pause after a spell before the next one.")]
        public float globalCooldown = 0.6f;
        [Tooltip("How soon to look again when no spell could be cast.")]
        public float retryDelay = 0.15f;
        [Tooltip("An ally with an empty scroll hits for this much.")]
        public int basicAttack = 3;
        public float basicAttackInterval = 2.2f;

        [Header("Enemies")]
        [Min(1)] public float enemyHpPerMember = 100f;
        public float enemyHpGrowth = 0.18f;
        public float enemyAttack = 14f;
        public float enemyAttackGrowth = 0.11f;
        public float enemyAttackInterval = 3f;
        [Tooltip("Attacks vary by this share up and down.")]
        [Range(0f, 0.9f)] public float attackSpread = 0.15f;
        public float bossAttackMultiplier = 1.5f;
        [Tooltip("Attack of each enemy, except a boss, when there is more than one.")]
        public float groupAttackMultiplier = 0.75f;
        [Tooltip("A boss hits everyone on every this many attacks.")]
        [Min(1)] public int bossAreaEvery = 3;
        public float bossAreaDamage = 0.8f;
        [Tooltip("After this many seconds enemies attack faster and faster, so no fight lasts for ever.")]
        public float enrageAfter = 60f;
        [Tooltip("Seconds until the attack speed has grown by another 100%.")]
        [Min(1f)] public float enrageRamp = 30f;

        [Header("Shields and effects, in seconds")]
        [Tooltip("Shields never add up to more than this share of the health.")]
        [Range(0f, 1f)] public float shieldCap = 0.7f;
        public float barrierDuration = 1f;
        public float wardDuration = 2f;
        public float wardPower = 3f;
        public float slowDuration = 5f;
        public float sunderDuration = 8f;
        public float poisonDuration = 6f;
        [Tooltip("Poison damage per second, as a share of the base damage.")]
        public float poisonShare = 0.25f;

        [Header("Screen")]
        [Tooltip("Speeds the player can switch between.")]
        public int[] speeds = { 1, 2, 3 };
        [Tooltip("Pause after the last blow, before the result.")]
        public float endDelay = 1.4f;

        [Header("Test fight (debug button)")]
        public List<PartyMember> testParty = new List<PartyMember>();
        public List<string> testMonsters = new List<string>();

        public MonsterDefinition FindMonster(string id) => monsters.Find(monster => monster != null && monster.id == id);

        public SpellDefinition FindSpell(SpellType type, int tier) =>
            spells.Find(spell => spell != null && spell.type == type && spell.tier == tier);
    }
}
