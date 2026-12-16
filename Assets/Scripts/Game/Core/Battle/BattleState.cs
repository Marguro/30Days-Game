using System;
using System.Collections.Generic;

namespace ThirtyDays.Core
{
    // The fight as data. It is part of the run, so a saved game comes back in the middle of the same fight.
    // Field names are part of the save format: don't rename them.

    [Serializable]
    public class Ally
    {
        public string name;
        public int hp;
        public int maxHp;
        public float shield;
        public float shieldTime;
        /// <summary>Seconds until this ally may cast again.</summary>
        public float wait;
        /// <summary>Seconds until the next plain hit, for an empty scroll.</summary>
        public float basicWait;
        /// <summary>The enemy aimed at.</summary>
        public int target;
        /// <summary>The ally a healer was told to heal, or -1 for whoever is hurt most.</summary>
        public int healTarget = -1;
        public List<ScrollSpell> spells = new List<ScrollSpell>();
        /// <summary>Seconds left before each spell, in the order of <see cref="spells"/>.</summary>
        public List<float> cooldowns = new List<float>();

        public bool Alive => hp > 0;
    }

    [Serializable]
    public class Enemy
    {
        public string monsterId;
        public bool boss;
        public int hp;
        public int maxHp;
        public float attack;
        /// <summary>Seconds until the next attack.</summary>
        public float wait;
        public int attacks;
        public float slowTime;
        public float slowPower;
        public float sunderTime;
        public float poisonTime;
        public float poisonPerSecond;
        /// <summary>Poison damage not yet taken, smaller than one point.</summary>
        public float poisonBank;

        public bool Alive => hp > 0;
    }

    [Serializable]
    public class BattleState
    {
        /// <summary>A fight is on the screen, running or waiting for its result to be read.</summary>
        public bool active;
        public bool over;
        public bool won;
        /// <summary>Started by the debug button: it pays and costs nothing.</summary>
        public bool practice;
        public float elapsed;
        /// <summary>Seconds left between the last blow and the result.</summary>
        public float endWait;
        public int speed = 1;
        public List<Ally> allies = new List<Ally>();
        public List<Enemy> enemies = new List<Enemy>();
    }
}
