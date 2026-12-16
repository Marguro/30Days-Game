using System;
using System.Collections.Generic;
using ThirtyDays.Events;
using UnityEngine;

namespace ThirtyDays.Core
{
    /// <summary>The words shown for one phase.</summary>
    [Serializable]
    public class PhaseInfo
    {
        [Tooltip("Name shown in the HUD.")]
        public string displayName;

        [Tooltip("Label of the button that ends this phase.")]
        public string actionLabel;

        [Tooltip("Used in \"you can't do this during ...\" messages.")]
        public string periodName;

        public PhaseInfo() { }

        public PhaseInfo(string displayName, string actionLabel, string periodName)
        {
            this.displayName = displayName;
            this.actionLabel = actionLabel;
            this.periodName = periodName;
        }
    }

    /// <summary>
    /// Something the player can do in some phases, maybe for energy.
    /// A new activity is a new row here: the rules are checked in one place, GameSession.
    /// </summary>
    [Serializable]
    public class ActivityDefinition
    {
        [Tooltip("Stable ID that code and saves use.")]
        public string id;
        public string displayName;
        public PhaseMask allowedPhases;
        [Min(0)] public int energyCost;

        public ActivityDefinition() { }

        public ActivityDefinition(string id, string displayName, PhaseMask allowedPhases, int energyCost)
        {
            this.id = id;
            this.displayName = displayName;
            this.allowedPhases = allowedPhases;
            this.energyCost = energyCost;
        }
    }

    /// <summary>Every tunable number and label of the game foundation. Defaults match the web prototype.</summary>
    [CreateAssetMenu(fileName = "GameConfig", menuName = "Thirty Days/Game Config")]
    public class GameConfig : ScriptableObject
    {
        [Header("New game")]
        [Min(0)] public int startMoney = 150;
        [Min(1)] public int startReputation = 30;
        [Min(1)] public int maxReputation = 100;
        public DayPhase startPhase = DayPhase.Delivery;

        [Header("Kitchen")]
        [Tooltip("Most energy at each kitchen level, level 1 first.")]
        public int[] energyPerKitchenLevel = { 6, 9, 12, 16 };
        [Tooltip("Price of going from level 1 to 2, 2 to 3, and so on.")]
        public int[] kitchenUpgradeCosts = { 200, 450, 900 };

        [Header("Shop")]
        [Tooltip("Shelf slots at each shop level, level 1 first. The number of rows is the highest shop level.")]
        public int[] shelfCapacity = { 10, 16, 24 };
        [Tooltip("Price of going from level 1 to 2, 2 to 3, and so on.")]
        public int[] shopUpgradeCosts = { 250, 600 };
        [Tooltip("Phases in which goods can be put on the shelf or taken off it.")]
        public PhaseMask stockPhases = PhaseMask.Preparation | PhaseMask.Opening;
        [Tooltip("Phases in which the shop can be upgraded.")]
        public PhaseMask upgradePhases = PhaseMask.Preparation;
        [Tooltip("Everything the shop can sell. \"Fill all\" stocks the shelf in this order.")]
        public List<ProductDefinition> products = new List<ProductDefinition>();

        [Header("Town and stalls")]
        [Tooltip("Everything sold in the stalls, and the vendors who sell it.")]
        public List<VendorDefinition> vendors = new List<VendorDefinition>();
        public List<IngredientDefinition> ingredients = new List<IngredientDefinition>();
        public List<InkDefinition> inks = new List<InkDefinition>();
        public List<TomeDefinition> tomes = new List<TomeDefinition>();
        [Tooltip("Closeness with a vendor goes up to this.")]
        [Min(1)] public int maxAffinity = 10;
        [Tooltip("Closeness gained by talking to a vendor, once a day.")]
        [Min(0)] public int talkAffinity = 1;
        [Tooltip("One point of closeness for every this many units bought from a vendor.")]
        [Min(1)] public int purchasesPerAffinity = 5;
        [Tooltip("Price discount for each point of closeness: 0.03 is 3%.")]
        [Range(0f, 0.1f)] public float discountPerAffinity = 0.03f;
        [Tooltip("The closeness at which a vendor starts using the second and the third group of greetings.")]
        public int[] affinityTierStarts = { 3, 7 };
        [Tooltip("What a vendor says when a purchase made the player closer.")]
        public string[] closerLines =
        {
            "\"ลดให้เป็นพิเศษเลย ถือว่าคนกันเอง!\"",
            "\"เราสนิทกันมากขึ้นแล้วนะ ได้ส่วนลดเพิ่ม\""
        };
        [Tooltip("What the player starts the game with.")]
        public List<Stack> startMaterials = new List<Stack>
        {
            new Stack { id = "meat", count = 2 }, new Stack { id = "veg", count = 2 }, new Stack { id = "grain", count = 2 },
            new Stack { id = "fruit", count = 1 }, new Stack { id = "water", count = 3 }, new Stack { id = "herbR", count = 2 },
            new Stack { id = "herbB", count = 1 }, new Stack { id = "herbG", count = 1 }
        };
        public List<Stack> startInks = new List<Stack> { new Stack { id = "common", count = 4 } };

        [Header("Customers: time (seconds, like the web prototype)")]
        [Tooltip("A new customer comes in this often.")]
        [Min(0.1f)] public float customerArrivalSeconds = 1.7f;
        [Tooltip("Time to walk from the entrance to a shelf.")]
        [Min(0.1f)] public float customerWalkInSeconds = 3.5f;
        [Tooltip("Time to look at the shelf before taking something.")]
        [Min(0f)] public float customerBrowseSeconds = 0.6f;
        [Tooltip("How long a customer waits at the shelf for what they want before giving up. Counted from arriving.")]
        [Min(0.1f)] public float customerPatienceSeconds = 2.2f;
        [Tooltip("Time to walk from the shelf out of the shop.")]
        [Min(0.1f)] public float customerWalkOutSeconds = 3f;

        [Header("Customers (one Opening phase)")]
        [Tooltip("Customers every day, before reputation counts.")]
        [Min(0)] public int customersBase = 3;
        [Tooltip("One more customer for every this many reputation points.")]
        [Min(1)] public int reputationPerExtraCustomer = 10;
        [Tooltip("Up to this many more customers, at random.")]
        [Min(0)] public int customersRandomExtra = 2;
        [Tooltip("Chance that a customer wants food. Otherwise a potion.")]
        [Range(0f, 1f)] public float foodChance = 0.67f;
        [Min(1)] public int minQuantity = 1;
        [Min(1)] public int maxQuantity = 2;
        [Tooltip("Reputation +1 for every this many sales in a day.")]
        [Min(1)] public int salesPerReputationPoint = 3;
        [Tooltip("Reputation lost when a customer leaves with nothing.")]
        [Min(0)] public int missedReputationPenalty = 1;

        [Header("Grade: reputation + wins x perWin + min(money / moneyPerPoint, moneyCap)")]
        public float scorePerWin = 3f;
        public float moneyPerScorePoint = 100f;
        public float moneyScoreCap = 50f;
        public float gradeS = 170f;
        public float gradeA = 130f;
        public float gradeB = 90f;

        [Header("Fight")]
        [Tooltip("The party fight: its numbers, spells and monsters.")]
        public BattleConfig battle;

        [Header("Saving")]
        [Tooltip("Slots the player saves to, besides the autosave.")]
        [Range(1, 20)] public int manualSaveSlots = 6;
        [Tooltip("The autosave waits this long after a change, so many changes become one write.")]
        [Min(0f)] public float autosaveDelaySeconds = 1f;

        [Header("Input")]
        [Tooltip("Presses of the phase button this close together count once.")]
        [Min(0f)] public float advanceCooldownSeconds = 0.4f;

        [Header("Phases, in DayPhase order")]
        public PhaseInfo[] phases =
        {
            new PhaseInfo("ส่งมอบ", "ส่งมอบเสร็จ", "เช้า"),
            new PhaseInfo("เตรียมร้าน", "เปิดร้าน", "เช้า"),
            new PhaseInfo("เปิดร้าน", "ปิดร้าน", "เปิดร้าน"),
            new PhaseInfo("ปลายวัน", "เข้าสู่ช่วงค่ำ", "ปลายวัน"),
            new PhaseInfo("ค่ำ", "เข้านอน (วันใหม่)", "ค่ำ")
        };

        [Header("Activities")]
        public List<ActivityDefinition> activities = new List<ActivityDefinition>
        {
            new ActivityDefinition("write_scroll", "เขียนคัมภีร์", PhaseMask.Night, 0),
            new ActivityDefinition("cook", "ต้มหม้อ", PhaseMask.Preparation | PhaseMask.Opening, 1),
            new ActivityDefinition("town", "ไปเมือง", PhaseMask.Preparation, 0)
        };

        [Header("Events")]
        public List<GameEvent> events = new List<GameEvent>();

        public PhaseInfo Phase(DayPhase phase) => phases[(int)phase];

        public ActivityDefinition FindActivity(string id) => activities.Find(activity => activity.id == id);

        public VendorDefinition FindVendor(string id) => vendors.Find(vendor => vendor != null && vendor.id == id);
        public IngredientDefinition FindIngredient(string id) => ingredients.Find(item => item != null && item.id == id);
        public InkDefinition FindInk(string id) => inks.Find(item => item != null && item.id == id);
        public TomeDefinition FindTome(string id) => tomes.Find(item => item != null && item.id == id);

        /// <summary>0, 1 or 2: how well the vendor greets the player at this closeness.</summary>
        public int AffinityTier(int affinity)
        {
            int tier = 0;
            foreach (int start in affinityTierStarts)
                if (affinity >= start)
                    tier++;

            return tier;
        }

        public ProductDefinition FindProduct(string id) => products.Find(product => product != null && product.id == id);

        public int MaxShopLevel => shelfCapacity.Length;

        public int ShelfCapacity(int shopLevel) => shelfCapacity[Mathf.Clamp(shopLevel, 1, MaxShopLevel) - 1];

        /// <summary>Price of leaving <paramref name="shopLevel"/> for the next one. 0 if there is no next level.</summary>
        public int ShopUpgradeCost(int shopLevel)
        {
            int index = shopLevel - 1;
            return index >= 0 && index < shopUpgradeCosts.Length ? shopUpgradeCosts[index] : 0;
        }

        public int MaxKitchenLevel => energyPerKitchenLevel.Length;

        public int MaxEnergy(int kitchenLevel) =>
            energyPerKitchenLevel[Mathf.Clamp(kitchenLevel, 1, MaxKitchenLevel) - 1];
    }
}
