using System;
using System.Collections.Generic;
using UnityEngine;
using Random = System.Random;

namespace ThirtyDays.Core
{
    public enum BattleEffectKind
    {
        Damage,
        Heal,
        Shield,
        Blocked,
        Slow,
        Sunder,
        Poison,
        AreaAttack
    }

    /// <summary>Something that just happened to one fighter, for the screen to show.</summary>
    public readonly struct BattleEffect
    {
        public BattleEffect(BattleEffectKind kind, bool onEnemy, int index, int amount = 0)
        {
            Kind = kind;
            OnEnemy = onEnemy;
            Index = index;
            Amount = amount;
        }

        public BattleEffectKind Kind { get; }
        public bool OnEnemy { get; }
        public int Index { get; }
        public int Amount { get; }
    }

    /// <summary>
    /// The rules of the party fight. It works on the run's BattleState and knows nothing about the screen.
    /// The game calls <see cref="Tick"/> every frame.
    /// </summary>
    public class BattleSystem
    {
        /// <summary>The fight's time moves in steps of this size, so the frame rate never changes who wins.</summary>
        private const float Step = 0.05f;

        private readonly RunState state;
        private readonly GameConfig config;
        private readonly Random random;
        /// <summary>Time that has passed but doesn't make a whole step yet.</summary>
        private float pending;

        public BattleSystem(RunState state, GameConfig config, DayCycle days, Random random)
        {
            this.state = state;
            this.config = config;
            this.random = random;
            days.AddBlocker(() => Data.active ? "ต้องสู้ให้จบก่อน" : null);
        }

        /// <summary>A fight started, ended or was closed. Not raised for every blow.</summary>
        public event Action Changed;
        /// <summary>A blow, a heal or another effect.</summary>
        public event Action<BattleEffect> Effect;

        public BattleState Data => state.battle;
        private BattleConfig Rules => config.battle;

        /// <summary>A fight that is still being fought.</summary>
        public bool Running => Data.active && !Data.over;

        /// <summary>Starts a fight. False if one is on, or there is nobody to fight with or against.</summary>
        public bool Start(IReadOnlyList<PartyMember> party, IReadOnlyList<string> monsterIds, bool boss,
            float healthMultiplier = 1f, bool practice = false)
        {
            if (!state.active || Data.active || Rules == null || party == null || party.Count == 0)
                return false;

            var monsters = new List<MonsterDefinition>();
            foreach (string id in monsterIds)
            {
                MonsterDefinition monster = Rules.FindMonster(id);
                if (monster != null)
                    monsters.Add(monster);
            }

            if (monsters.Count == 0)
                return false;

            var battle = new BattleState { active = true, practice = practice, speed = Mathf.Max(1, Data.speed) };
            // Day 2 is the first day with a fight.
            int growth = Mathf.Max(0, state.day - 2);

            for (int i = 0; i < party.Count; i++)
                battle.allies.Add(MakeAlly(party[i], i, growth));

            float totalHealth = Rules.enemyHpPerMember * party.Count * (1f + Rules.enemyHpGrowth * growth) * healthMultiplier;
            float attack = Rules.enemyAttack * (1f + Rules.enemyAttackGrowth * growth);
            float weights = 0f;
            for (int i = 0; i < monsters.Count; i++)
                weights += Weight(i, boss);

            float share = boss ? 1.6f : weights / (1f + 0.25f * (monsters.Count - 1));

            for (int i = 0; i < monsters.Count; i++)
            {
                bool isBoss = boss && i == 0;
                int health = Round(totalHealth * Weight(i, boss) / share);
                float group = monsters.Count > 1 ? Rules.groupAttackMultiplier : 1f;
                battle.enemies.Add(new Enemy
                {
                    monsterId = monsters[i].id,
                    boss = isBoss,
                    hp = health,
                    maxHp = health,
                    attack = attack * (isBoss ? Rules.bossAttackMultiplier : group),
                    wait = 2f + i * 0.8f
                });
            }

            state.battle = battle;
            pending = 0f;
            Changed?.Invoke();
            return true;
        }

        private static float Weight(int index, bool boss) => index > 0 ? 0.8f : boss ? 2.4f : 1.2f;

        private Ally MakeAlly(PartyMember member, int index, int growth)
        {
            int health = Rules.allyHp + Rules.allyHpPerDay * growth;
            var ally = new Ally
            {
                name = member.name,
                hp = health,
                maxHp = health,
                wait = 0.3f + index * 0.3f,
                basicWait = 0.6f + index * 0.4f
            };

            foreach (ScrollSpell scroll in member.spells)
            {
                SpellDefinition spell = Find(scroll);
                if (spell == null)
                    continue;

                ally.spells.Add(scroll);
                ally.cooldowns.Add(spell.mode == SpellMode.Active ? spell.cooldown * 0.4f : 0.4f + index * 0.4f);
            }

            return ally;
        }

        public SpellDefinition Find(ScrollSpell scroll) =>
            ScrollCodes.TryType(scroll.type, out SpellType type) ? Rules.FindSpell(type, scroll.tier) : null;

        /// <summary>How strong a scroll is: better ink and a more accurate drawing make it stronger.</summary>
        public float Power(ScrollSpell scroll)
        {
            float ink = config.inks.Count == 0 ? 1f : config.inks[Mathf.Clamp(scroll.ink, 0, config.inks.Count - 1)].power;
            return ink * (Rules.accuracyFloor + Rules.accuracyWeight * scroll.accuracy);
        }

        public bool IsHealer(Ally ally)
        {
            foreach (ScrollSpell scroll in ally.spells)
                if (scroll.type == ScrollCodes.Of(SpellType.Heal))
                    return true;

            return false;
        }

        /// <summary>Switches to the next fight speed.</summary>
        public void CycleSpeed()
        {
            if (!Data.active)
                return;

            int index = Array.IndexOf(Rules.speeds, Data.speed);
            Data.speed = Rules.speeds[(index + 1) % Rules.speeds.Length];
            Changed?.Invoke();
        }

        /// <summary>Leaves a finished fight.</summary>
        public void Close()
        {
            if (!Data.active || !Data.over)
                return;

            state.battle = new BattleState { speed = Data.speed };
            Changed?.Invoke();
        }

        /// <summary>Lets <paramref name="seconds"/> of real time pass.</summary>
        public void Tick(float seconds)
        {
            if (!Running || Rules == null)
                return;

            pending += seconds * Mathf.Max(1, Data.speed);
            // The small allowance keeps rounding from costing a step.
            while (pending >= Step - 0.0001f && Running)
            {
                Advance(Step);
                pending -= Step;
            }
        }

        private void Advance(float dt)
        {
            BattleState battle = Data;

            // The last blow has landed: wait a moment, then show the result.
            if (battle.endWait > 0f)
            {
                battle.endWait -= dt;
                if (battle.endWait <= 0f)
                {
                    battle.over = true;
                    Changed?.Invoke();
                }

                return;
            }

            battle.elapsed += dt;

            for (int i = 0; i < battle.allies.Count; i++)
                AdvanceAlly(i, dt);

            float enrage = 1f + Mathf.Max(0f, battle.elapsed - Rules.enrageAfter) / Rules.enrageRamp;
            for (int i = 0; i < battle.enemies.Count; i++)
                AdvanceEnemy(i, dt, enrage);

            bool won = battle.enemies.TrueForAll(enemy => !enemy.Alive);
            bool lost = battle.allies.TrueForAll(ally => !ally.Alive);
            if (won || lost)
            {
                battle.won = won;
                battle.endWait = Mathf.Max(Step, Rules.endDelay);
            }
        }

        private void AdvanceAlly(int index, float dt)
        {
            Ally ally = Data.allies[index];
            if (!ally.Alive)
                return;

            if (ally.shieldTime > 0f && (ally.shieldTime -= dt) <= 0f)
                ally.shield = 0f;

            for (int i = 0; i < ally.cooldowns.Count; i++)
                ally.cooldowns[i] = Mathf.Max(0f, ally.cooldowns[i] - dt);

            // Move on when the enemy aimed at has fallen.
            if (ally.target < 0 || ally.target >= Data.enemies.Count || !Data.enemies[ally.target].Alive)
                ally.target = Mathf.Max(0, Data.enemies.FindIndex(enemy => enemy.Alive));

            if ((ally.wait -= dt) <= 0f)
                ally.wait = TryAutoCast(index) ? Rules.globalCooldown : Rules.retryDelay;

            // An empty scroll still leaves a sword arm.
            if (ally.spells.Count == 0 && (ally.basicWait -= dt) <= 0f)
            {
                ally.basicWait = Rules.basicAttackInterval;
                if (Data.enemies[ally.target].Alive)
                    Hit(ally.target, Rules.basicAttack);
            }
        }

        // The first auto spell that is ready and has something to do, in the order written on the scroll.
        private bool TryAutoCast(int index)
        {
            Ally ally = Data.allies[index];
            for (int i = 0; i < ally.spells.Count; i++)
            {
                SpellDefinition spell = Find(ally.spells[i]);
                if (spell.mode != SpellMode.Auto || ally.cooldowns[i] > 0f || !TryCast(ally, spell, ally.spells[i]))
                    continue;

                ally.cooldowns[i] = spell.cooldown;
                return true;
            }

            return false;
        }

        // Does nothing and returns false when the spell would be wasted.
        private bool TryCast(Ally caster, SpellDefinition spell, ScrollSpell scroll)
        {
            float power = Power(scroll);
            Enemy foe = Data.enemies[caster.target];

            switch (spell.effect)
            {
                case SpellEffect.Damage:
                    if (!foe.Alive)
                        return false;

                    Hit(caster.target, Rules.damage * power * spell.power);
                    return true;

                case SpellEffect.TeamShield:
                    int amount = Round(Rules.shield * power * spell.power);
                    for (int i = 0; i < Data.allies.Count; i++)
                        AddShield(i, amount, Rules.barrierDuration);

                    return true;

                case SpellEffect.Ward:
                    int weakest = MostHurt(onlyHurt: false);
                    if (weakest < 0)
                        return false;

                    AddShield(weakest, Round(Rules.shield * power * Rules.wardPower), Rules.wardDuration);
                    return true;

                case SpellEffect.Heal:
                    int target = HealTarget(caster);
                    if (target < 0)
                        return false;

                    Heal(target, Round(Rules.heal * power * spell.power));
                    return true;

                case SpellEffect.HealAll:
                    int healed = Round(Rules.heal * power * spell.power);
                    bool anyone = false;
                    for (int i = 0; i < Data.allies.Count; i++)
                    {
                        Ally ally = Data.allies[i];
                        if (!ally.Alive || ally.hp >= ally.maxHp)
                            continue;

                        Heal(i, healed);
                        anyone = true;
                    }

                    return anyone;

                // Debuffs are cast again only when they are about to run out.
                case SpellEffect.Slow:
                    if (!foe.Alive || foe.slowTime > 1f)
                        return false;

                    foe.slowTime = Rules.slowDuration;
                    foe.slowPower = Mathf.Clamp(0.25f + 0.15f * power, 0.25f, 0.6f);
                    Raise(BattleEffectKind.Slow, true, caster.target, Round(foe.slowPower * 100f));
                    return true;

                case SpellEffect.Sunder:
                    if (!foe.Alive || foe.sunderTime > 1f)
                        return false;

                    foe.sunderTime = Rules.sunderDuration;
                    Raise(BattleEffectKind.Sunder, true, caster.target);
                    return true;

                case SpellEffect.Poison:
                    if (!foe.Alive || foe.poisonTime > 1f)
                        return false;

                    foe.poisonTime = Rules.poisonDuration;
                    foe.poisonPerSecond = Rules.damage * Rules.poisonShare * power;
                    Raise(BattleEffectKind.Poison, true, caster.target);
                    return true;

                // Spells for every enemy, taunting and reviving are pressed by the player: KAN-65.
                default:
                    return false;
            }
        }

        /// <summary>The living ally with the smallest share of health left, or -1.</summary>
        private int MostHurt(bool onlyHurt)
        {
            int found = -1;
            float least = float.MaxValue;
            for (int i = 0; i < Data.allies.Count; i++)
            {
                Ally ally = Data.allies[i];
                if (!ally.Alive || (onlyHurt && ally.hp >= ally.maxHp))
                    continue;

                float share = (float)ally.hp / ally.maxHp;
                if (share < least)
                {
                    least = share;
                    found = i;
                }
            }

            return found;
        }

        // The chosen ally while they are hurt, otherwise whoever is hurt most.
        private int HealTarget(Ally healer)
        {
            if (healer.healTarget >= 0 && healer.healTarget < Data.allies.Count)
            {
                Ally chosen = Data.allies[healer.healTarget];
                if (chosen.Alive && chosen.hp < chosen.maxHp)
                    return healer.healTarget;
            }

            return MostHurt(onlyHurt: true);
        }

        private void Hit(int index, float damage)
        {
            Enemy enemy = Data.enemies[index];
            int amount = Mathf.Max(1, Round(damage));
            enemy.hp = Mathf.Max(0, enemy.hp - amount);
            Raise(BattleEffectKind.Damage, true, index, amount);
        }

        private void Heal(int index, int amount)
        {
            Ally ally = Data.allies[index];
            ally.hp = Mathf.Min(ally.maxHp, ally.hp + amount);
            Raise(BattleEffectKind.Heal, false, index, amount);
        }

        private void AddShield(int index, int amount, float duration)
        {
            Ally ally = Data.allies[index];
            if (!ally.Alive)
                return;

            ally.shield = Mathf.Min(ally.maxHp * Rules.shieldCap, ally.shield + amount);
            ally.shieldTime = Mathf.Max(ally.shieldTime, duration);
            Raise(BattleEffectKind.Shield, false, index, amount);
        }

        private void AdvanceEnemy(int index, float dt, float enrage)
        {
            Enemy enemy = Data.enemies[index];
            if (!enemy.Alive)
                return;

            if (enemy.slowTime > 0f)
                enemy.slowTime -= dt;
            if (enemy.sunderTime > 0f)
                enemy.sunderTime -= dt;

            if (enemy.poisonTime > 0f)
            {
                enemy.poisonTime -= dt;
                enemy.poisonBank += enemy.poisonPerSecond * dt;
                int amount = Mathf.FloorToInt(enemy.poisonBank);
                if (amount > 0)
                {
                    enemy.poisonBank -= amount;
                    enemy.hp = Mathf.Max(0, enemy.hp - amount);
                    Raise(BattleEffectKind.Poison, true, index, amount);
                }
            }

            if (!enemy.Alive)
                return;

            float speed = enrage * (enemy.slowTime > 0f ? 1f - enemy.slowPower : 1f);
            if ((enemy.wait -= dt * speed) <= 0f)
            {
                enemy.wait = Rules.enemyAttackInterval;
                Attack(index);
            }
        }

        private void Attack(int index)
        {
            Enemy enemy = Data.enemies[index];
            enemy.attacks++;

            var alive = new List<int>();
            for (int i = 0; i < Data.allies.Count; i++)
                if (Data.allies[i].Alive)
                    alive.Add(i);

            if (alive.Count == 0)
                return;

            bool area = enemy.boss && enemy.attacks % Rules.bossAreaEvery == 0;
            float spread = 1f - Rules.attackSpread + (float)random.NextDouble() * Rules.attackSpread * 2f;
            float damage = enemy.attack * (area ? Rules.bossAreaDamage : 1f) * spread;

            if (area)
            {
                Raise(BattleEffectKind.AreaAttack, true, index);
                foreach (int target in alive)
                    Strike(target, Round(damage));
            }
            else
            {
                Strike(alive[random.Next(alive.Count)], Round(damage));
            }
        }

        // Shields take the blow first.
        private void Strike(int index, int damage)
        {
            Ally ally = Data.allies[index];
            float blocked = Mathf.Min(damage, ally.shield);
            ally.shield -= blocked;
            int amount = Round(damage - blocked);
            ally.hp = Mathf.Max(0, ally.hp - amount);
            Raise(amount > 0 ? BattleEffectKind.Damage : BattleEffectKind.Blocked, false, index, amount);
        }

        private void Raise(BattleEffectKind kind, bool onEnemy, int index, int amount = 0) =>
            Effect?.Invoke(new BattleEffect(kind, onEnemy, index, amount));

        private static int Round(float value) => Mathf.RoundToInt(value);
    }
}
