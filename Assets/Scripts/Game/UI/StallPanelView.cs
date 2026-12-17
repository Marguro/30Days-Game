using System;
using System.Collections.Generic;
using ThirtyDays.Core;
using ThirtyDays.Flow;
using ThirtyDays.Presentation;
using ThirtyDays.Town;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ThirtyDays.UI
{
    /// <summary>
    /// The UI of one stall: what the vendor says, the closeness hearts, and what is for sale. The vendor and their
    /// surroundings are world objects, shown by StallScene. The shop's own UI is hidden while a stall is open.
    /// It shows the run and asks TownSystem to talk and to sell; TownSystem decides. The vendor's words come from
    /// the VendorDefinition. A vendor with inks and tomes gets a tab for each kind of goods.
    /// The town map opens it and handles Esc.
    /// </summary>
    public class StallPanelView : ScreenView
    {
        private enum Goods
        {
            Ingredients,
            Inks,
            Tomes
        }

        private const float CharactersPerSecond = 38f;

        [SerializeField] private StallScene scene;
        [Tooltip("The shop's UI, hidden while a stall is open.")]
        [SerializeField] private GameObject[] hideWhileOpen;
        [SerializeField] private TMP_Text moodText;
        [SerializeField] private TMP_Text speechText;
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private TMP_Text heartsText;
        [SerializeField] private TMP_Text closenessText;
        [SerializeField] private TMP_Text coinText;
        [SerializeField] private Button talkButton;
        [SerializeField] private TMP_Text talkButtonText;
        [SerializeField] private Button backButton;
        [SerializeField] private Button[] tabButtons;
        [SerializeField] private Transform rowArea;
        [SerializeField] private StallRowView rowTemplate;
        [SerializeField] private PopUpBook book;
        [SerializeField] private ValuePulse coinPulse;
        [SerializeField] private RowEntrance entrance;
        [SerializeField] private ItemFlyer flyer;
        [Tooltip("Where bought things fly to.")]
        [SerializeField] private RectTransform bag;

        private readonly List<StallRowView> rows = new List<StallRowView>();
        private readonly System.Random random = new System.Random();
        private VendorDefinition vendor;
        private Goods goods;
        private float typed;
        // New goods are on the list: the rows come in, and nothing in them counts as a change.
        private bool entering;

        public bool IsOpen => vendor != null;

        /// <summary>The player came into the stall.</summary>
        public event Action Opened;

        /// <summary>The player left the stall.</summary>
        public event Action Closed;

        private void Awake()
        {
            rowTemplate.gameObject.SetActive(false);

            // Enough rows for the vendor with the most goods of one kind.
            int most = 0;
            foreach (VendorDefinition each in game.Config.vendors)
                most = Math.Max(most, Math.Max(each.ingredients.Count, Math.Max(each.inks.Count, each.tomes.Count)));

            for (int i = 0; i < most; i++)
            {
                StallRowView row = Instantiate(rowTemplate, rowArea);
                int index = i;
                row.Pressed += button => Buy(index, button);
                rows.Add(row);
            }

            talkButton.onClick.AddListener(Talk);
            backButton.onClick.AddListener(() => book.LeaveStall(Close));
            for (int i = 0; i < tabButtons.Length; i++)
            {
                Goods kind = (Goods)i;
                tabButtons[i].onClick.AddListener(() => ShowGoods(kind));
            }
        }

        private void Update()
        {
            if (!IsOpen)
                return;

            if (game.State != GameState.Playing)
            {
                Leave();
                return;
            }

            // The vendor "types" what they say.
            typed += Time.unscaledDeltaTime * CharactersPerSecond;
            speechText.maxVisibleCharacters = Mathf.Max(0, (int)typed);
        }

        protected override bool IsVisible(GameState state) => state == GameState.Playing && IsOpen;

        protected override void OnRunReplaced()
        {
            if (IsOpen)
                Leave();
        }

        public void Open(VendorDefinition stall)
        {
            vendor = stall;
            coinPulse.Forget();
            entering = true;
            goods = FirstGoods(stall);
            int closeness = game.Session.Town.Affinity(stall.id);
            Say(stall.Greeting(game.Config.AffinityTier(closeness), random), Mood(closeness));
            ShowShopUi(false);
            Redraw();
            Opened?.Invoke();
        }

        public void Close()
        {
            Leave();
            Redraw();
            Closed?.Invoke();
        }

        private void Leave()
        {
            vendor = null;
            scene.Hide();
            ShowShopUi(true);
        }

        private void ShowShopUi(bool show)
        {
            foreach (GameObject each in hideWhileOpen)
                each.SetActive(show);
        }

        protected override void Draw()
        {
            TownSystem town = game.Session.Town;
            GameConfig config = game.Config;
            int closeness = town.Affinity(vendor.id);

            scene.Show(vendor);
            nameText.text = vendor.npcName;
            coinPulse.Show(game.Session.Economy.Money, value => $"💰 {value}");

            heartsText.text = Hearts(closeness, config.maxAffinity);
            closenessText.text = $"ความสนิท {closeness}/{config.maxAffinity} · ส่วนลด {town.DiscountPercent(vendor.id)}%";
            talkButton.interactable = !town.HasTalkedToday(vendor.id);
            talkButtonText.text = town.HasTalkedToday(vendor.id) ? "💬 วันนี้คุยแล้ว" : "💬 ชวนคุย (+❤ วันละครั้ง)";

            DrawTabs();
            DrawRows();
            if (entering)
            {
                entering = false;
                // Coming through the pop-up book, the rows wait until the shop has stood up.
                entrance.Play(() => book.IsTurning);
            }
        }

        private void DrawTabs()
        {
            // A tab only shows when the vendor sells more than one kind of goods.
            bool several = KindsOf(vendor).Count > 1;
            for (int i = 0; i < tabButtons.Length; i++)
                tabButtons[i].gameObject.SetActive(several && Sells(vendor, (Goods)i));
        }

        private void DrawRows()
        {
            TownSystem town = game.Session.Town;
            var items = new List<StallRow>();

            switch (goods)
            {
                case Goods.Ingredients:
                    foreach (IngredientDefinition item in vendor.ingredients)
                    {
                        int price = town.Price(vendor.id, item.basePrice);
                        items.Add(new StallRow
                        {
                            icon = item.icon, sprite = item.iconSprite, name = item.displayName,
                            detail = $"มี {town.Count(item)}",
                            firstButton = $"ซื้อ 💰{price}", secondButton = $"ซื้อ 5 💰{price * 5}"
                        });
                    }
                    break;

                case Goods.Inks:
                    foreach (InkDefinition ink in vendor.inks)
                    {
                        bool open = town.IsUnlocked(ink, vendor.id);
                        items.Add(new StallRow
                        {
                            icon = open ? "🖋️" : "🔒",
                            name = $"<color=#{ColorUtility.ToHtmlStringRGB(ink.color)}>●</color> {ink.displayName}",
                            detail = open ? $"พลัง ×{ink.power} · มี {town.Count(ink)}" : InkRequirement(ink, town),
                            firstButton = open ? $"ซื้อ 💰{town.Price(vendor.id, ink.basePrice)}" : null
                        });
                    }
                    break;

                case Goods.Tomes:
                    foreach (TomeDefinition tome in vendor.tomes)
                    {
                        TomeState state = town.StateOf(tome);
                        items.Add(new StallRow
                        {
                            icon = "📕",
                            name = $"{tome.typeIcon} {tome.displayName} <size=60%>{tome.modeTag}</size>",
                            detail = $"{TomeNote(tome, state)} · เรียน {tome.studyNights} คืน",
                            firstButton = state == TomeState.ForSale ? $"ซื้อ 💰{town.Price(vendor.id, tome.basePrice)}" : null
                        });
                    }
                    break;
            }

            for (int i = 0; i < rows.Count; i++)
            {
                rows[i].gameObject.SetActive(i < items.Count);
                if (i < items.Count)
                    rows[i].Show(items[i], quiet: entering);
            }
        }

        private string InkRequirement(InkDefinition ink, TownSystem town)
        {
            string text = $"🔒 ชื่อเสียงถึง {ink.requiredPeakReputation}";
            if (ink.requiredCloseness > 0)
                text += $" · ❤ {town.Affinity(vendor.id)}/{ink.requiredCloseness}";

            return text;
        }

        private string TomeNote(TomeDefinition tome, TomeState state)
        {
            switch (state)
            {
                case TomeState.Learned: return "เรียนแล้ว";
                case TomeState.Studying: return "กำลังเรียน";
                case TomeState.Owned: return "มีตำราแล้ว · ยังไม่ได้เรียน";
                case TomeState.ForSale: return "ซื้อตำราได้";
                default: return $"🔒 ชื่อเสียงถึง {tome.requiredPeakReputation}";
            }
        }

        private void ShowGoods(Goods kind)
        {
            goods = kind;
            entering = true;
            Redraw();
        }

        private void Talk()
        {
            TownSystem town = game.Session.Town;
            if (town.TryTalk(vendor.id, out string message))
                Say(vendor.SmallTalk(random), "😊");
            else
                game.Show(message);
        }

        // Button 0 buys one, button 1 buys five (ingredients only).
        private void Buy(int row, int button)
        {
            TownSystem town = game.Session.Town;
            PurchaseResult result;
            switch (goods)
            {
                case Goods.Ingredients:
                    result = town.TryBuy(vendor, vendor.ingredients[row], button == 0 ? 1 : 5);
                    break;
                case Goods.Inks:
                    result = town.TryBuy(vendor, vendor.inks[row]);
                    break;
                default:
                    result = town.TryBuy(vendor, vendor.tomes[row]);
                    break;
            }

            switch (result.outcome)
            {
                case PurchaseOutcome.Bought:
                    flyer.Fly(rows[row].Icon, rows[row].Icon.rectTransform, bag);
                    Say(result.closenessRose ? Pick(game.Config.closerLines) : vendor.Thanks(random), result.closenessRose ? "😍" : "😊");
                    game.Show($"ซื้อแล้ว -{result.spent} บาท");
                    break;
                case PurchaseOutcome.NotEnoughMoney:
                    Say(vendor.notEnoughMoney, "😅");
                    game.Show(result.message);
                    break;
                default:
                    game.Show(result.message);
                    break;
            }
        }

        private void Say(string line, string mood)
        {
            speechText.text = line;
            speechText.maxVisibleCharacters = 0;
            moodText.text = mood;
            typed = 0f;
        }

        private string Pick(string[] lines) => lines.Length == 0 ? "" : lines[random.Next(lines.Length)];

        private static string Mood(int closeness) => closeness >= 7 ? "😍" : closeness >= 3 ? "🙂" : "😐";

        private static string Hearts(int closeness, int max)
        {
            var text = new System.Text.StringBuilder();
            for (int i = 0; i < max; i++)
                text.Append(i < closeness ? "❤" : "🤍");

            return text.ToString();
        }

        private static bool Sells(VendorDefinition stall, Goods kind) =>
            kind == Goods.Ingredients ? stall.ingredients.Count > 0
            : kind == Goods.Inks ? stall.inks.Count > 0
            : stall.tomes.Count > 0;

        private static List<Goods> KindsOf(VendorDefinition stall)
        {
            var kinds = new List<Goods>();
            foreach (Goods kind in Enum.GetValues(typeof(Goods)))
                if (Sells(stall, kind))
                    kinds.Add(kind);

            return kinds;
        }

        private static Goods FirstGoods(VendorDefinition stall)
        {
            List<Goods> kinds = KindsOf(stall);
            return kinds.Count > 0 ? kinds[0] : Goods.Ingredients;
        }
    }
}
