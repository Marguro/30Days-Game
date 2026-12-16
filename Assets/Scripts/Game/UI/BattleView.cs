using System.Collections.Generic;
using System.Text;
using ThirtyDays.Battle;
using ThirtyDays.Core;
using ThirtyDays.Flow;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ThirtyDays.UI
{
    /// <summary>
    /// The party fight on screen: a card under every fighter, floating numbers, the speed button and the result.
    /// It reads the run's BattleState every frame and only sends requests to BattleSystem.
    /// The background and the fighters are world objects shown by BattleScene.
    /// </summary>
    public class BattleView : ScreenView
    {
        private const float FloatSeconds = 1.1f;
        private const float FloatRise = 90f;

        [SerializeField] private BattleScene scene;
        [Tooltip("The shop's UI, hidden during a fight.")]
        [SerializeField] private GameObject[] hideWhileOpen;
        [SerializeField] private BattleCardView[] allyCards;
        [SerializeField] private BattleCardView[] enemyCards;
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text logText;
        [SerializeField] private Button speedButton;
        [SerializeField] private TMP_Text speedText;
        [SerializeField] private GameObject resultBox;
        [SerializeField] private TMP_Text resultText;
        [SerializeField] private Button closeButton;
        [Tooltip("Copied for the numbers that float up.")]
        [SerializeField] private TMP_Text floatTemplate;

        private sealed class Floating
        {
            public TMP_Text text;
            public float left;
        }

        private readonly List<Floating> floating = new List<Floating>();
        private readonly StringBuilder builder = new StringBuilder();
        private BattleSystem battle;
        private BattleState shown;
        private bool shopHidden;

        private void Awake()
        {
            floatTemplate.gameObject.SetActive(false);
            speedButton.onClick.AddListener(() => game.Session?.Battle.CycleSpeed());
            closeButton.onClick.AddListener(() => game.Session?.Battle.Close());
        }

        protected override void OnDisable()
        {
            Listen(null);
            base.OnDisable();
        }

        protected override void OnRunReplaced()
        {
            shown = null;
            Listen(game.Session?.Battle);
            ClearFloating();
        }

        protected override bool IsVisible(GameState state) =>
            state == GameState.Playing && game.Session.State.battle.active;

        protected override void Draw()
        {
            BattleState data = game.Session.State.battle;
            if (data != shown)
                SetUp(data);

            speedText.text = $"×{data.speed}";
            resultBox.SetActive(data.over);
            speedButton.gameObject.SetActive(!data.over);
            if (data.over)
            {
                ClearFloating();
                resultText.text = data.won ? "🎉 ชนะ!" : "💀 ปาร์ตี้แพ้...";
            }

            Refresh();
        }

        // A new fight, or one that was just loaded.
        private void SetUp(BattleState data)
        {
            shown = data;
            ClearFloating();
            logText.text = "";
            titleText.text = data.practice ? "⚔️ ฝึกซ้อมต่อสู้" : "⚔️ ต่อสู้";

            int allies = Mathf.Min(data.allies.Count, allyCards.Length);
            int enemies = Mathf.Min(data.enemies.Count, enemyCards.Length);
            scene.Show(allies, enemies);

            for (int i = 0; i < allyCards.Length; i++)
            {
                allyCards[i].gameObject.SetActive(i < allies);
                if (i >= allies)
                    continue;

                allyCards[i].MoveTo(BattleScene.AllyPlace(i));
                Ally ally = data.allies[i];
                allyCards[i].SetName((battle.IsHealer(ally) ? "➕ " : "⚔️ ") + ally.name);
                scene.ShowAlly(i, ally.Alive);
            }

            for (int i = 0; i < enemyCards.Length; i++)
            {
                enemyCards[i].gameObject.SetActive(i < enemies);
                if (i >= enemies)
                    continue;

                enemyCards[i].MoveTo(BattleScene.EnemyPlace(i, enemies));
                MonsterDefinition monster = game.Config.battle.FindMonster(data.enemies[i].monsterId);
                enemyCards[i].SetName((data.enemies[i].boss ? "👑 " : "") + (monster != null ? monster.displayName : "?"));
                ShowEnemy(i, data.enemies[i]);
            }
        }

        private void ShowEnemy(int index, Enemy enemy)
        {
            MonsterDefinition monster = game.Config.battle.FindMonster(enemy.monsterId);
            scene.ShowEnemy(index, monster?.sprite, monster != null ? monster.face : "👾", enemy.Alive, enemy.boss);
        }

        private void Refresh()
        {
            BattleState data = shown;
            BattleConfig rules = game.Config.battle;

            for (int i = 0; i < data.allies.Count && i < allyCards.Length; i++)
            {
                Ally ally = data.allies[i];
                float ready = 1f - ally.wait / rules.globalCooldown;
                allyCards[i].SetHealth(ally.hp, ally.maxHp, ally.shield, ally.Alive ? ready : 0f);
                allyCards[i].SetDetail(Spells(ally));
            }

            for (int i = 0; i < data.enemies.Count && i < enemyCards.Length; i++)
            {
                Enemy enemy = data.enemies[i];
                float charge = 1f - enemy.wait / rules.enemyAttackInterval;
                enemyCards[i].SetHealth(enemy.hp, enemy.maxHp, 0f, enemy.Alive ? charge : 0f);
                enemyCards[i].SetDetail(Ailments(enemy));
            }
        }

        // One line a spell, with the seconds left before it is ready.
        private string Spells(Ally ally)
        {
            builder.Clear();
            if (ally.spells.Count == 0)
                builder.Append("(ม้วนเปล่า)");

            for (int i = 0; i < ally.spells.Count; i++)
            {
                SpellDefinition spell = battle.Find(ally.spells[i]);
                if (i > 0)
                    builder.Append('\n');

                builder.Append(spell.Name(ScrollCodes.ElementOf(ally.spells[i].element))).Append(' ');
                if (ally.cooldowns[i] > 0f)
                    builder.Append(Mathf.CeilToInt(ally.cooldowns[i])).Append('s');
                else
                    builder.Append('✔');
            }

            return builder.ToString();
        }

        private string Ailments(Enemy enemy)
        {
            builder.Clear();
            if (!enemy.Alive)
                return "";

            if (enemy.slowTime > 0f)
                builder.Append("ช้าลง ");
            if (enemy.sunderTime > 0f)
                builder.Append("ต้านธาตุไม่ได้ ");
            if (enemy.poisonTime > 0f)
                builder.Append("☠ พิษ");

            return builder.ToString();
        }

        private void Update()
        {
            if (content.activeSelf && shown != null)
                Refresh();

            foreach (Floating number in floating)
            {
                if (number.left <= 0f)
                    continue;

                number.left -= Time.unscaledDeltaTime;
                number.text.rectTransform.anchoredPosition += new Vector2(0f, FloatRise * Time.unscaledDeltaTime);
                if (number.left <= 0f)
                    number.text.gameObject.SetActive(false);
            }
        }

        // The shop's UI and the scene follow the window, however it was opened or closed.
        private void LateUpdate()
        {
            bool fighting = content.activeSelf;
            if (fighting == shopHidden)
                return;

            shopHidden = fighting;
            foreach (GameObject each in hideWhileOpen)
                each.SetActive(!fighting);

            if (!fighting)
            {
                shown = null;
                scene.Hide();
                ClearFloating();
            }
        }

        private void Listen(BattleSystem next)
        {
            if (battle != null)
                battle.Effect -= OnEffect;

            battle = next;
            if (battle != null)
                battle.Effect += OnEffect;
        }

        private void OnEffect(BattleEffect effect)
        {
            if (!content.activeSelf || shown == null)
                return;

            BattleCardView[] cards = effect.OnEnemy ? enemyCards : allyCards;
            if (effect.Index < 0 || effect.Index >= cards.Length)
                return;

            if (effect.OnEnemy && effect.Index < shown.enemies.Count && !shown.enemies[effect.Index].Alive)
                ShowEnemy(effect.Index, shown.enemies[effect.Index]);
            else if (!effect.OnEnemy && effect.Index < shown.allies.Count)
                scene.ShowAlly(effect.Index, shown.allies[effect.Index].Alive);

            var card = (RectTransform)cards[effect.Index].transform;
            float share = (card.anchorMin.x + card.anchorMax.x) / 2f;

            switch (effect.Kind)
            {
                case BattleEffectKind.Damage:
                    Float(share, $"-{effect.Amount}", effect.OnEnemy ? Color.white : new Color(1f, 0.45f, 0.45f));
                    scene.Bump(effect.OnEnemy, effect.Index);
                    break;
                case BattleEffectKind.Heal:
                    Float(share, $"+{effect.Amount}", new Color(0.5f, 1f, 0.55f));
                    break;
                case BattleEffectKind.Shield:
                    Float(share, $"🛡{effect.Amount}", new Color(0.65f, 0.9f, 1f));
                    break;
                case BattleEffectKind.Blocked:
                    Float(share, "กันได้!", new Color(0.65f, 0.9f, 1f));
                    break;
                case BattleEffectKind.Slow:
                    Float(share, $"ช้าลง -{effect.Amount}%", new Color(0.75f, 0.85f, 1f));
                    break;
                case BattleEffectKind.Sunder:
                    Float(share, "ลบการต้านธาตุ", new Color(1f, 0.8f, 0.5f));
                    break;
                case BattleEffectKind.Poison:
                    if (effect.Amount == 0)
                        Float(share, "☠ พิษ", new Color(0.65f, 0.88f, 0.3f));
                    break;
                case BattleEffectKind.AreaAttack:
                    logText.text = "ศัตรูใช้ท่าโจมตีหมู่!";
                    break;
            }
        }

        private void Float(float share, string value, Color color)
        {
            Floating free = floating.Find(number => number.left <= 0f);
            if (free == null)
            {
                free = new Floating { text = Instantiate(floatTemplate, floatTemplate.transform.parent) };
                floating.Add(free);
            }

            RectTransform rect = free.text.rectTransform;
            float x = share + Random.Range(-0.02f, 0.02f);
            float y = Random.Range(0.55f, 0.62f);
            rect.anchorMin = new Vector2(x - 0.07f, y);
            rect.anchorMax = new Vector2(x + 0.07f, y + 0.05f);
            rect.anchoredPosition = Vector2.zero;
            free.text.text = value;
            free.text.color = color;
            free.text.gameObject.SetActive(true);
            free.left = FloatSeconds;
        }

        private void ClearFloating()
        {
            foreach (Floating number in floating)
            {
                number.left = 0f;
                number.text.gameObject.SetActive(false);
            }
        }
    }
}
