using System;

namespace ThirtyDays.Core
{
    public enum TomeState
    {
        /// <summary>Reputation has not reached it yet.</summary>
        Locked,
        ForSale,
        /// <summary>Bought, not studied yet.</summary>
        Owned,
        Studying,
        Learned
    }

    public enum PurchaseOutcome
    {
        Bought,
        NotEnoughMoney,
        /// <summary>Not for sale now: wrong phase, locked, already owned, or not sold there.</summary>
        Unavailable
    }

    /// <summary>What happened when the player tried to buy something at a stall.</summary>
    public readonly struct PurchaseResult
    {
        public readonly PurchaseOutcome outcome;
        public readonly int spent;
        /// <summary>The purchase made the player closer to the vendor.</summary>
        public readonly bool closenessRose;
        /// <summary>Why it did not work, in a short Thai sentence. Null when it worked.</summary>
        public readonly string message;

        public PurchaseResult(PurchaseOutcome outcome, int spent, bool closenessRose, string message)
        {
            this.outcome = outcome;
            this.spent = spent;
            this.closenessRose = closenessRose;
            this.message = message;
        }

        public bool Bought => outcome == PurchaseOutcome.Bought;
    }

    /// <summary>
    /// The town: talking to vendors and buying from their stalls. It is the only writer of the vendor relations
    /// (closeness, purchases, talked today), the ingredients and inks in the bag and the tomes the player owns.
    /// Prices, closeness and unlocks are GameConfig and asset data. It can only be used in the phases of the
    /// "town" activity, so it follows the day cycle without knowing it.
    /// </summary>
    public class TownSystem
    {
        /// <summary>The activity that opens the town. Its allowed phases are the phases the town can be used in.</summary>
        public const string ActivityId = "town";

        private readonly RunState state;
        private readonly GameConfig config;
        private readonly DayCycle days;
        private readonly Economy economy;

        public TownSystem(RunState state, GameConfig config, DayCycle days, Economy economy)
        {
            this.state = state;
            this.config = config;
            this.days = days;
            this.economy = economy;

            days.DayStarted += _ => ForgetTalks();
        }

        public event Action Changed;

        public int Affinity(string vendorId) => Relation(vendorId, false)?.affinity ?? 0;
        public bool HasTalkedToday(string vendorId) => Relation(vendorId, false)?.talkedToday ?? false;
        public int DiscountPercent(string vendorId) => (int)Math.Round(Affinity(vendorId) * (decimal)config.discountPerAffinity * 100m);

        /// <summary>The price the player pays today: the base price, less 3% for each point of closeness, never below 1.</summary>
        public int Price(string vendorId, int basePrice) =>
            Math.Max(1, (int)Math.Round(basePrice * (1m - Affinity(vendorId) * (decimal)config.discountPerAffinity), MidpointRounding.AwayFromZero));

        public int Count(IngredientDefinition ingredient) => Stacks.Count(state.inventory.materials, ingredient.id);
        public int Count(InkDefinition ink) => Stacks.Count(state.inventory.ink, ink.id);

        public bool IsUnlocked(InkDefinition ink, string vendorId) =>
            economy.PeakReputation >= ink.requiredPeakReputation && Affinity(vendorId) >= ink.requiredCloseness;

        public TomeState StateOf(TomeDefinition tome)
        {
            SpellbookData book = state.spellbook;
            if (book.learnedSpells.Contains(tome.id))
                return TomeState.Learned;
            if (book.studyingTome == tome.id)
                return TomeState.Studying;
            if (book.ownedTomes.Contains(tome.id))
                return TomeState.Owned;

            return economy.PeakReputation >= tome.requiredPeakReputation ? TomeState.ForSale : TomeState.Locked;
        }

        /// <summary>Can the player be in the town now?</summary>
        public bool CanTrade(out string message)
        {
            message = null;
            ActivityDefinition town = config.FindActivity(ActivityId);
            if (!state.active || town == null)
                message = "ตอนนี้ทำไม่ได้";
            else if (!days.IsAllowed(town.allowedPhases))
                message = $"ยังไม่สามารถ{town.displayName}ได้ในช่วง{config.Phase(days.Phase).periodName}";

            return message == null;
        }

        /// <summary>Talks to a vendor: one more point of closeness, once per vendor per day.</summary>
        public bool TryTalk(string vendorId, out string message)
        {
            if (!CanTrade(out message))
                return false;

            if (config.FindVendor(vendorId) == null)
            {
                message = "ไม่พบแผงนี้";
                return false;
            }

            VendorRelation relation = Relation(vendorId, true);
            if (relation.talkedToday)
            {
                message = "วันนี้คุยแล้ว";
                return false;
            }

            relation.talkedToday = true;
            relation.affinity = Math.Min(config.maxAffinity, relation.affinity + config.talkAffinity);
            Changed?.Invoke();
            return true;
        }

        public PurchaseResult TryBuy(VendorDefinition vendor, IngredientDefinition ingredient, int quantity)
        {
            if (!CanTrade(out string message))
                return Unavailable(message);

            if (vendor == null || ingredient == null || quantity <= 0 || !vendor.ingredients.Contains(ingredient))
                return Unavailable("ร้านนี้ไม่ขายสิ่งนี้");

            return Pay(vendor, Price(vendor.id, ingredient.basePrice) * quantity, quantity,
                () => Stacks.Add(state.inventory.materials, ingredient.id, quantity));
        }

        public PurchaseResult TryBuy(VendorDefinition vendor, InkDefinition ink)
        {
            if (!CanTrade(out string message))
                return Unavailable(message);

            if (vendor == null || ink == null || !vendor.inks.Contains(ink))
                return Unavailable("ร้านนี้ไม่ขายสิ่งนี้");

            if (!IsUnlocked(ink, vendor.id))
                return Unavailable("ยังซื้อหมึกนี้ไม่ได้");

            return Pay(vendor, Price(vendor.id, ink.basePrice), 1, () => Stacks.Add(state.inventory.ink, ink.id, 1));
        }

        /// <summary>Tomes cost the discounted price but don't count towards closeness.</summary>
        public PurchaseResult TryBuy(VendorDefinition vendor, TomeDefinition tome)
        {
            if (!CanTrade(out string message))
                return Unavailable(message);

            if (vendor == null || tome == null || !vendor.tomes.Contains(tome))
                return Unavailable("ร้านนี้ไม่ขายสิ่งนี้");

            if (StateOf(tome) != TomeState.ForSale)
                return Unavailable("ซื้อตำรานี้ไม่ได้");

            return Pay(vendor, Price(vendor.id, tome.basePrice), 0, () => state.spellbook.ownedTomes.Add(tome.id));
        }

        // Takes the money, gives the goods, and counts the units for closeness. Units = 0 means they don't count.
        private PurchaseResult Pay(VendorDefinition vendor, int cost, int units, Action give)
        {
            if (!economy.TrySpendMoney(cost))
                return new PurchaseResult(PurchaseOutcome.NotEnoughMoney, 0, false, "เงินไม่พอ");

            give();
            bool rose = AddPurchases(vendor.id, units);
            Changed?.Invoke();
            return new PurchaseResult(PurchaseOutcome.Bought, cost, rose, null);
        }

        // Every Nth unit bought from a vendor, over the whole game, makes the player one point closer.
        private bool AddPurchases(string vendorId, int units)
        {
            if (units <= 0)
                return false;

            VendorRelation relation = Relation(vendorId, true);
            int per = Math.Max(1, config.purchasesPerAffinity);
            int before = relation.purchases / per;
            relation.purchases += units;
            int gained = relation.purchases / per - before;

            int affinity = Math.Min(config.maxAffinity, relation.affinity + gained);
            bool rose = affinity > relation.affinity;
            relation.affinity = affinity;
            return rose;
        }

        private static PurchaseResult Unavailable(string message) =>
            new PurchaseResult(PurchaseOutcome.Unavailable, 0, false, message);

        private VendorRelation Relation(string vendorId, bool create)
        {
            VendorRelation relation = state.vendors.Find(r => r.vendorId == vendorId);
            if (relation == null && create)
            {
                relation = new VendorRelation { vendorId = vendorId };
                state.vendors.Add(relation);
            }

            return relation;
        }

        private void ForgetTalks()
        {
            foreach (VendorRelation relation in state.vendors)
                relation.talkedToday = false;
        }
    }
}
