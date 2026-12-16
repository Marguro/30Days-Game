using System.Collections.Generic;
using System.Linq;
using ThirtyDays.Battle;
using ThirtyDays.Core;
using ThirtyDays.Flow;
using ThirtyDays.Town;
using ThirtyDays.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ThirtyDays.EditorTools
{
    // The party fight: its data assets, its world objects and its UI.
    public static partial class MainSceneBuilder
    {
        private const string BattleFolder = "Assets/Data/Battle";
        private const string BattleConfigPath = BattleFolder + "/BattleConfig.asset";

        // Adds the fight to a Main scene that was built or edited by hand, without rebuilding it.
        internal static void AddBattleToOpenScene(Scene scene)
        {
            font = LoadOrCreateFont();
            Transform canvas = null;
            GameManager game = null;
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                game ??= root.GetComponentInChildren<GameManager>(true);
                Transform found = FindDeep(root.transform, "MainCanvas");
                if (found != null)
                    canvas = found;
            }

            BuildBattle(canvas, game);

            // Over the shop's windows, under the menu, the debug panel, saving and messages.
            canvas.Find("Battle").SetSiblingIndex(canvas.Find("MainMenu").GetSiblingIndex());

            var debug = canvas.Find("Debug").GetComponent<DebugPanelView>();
            AddDebugTestFight(canvas, canvas.Find("Debug/Content"), debug);
        }

        // A sixth debug button; the others move up to make room.
        private static void AddDebugTestFight(Transform canvas, Transform box, DebugPanelView view)
        {
            MakeButton(box, "testFightButton", "ทดสอบต่อสู้", 30);
            string[] names = { "addMoneyButton", "loseReputationButton", "upgradeKitchenButton", "winButton",
                "addGoodsButton", "testFightButton" };
            for (int i = 0; i < names.Length; i++)
            {
                float top = 0.98f - i * 0.162f;
                Place((RectTransform)box.Find(names[i]), new Vector2(0.05f, top - 0.148f), new Vector2(0.95f, top));
            }

            Set(view, "testFightButton", box.Find("testFightButton").GetComponent<Button>());
            SetArray(view, "closeFirst", new[] { "Shelf", "TownMap", "Stall" }
                .Select(name => (Object)canvas.Find(name + "/Content").gameObject).ToArray());
        }

        private static void BuildBattle(Transform canvas, GameManager game)
        {
            LoadOrCreateBattleConfig(game.Config);
            var (view, content) = View<BattleView>(canvas, "Battle", game);
            Set(view, "scene", BuildBattleScene(canvas.gameObject.scene));
            SetArray(view, "hideWhileOpen", ShopUi(canvas));

            // Nothing behind the fight can be clicked.
            Stretch(Box(content, "Blocker", Color.clear).rectTransform);

            TMP_Text title = Free(content, "Title", "-", 56, new Vector2(0.3f, 0.9f), new Vector2(0.7f, 0.98f));
            title.color = Panel;
            Set(view, "titleText", title);
            TMP_Text log = Free(content, "Log", "", 34, new Vector2(0.25f, 0.83f), new Vector2(0.75f, 0.89f));
            log.color = Panel;
            Set(view, "logText", log);

            Button speed = MakeButton(content, "SpeedButton", "×1", 44);
            Place((RectTransform)speed.transform, new Vector2(0.88f, 0.9f), new Vector2(0.98f, 0.97f));
            Set(view, "speedButton", speed);
            Set(view, "speedText", speed.GetComponentInChildren<TMP_Text>());

            SetArray(view, "allyCards", Enumerable.Range(0, 4)
                .Select(i => (Object)BuildBattleCard(content, "Ally" + i, BattleScene.AllyPlace(i))).ToArray());
            SetArray(view, "enemyCards", Enumerable.Range(0, 3)
                .Select(i => (Object)BuildBattleCard(content, "Enemy" + i, BattleScene.EnemyPlace(i, 3))).ToArray());

            TMP_Text number = Free(content, "FloatTemplate", "-0", 44, new Vector2(0.4f, 0.55f), new Vector2(0.54f, 0.6f));
            number.fontStyle = FontStyles.Bold;
            number.outlineColor = Color.black;
            Set(view, "floatTemplate", number);

            Image result = Box(content, "Result", Panel);
            Place(result.rectTransform, new Vector2(0.33f, 0.56f), new Vector2(0.67f, 0.82f));
            Set(view, "resultBox", result.gameObject);
            Set(view, "resultText", Text(result.transform, "Text", "-", 60, 0.45f, 0.95f));
            Button close = MakeButton(result.transform, "CloseButton", "ปิดฉากต่อสู้", 40);
            Place((RectTransform)close.transform, new Vector2(0.25f, 0.08f), new Vector2(0.75f, 0.38f));
            Set(view, "closeButton", close);
            result.gameObject.SetActive(false);
        }

        private static BattleCardView BuildBattleCard(Transform parent, string name, float share)
        {
            Image card = Box(parent, name, Bar);
            Place(card.rectTransform, new Vector2(share - 0.0525f, 0.12f), new Vector2(share + 0.0525f, 0.36f));
            var view = card.gameObject.AddComponent<BattleCardView>();

            Set(view, "nameText", Free(card.transform, "Name", "-", 26, new Vector2(0.02f, 0.82f), new Vector2(0.98f, 0.99f)));
            Set(view, "healthFill", BattleBar(card.transform, "Health", new Color32(0xd9, 0x53, 0x4f, 0xff), 0.66f, 0.8f));
            Set(view, "healthText", Free(card.transform, "HealthText", "-", 22, new Vector2(0.02f, 0.66f), new Vector2(0.98f, 0.8f)));
            Set(view, "shieldFill", BattleBar(card.transform, "Shield", new Color32(0x6f, 0xc3, 0xff, 0xff), 0.61f, 0.65f));
            Set(view, "chargeFill", BattleBar(card.transform, "Charge", Gold, 0.55f, 0.59f));
            TMP_Text detail = Free(card.transform, "Detail", "", 21, new Vector2(0.02f, 0.01f), new Vector2(0.98f, 0.53f),
                TextAlignmentOptions.Top);
            detail.enableAutoSizing = true;
            detail.fontSizeMin = 14f;
            detail.fontSizeMax = 21f;
            Set(view, "detailText", detail);
            return view;
        }

        // A dark track and the coloured part of it; the view sizes the second by its right anchor.
        private static RectTransform BattleBar(Transform parent, string name, Color color, float bottom, float top)
        {
            Image track = Box(parent, name, new Color(0f, 0f, 0f, 0.6f));
            Place(track.rectTransform, new Vector2(0.04f, bottom), new Vector2(0.96f, top));
            track.raycastTarget = false;
            Image fill = Box(track.transform, "Fill", color);
            fill.raycastTarget = false;
            Stretch(fill.rectTransform);
            return fill.rectTransform;
        }

        private static BattleScene BuildBattleScene(Scene scene)
        {
            EnsureSortingLayer(StallSortingLayer);
            Sprite plain = LoadOrCreatePlainSprite();

            GameObject[] roots = scene.GetRootGameObjects();
            Camera camera = roots.Select(root => root.GetComponentInChildren<Camera>(true)).First(found => found != null);
            Transform environment = roots.FirstOrDefault(root => root.name == "=== ENVIRONMENT ===")?.transform;

            var holder = new GameObject("Battle Scene", typeof(BattleScene));
            SceneManager.MoveGameObjectToScene(holder, scene);
            holder.transform.SetParent(environment, false);
            holder.transform.position = new Vector3(camera.transform.position.x, camera.transform.position.y, 0f);
            var parts = new GameObject("Parts");
            parts.transform.SetParent(holder.transform, false);

            float height = camera.orthographicSize * 2f;
            float width = height * 16f / 9f;
            var fighter = new Vector2(width * 0.1f, height * 0.26f);

            var view = holder.GetComponent<BattleScene>();
            Set(view, "view", camera);
            Set(view, "parts", parts);
            Set(view, "background", Part(parts.transform, "Background", plain, Vector2.zero, new Vector2(width, height), 0, 0f, true));
            Set(view, "ground", Part(parts.transform, "Ground", plain, new Vector2(0f, -height * 0.29f),
                new Vector2(width, height * 0.42f), 1, 0f, true));
            SetArray(view, "allies", Enumerable.Range(0, 4).Select(i => (Object)Part(parts.transform, "Ally" + i, plain,
                new Vector2((BattleScene.AllyPlace(i) - 0.5f) * width, 0f), fighter, 3, 22f)).ToArray());
            SetArray(view, "enemies", Enumerable.Range(0, 3).Select(i => (Object)Part(parts.transform, "Enemy" + i, plain,
                new Vector2((BattleScene.EnemyPlace(i, 3) - 0.5f) * width, 0f), fighter, 3, 22f)).ToArray());
            return view;
        }

        // Makes the spells, monsters and numbers of the prototype once. Designers' edits are never overwritten.
        internal static BattleConfig LoadOrCreateBattleConfig(GameConfig game)
        {
            var config = AssetDatabase.LoadAssetAtPath<BattleConfig>(BattleConfigPath);
            if (config == null)
            {
                EnsureFolder("Assets/Data");
                EnsureFolder(BattleFolder);
                config = ScriptableObject.CreateInstance<BattleConfig>();
                config.spells = DefaultSpells();
                config.monsters = DefaultMonsters();
                config.testParty = TestParty();
                config.testMonsters = new List<string> { "slime", "imp" };
                AssetDatabase.CreateAsset(config, BattleConfigPath);
            }

            if (game.battle == null)
            {
                game.battle = config;
                EditorUtility.SetDirty(game);
                AssetDatabase.SaveAssets();
            }

            return config;
        }

        private static List<SpellDefinition> DefaultSpells()
        {
            string[] Prefixed(string name) => new[] { "Fire " + name, "Water " + name, "Wind " + name, "Earth " + name };
            SpellDefinition Spell(SpellType type, int tier, SpellMode mode, SpellEffect effect, float cooldown,
                float power, params string[] names)
            {
                var spell = ScriptableObject.CreateInstance<SpellDefinition>();
                spell.type = type;
                spell.tier = tier;
                spell.mode = mode;
                spell.effect = effect;
                spell.cooldown = cooldown;
                spell.power = power;
                spell.names = names;
                AssetDatabase.CreateAsset(spell, $"{BattleFolder}/SPELL_{ScrollCodes.Of(type)}_{tier}.asset");
                return spell;
            }

            return new List<SpellDefinition>
            {
                Spell(SpellType.Damage, 1, SpellMode.Auto, SpellEffect.Damage, 3f, 1f, "Fire Bolt", "Water Lance", "Gust Bolt", "Stone Shard"),
                Spell(SpellType.Damage, 2, SpellMode.Active, SpellEffect.DamageAll, 10f, 0.8f, "Fireball", "Tidal Wave", "Cyclone", "Earthquake"),
                Spell(SpellType.Damage, 3, SpellMode.Active, SpellEffect.DamageAll, 20f, 1.6f, "Meteor", "Maelstrom", "Tempest", "Landslide"),
                Spell(SpellType.Shield, 1, SpellMode.Auto, SpellEffect.TeamShield, 2.5f, 1f, Prefixed("Barrier")),
                Spell(SpellType.Shield, 2, SpellMode.Active, SpellEffect.Provoke, 12f, 1f, "Provoke"),
                Spell(SpellType.Shield, 3, SpellMode.Auto, SpellEffect.Ward, 6f, 1f, Prefixed("Ward")),
                Spell(SpellType.Heal, 1, SpellMode.Auto, SpellEffect.Heal, 3f, 1f, "Cure Wounds"),
                Spell(SpellType.Heal, 2, SpellMode.Auto, SpellEffect.HealAll, 5f, 0.35f, "Mass Cure"),
                Spell(SpellType.Heal, 3, SpellMode.Active, SpellEffect.Revive, 30f, 1f, "Revivify"),
                Spell(SpellType.Debuff, 1, SpellMode.Auto, SpellEffect.Slow, 6f, 1f, "Slow"),
                Spell(SpellType.Debuff, 2, SpellMode.Auto, SpellEffect.Sunder, 14f, 1f, "Sunder"),
                Spell(SpellType.Debuff, 3, SpellMode.Auto, SpellEffect.Poison, 8f, 1f, "Poison")
            };
        }

        private static List<MonsterDefinition> DefaultMonsters()
        {
            MonsterDefinition Monster(string id, string name, Element element, string face, bool boss = false)
            {
                var monster = ScriptableObject.CreateInstance<MonsterDefinition>();
                monster.id = id;
                monster.displayName = name;
                monster.element = element;
                monster.face = face;
                monster.boss = boss;
                AssetDatabase.CreateAsset(monster, $"{BattleFolder}/MON_{id}.asset");
                return monster;
            }

            return new List<MonsterDefinition>
            {
                Monster("slime", "สไลม์", Element.Water, "🍮"),
                Monster("crab", "ปูเกราะ", Element.Water, "🦀"),
                Monster("imp", "อิมป์ถ่านแดง", Element.Fire, "👿"),
                Monster("lizard", "กิ้งก่าลาวา", Element.Fire, "🦎"),
                Monster("harpy", "ฮาร์ปีหน้าผา", Element.Wind, "🦅"),
                Monster("wisp", "ภูตพายุ", Element.Wind, "👻"),
                Monster("golem", "โกเลมหิน", Element.Earth, "🗿"),
                Monster("shroom", "เห็ดรากลึก", Element.Earth, "🍄"),
                Monster("dragon", "มังกรเพลิง", Element.Fire, "🐉", true),
                Monster("kraken", "คราเคนน้ำลึก", Element.Water, "🐙", true),
                Monster("titan", "ไททันผา", Element.Earth, "🗻", true),
                Monster("roc", "นกยักษ์วายุ", Element.Wind, "🦤", true)
            };
        }

        private static List<PartyMember> TestParty()
        {
            ScrollSpell Scroll(SpellType type, Element element, int tier = 1) => new ScrollSpell
            {
                type = ScrollCodes.Of(type), element = ScrollCodes.Of(element), tier = tier, accuracy = 0.7f
            };

            PartyMember Member(string name, params ScrollSpell[] spells) =>
                new PartyMember { name = name, spells = spells.ToList() };

            return new List<PartyMember>
            {
                Member("บอร์ก", Scroll(SpellType.Damage, Element.Fire), Scroll(SpellType.Shield, Element.Water)),
                Member("ลูน่า", Scroll(SpellType.Heal, Element.Water), Scroll(SpellType.Heal, Element.Water, 2)),
                Member("ธอร์น", Scroll(SpellType.Damage, Element.Earth), Scroll(SpellType.Debuff, Element.Wind),
                    Scroll(SpellType.Debuff, Element.Earth, 3))
            };
        }
    }
}
