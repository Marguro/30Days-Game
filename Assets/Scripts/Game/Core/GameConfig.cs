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

        [Header("Grade: reputation + wins x perWin + min(money / moneyPerPoint, moneyCap)")]
        public float scorePerWin = 3f;
        public float moneyPerScorePoint = 100f;
        public float moneyScoreCap = 50f;
        public float gradeS = 170f;
        public float gradeA = 130f;
        public float gradeB = 90f;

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
