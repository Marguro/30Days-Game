using System.Collections.Generic;
using NUnit.Framework;
using ThirtyDays.Core;
using UnityEngine;
using Random = System.Random;

namespace ThirtyDays.Tests
{
    public class BattleTests
    {
        private GameConfig config;
        private BattleConfig rules;
        private readonly List<Object> made = new List<Object>();
        private RunState run;
        private GameSession session;
        private BattleSystem battle;

        [SetUp]
        public void SetUp()
        {
            config = Make<GameConfig>();
            config.startPhase = DayPhase.Delivery;
            rules = Make<BattleConfig>();
            config.battle = rules;
            // No luck in these tests: every blow does its exact damage.
            rules.attackSpread = 0f;

            Spell(SpellType.Damage, 1, SpellEffect.Damage, 3f);
            Spell(SpellType.Damage, 2, SpellEffect.DamageAll, 10f, 0.8f, SpellMode.Active);
            Spell(SpellType.Shield, 1, SpellEffect.TeamShield, 2.5f);
            Spell(SpellType.Shield, 3, SpellEffect.Ward, 6f);
            Spell(SpellType.Heal, 1, SpellEffect.Heal, 3f);
            Spell(SpellType.Heal, 2, SpellEffect.HealAll, 5f, 0.35f);
            Spell(SpellType.Debuff, 1, SpellEffect.Slow, 6f);
            Spell(SpellType.Debuff, 3, SpellEffect.Poison, 8f);

            Monster("slime", false);
            Monster("imp", false);
            Monster("kraken", true);

            run = RunState.CreateNew(config);
            session = new GameSession(run, config);
            battle = session.Battle;
        }

        [TearDown]
        public void TearDown()
        {
            foreach (Object each in made)
                Object.DestroyImmediate(each);

            made.Clear();
        }

        private T Make<T>() where T : ScriptableObject
        {
            var asset = ScriptableObject.CreateInstance<T>();
            made.Add(asset);
            return asset;
        }

        private void Spell(SpellType type, int tier, SpellEffect effect, float cooldown, float power = 1f,
            SpellMode mode = SpellMode.Auto)
        {
            var spell = Make<SpellDefinition>();
            spell.type = type;
            spell.tier = tier;
            spell.effect = effect;
            spell.cooldown = cooldown;
            spell.power = power;
            spell.mode = mode;
            rules.spells.Add(spell);
        }

        private void Monster(string id, bool boss)
        {
            var monster = Make<MonsterDefinition>();
            monster.id = id;
            monster.boss = boss;
            rules.monsters.Add(monster);
        }

        // Accuracy 0.7 with plain ink is a power of 0.945.
        private static ScrollSpell Scroll(SpellType type, int tier = 1) => new ScrollSpell
        {
            type = ScrollCodes.Of(type), element = "fire", tier = tier, accuracy = 0.7f
        };

        private static List<PartyMember> Party(params ScrollSpell[][] scrolls)
        {
            var party = new List<PartyMember>();
            foreach (ScrollSpell[] each in scrolls)
                party.Add(new PartyMember { name = "m" + party.Count, spells = new List<ScrollSpell>(each) });

            return party;
        }

        private static ScrollSpell[] Spells(params ScrollSpell[] scrolls) => scrolls;

        private bool Fight(List<PartyMember> party, bool boss = false, params string[] monsters) =>
            battle.Start(party, monsters.Length > 0 ? monsters : new[] { "slime" }, boss);

        private void Pass(float seconds)
        {
            for (int i = 0; i < Mathf.RoundToInt(seconds / 0.05f); i++)
                battle.Tick(0.05f);
        }

        // Keeps the enemies from getting in the way of what a test looks at.
        private void StopEnemies()
        {
            foreach (Enemy enemy in battle.Data.enemies)
                enemy.wait = 1000f;
        }

        [Test]
        public void HealthAndAttackFollowTheDayAndTheSizeOfTheParty()
        {
            Assert.IsTrue(Fight(Party(Spells(), Spells(), Spells()), false, "slime", "imp"));

            Assert.AreEqual(100, battle.Data.allies[0].maxHp);
            Assert.AreEqual(225, battle.Data.enemies[0].maxHp);
            Assert.AreEqual(150, battle.Data.enemies[1].maxHp);
            Assert.AreEqual(10.5f, battle.Data.enemies[0].attack, 0.001f);
        }

        [Test]
        public void ABossIsBiggerAndHitsHarder()
        {
            Fight(Party(Spells(), Spells()), true, "kraken", "slime");

            Assert.IsTrue(battle.Data.enemies[0].boss);
            Assert.AreEqual(300, battle.Data.enemies[0].maxHp);
            Assert.AreEqual(100, battle.Data.enemies[1].maxHp);
            Assert.AreEqual(21f, battle.Data.enemies[0].attack, 0.001f);
            Assert.AreEqual(10.5f, battle.Data.enemies[1].attack, 0.001f, "the helper of a boss hits like one of a group");
        }

        [Test]
        public void AutoSpellsCastByThemselvesAndWaitForTheirCooldown()
        {
            Fight(Party(Spells(Scroll(SpellType.Damage))));
            StopEnemies();
            Enemy enemy = battle.Data.enemies[0];
            int full = enemy.hp;

            Pass(0.6f);
            Assert.AreEqual(full - 16, enemy.hp);

            Pass(2.5f);
            Assert.AreEqual(full - 16, enemy.hp, "cast again before the cooldown ended");

            Pass(1f);
            Assert.AreEqual(full - 32, enemy.hp);
        }

        [Test]
        public void TwoReadySpellsAreNotCastAtTheSameMoment()
        {
            Fight(Party(Spells(Scroll(SpellType.Damage), Scroll(SpellType.Shield))));
            StopEnemies();

            Pass(0.6f);
            Assert.Less(battle.Data.enemies[0].hp, battle.Data.enemies[0].maxHp);
            Assert.AreEqual(0f, battle.Data.allies[0].shield);

            Pass(0.65f);
            Assert.Greater(battle.Data.allies[0].shield, 0f);
        }

        [Test]
        public void ActiveSpellsAreNotCastByThemselves()
        {
            Fight(Party(Spells(Scroll(SpellType.Damage, 2))));
            StopEnemies();

            Pass(20f);

            Assert.AreEqual(battle.Data.enemies[0].maxHp, battle.Data.enemies[0].hp);
        }

        [Test]
        public void TheHealerHealsWhoeverIsHurtMost()
        {
            Fight(Party(Spells(Scroll(SpellType.Heal)), Spells(), Spells()));
            StopEnemies();
            battle.Data.allies[1].hp = 80;
            battle.Data.allies[2].hp = 30;

            Pass(0.6f);

            Assert.AreEqual(49, battle.Data.allies[2].hp);
            Assert.AreEqual(80, battle.Data.allies[1].hp);
        }

        [Test]
        public void TheHealerPrefersTheChosenAllyWhileTheyAreHurt()
        {
            Fight(Party(Spells(Scroll(SpellType.Heal)), Spells(), Spells()));
            StopEnemies();
            battle.Data.allies[0].healTarget = 1;
            battle.Data.allies[1].hp = 80;
            battle.Data.allies[2].hp = 30;

            Pass(0.6f);

            Assert.AreEqual(99, battle.Data.allies[1].hp);
            Assert.AreEqual(30, battle.Data.allies[2].hp);
        }

        [Test]
        public void TheFallenCastNothing()
        {
            Fight(Party(Spells(Scroll(SpellType.Damage)), Spells(Scroll(SpellType.Heal))));
            StopEnemies();
            battle.Data.allies[0].hp = 0;

            Pass(5f);

            Assert.AreEqual(battle.Data.enemies[0].maxHp, battle.Data.enemies[0].hp);
            Assert.AreEqual(0, battle.Data.allies[0].hp, "a healing spell must not raise the fallen");
        }

        [Test]
        public void AnEmptyScrollStillHits()
        {
            Fight(Party(Spells()));
            StopEnemies();

            Pass(0.7f);

            Assert.AreEqual(battle.Data.enemies[0].maxHp - 3, battle.Data.enemies[0].hp);
        }

        [Test]
        public void EnemiesAttackAtTheirPaceAndShieldsTakeTheBlowFirst()
        {
            Fight(Party(Spells()));
            Ally ally = battle.Data.allies[0];

            Pass(1.9f);
            Assert.AreEqual(100, ally.hp);
            Pass(0.2f);
            Assert.AreEqual(86, ally.hp);

            ally.shield = 10f;
            ally.shieldTime = 100f;
            Pass(3f);
            Assert.AreEqual(82, ally.hp);
            Assert.AreEqual(0f, ally.shield, 0.001f);
        }

        [Test]
        public void ShieldsStopAtTheirCap()
        {
            Fight(Party(Spells(Scroll(SpellType.Shield, 3))));
            StopEnemies();
            Ally ally = battle.Data.allies[0];
            ally.shield = 69f;
            ally.shieldTime = 100f;

            Pass(0.6f);

            Assert.AreEqual(70f, ally.shield, 0.001f);
        }

        [Test]
        public void ABossHitsEveryoneOnEveryThirdAttack()
        {
            Fight(Party(Spells(), Spells()), true, "kraken");
            var areas = 0;
            battle.Effect += effect => areas += effect.Kind == BattleEffectKind.AreaAttack ? 1 : 0;

            Pass(5.1f);
            Assert.AreEqual(0, areas);
            int[] before = { battle.Data.allies[0].hp, battle.Data.allies[1].hp };

            Pass(3.5f);
            Assert.AreEqual(1, areas);
            Assert.Less(battle.Data.allies[0].hp, before[0]);
            Assert.Less(battle.Data.allies[1].hp, before[1]);
        }

        [Test]
        public void TheAimMovesOnWhenTheEnemyFalls()
        {
            Fight(Party(Spells(Scroll(SpellType.Damage))), false, "slime", "imp");
            StopEnemies();
            battle.Data.enemies[0].hp = 0;

            Pass(0.6f);

            Assert.AreEqual(1, battle.Data.allies[0].target);
            Assert.Less(battle.Data.enemies[1].hp, battle.Data.enemies[1].maxHp);
        }

        [Test]
        public void SlowMakesAttacksComeLater()
        {
            Fight(Party(Spells()));
            Enemy enemy = battle.Data.enemies[0];
            enemy.slowTime = 100f;
            enemy.slowPower = 0.5f;

            Pass(3.9f);
            Assert.AreEqual(100, battle.Data.allies[0].hp);
            Pass(0.2f);
            Assert.Less(battle.Data.allies[0].hp, 100);
        }

        [Test]
        public void PoisonKeepsHurting()
        {
            Fight(Party(Spells(Scroll(SpellType.Debuff, 3))));
            StopEnemies();

            Pass(7f);

            // 17 x 0.25 x 0.945 a second, for 6 seconds.
            Assert.AreEqual(battle.Data.enemies[0].maxHp - 24, battle.Data.enemies[0].hp, 1);
        }

        [Test]
        public void ALongFightGetsFaster()
        {
            Fight(Party(Spells()));
            battle.Data.elapsed = 90f;
            Enemy enemy = battle.Data.enemies[0];
            enemy.wait = 3f;

            Pass(1.6f);

            Assert.Less(battle.Data.allies[0].hp, 100);
        }

        [Test]
        public void TheFightIsWonWhenEveryEnemyHasFallen()
        {
            Fight(Party(Spells(Scroll(SpellType.Damage))));
            StopEnemies();
            battle.Data.enemies[0].hp = 1;

            Pass(0.6f);
            Assert.IsTrue(battle.Running, "the result waits a moment");
            Pass(rules.endDelay + 0.1f);

            Assert.IsTrue(battle.Data.over);
            Assert.IsTrue(battle.Data.won);
        }

        [Test]
        public void TheFightIsLostWhenThePartyHasFallen()
        {
            Fight(Party(Spells()));
            battle.Data.allies[0].hp = 1;

            Pass(4f);

            Assert.IsTrue(battle.Data.over);
            Assert.IsFalse(battle.Data.won);
        }

        [Test]
        public void ThePhaseCannotEndUntilTheFightIsClosed()
        {
            Fight(Party(Spells()));
            Assert.IsFalse(session.Days.TryCompletePhase(DayPhase.Delivery, out string reason));
            Assert.IsNotNull(reason);

            battle.Close();
            Assert.IsTrue(battle.Data.active, "a running fight can't be closed");

            battle.Data.allies[0].hp = 1;
            Pass(4f);
            battle.Close();

            Assert.IsFalse(battle.Data.active);
            Assert.IsTrue(session.Days.TryCompletePhase(DayPhase.Delivery, out _));
        }

        [Test]
        public void ASecondFightCannotStartOverTheFirst()
        {
            Assert.IsTrue(Fight(Party(Spells())));
            Assert.IsFalse(Fight(Party(Spells())));
        }

        [Test]
        public void AFightNeedsSomeoneOnBothSides()
        {
            Assert.IsFalse(Fight(new List<PartyMember>()));
            Assert.IsFalse(battle.Start(Party(Spells()), new[] { "nobody" }, false));
            Assert.IsFalse(battle.Data.active);
        }

        [Test]
        public void SpeedMakesTimePassFasterAndIsRemembered()
        {
            Fight(Party(Spells()));
            battle.CycleSpeed();
            Assert.AreEqual(2, battle.Data.speed);

            Pass(1.05f);
            Assert.AreEqual(2.1f, battle.Data.elapsed, 0.051f);

            battle.Data.allies[0].hp = 1;
            Pass(5f);
            battle.Close();
            Fight(Party(Spells()));

            Assert.AreEqual(2, battle.Data.speed);
        }

        [Test]
        public void TheFrameRateDoesNotChangeTheFight()
        {
            var results = new List<string>();
            foreach (float frame in new[] { 1f / 144f, 1f / 30f, 0.25f })
            {
                var state = RunState.CreateNew(config);
                var system = new BattleSystem(state, config, new GameSession(state, config).Days, new Random(5));
                system.Start(Party(Spells(Scroll(SpellType.Damage), Scroll(SpellType.Shield)),
                    Spells(Scroll(SpellType.Heal))), new[] { "slime", "imp" }, false);

                for (float time = 0f; time < 300f && system.Running; time += frame)
                    system.Tick(frame);

                Assert.IsTrue(state.battle.over);
                results.Add($"{state.battle.won} {state.battle.elapsed:0.0} {state.battle.allies[0].hp} {state.battle.allies[1].hp}");
            }

            Assert.AreEqual(results[0], results[1]);
            Assert.AreEqual(results[0], results[2]);
        }

        [Test]
        public void ASavedFightContinuesWhereItWas()
        {
            Fight(Party(Spells(Scroll(SpellType.Damage))), false, "slime", "imp");
            Pass(4f);

            RunState loaded = JsonUtility.FromJson<RunState>(JsonUtility.ToJson(run));
            var after = new GameSession(loaded, config);

            Assert.IsTrue(after.Battle.Running);
            Assert.AreEqual(battle.Data.enemies[0].hp, loaded.battle.enemies[0].hp);
            Assert.AreEqual(battle.Data.allies[0].hp, loaded.battle.allies[0].hp);
            Assert.AreEqual(battle.Data.allies[0].cooldowns[0], loaded.battle.allies[0].cooldowns[0], 0.001f);
            Assert.IsFalse(after.Days.TryCompletePhase(DayPhase.Delivery, out _));
        }

        [Test]
        public void ARunSavedBeforeFightsExistedHasNone()
        {
            RunState old = JsonUtility.FromJson<RunState>("{\"day\":3,\"active\":true}");

            Assert.IsNotNull(old.battle);
            Assert.IsFalse(old.battle.active);
        }
    }
}
