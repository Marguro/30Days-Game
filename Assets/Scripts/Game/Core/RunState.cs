using System;
using System.Collections.Generic;
using UnityEngine;

namespace ThirtyDays.Core
{
    // Everything that belongs to one run, and nothing else: this is what gets saved and what New Game replaces.
    // Sections for systems that don't exist yet hold the data the prototype keeps, so those systems
    // only have to read and write them. Field names are part of the save format: don't rename them.

    /// <summary>An event that has happened.</summary>
    [Serializable]
    public class EventRecord
    {
        public string id;
        public int count;
        public int lastDay;
    }

    /// <summary>A countdown an event started. Days left are calculated, never stored.</summary>
    [Serializable]
    public class Countdown
    {
        /// <summary>The event that started it.</summary>
        public string id;
        public string label;
        public int targetDay;
    }

    /// <summary>An item ID and how many.</summary>
    [Serializable]
    public class Stack
    {
        public string id;
        public int count;
    }

    [Serializable]
    public class InventoryData
    {
        public List<Stack> materials = new List<Stack>();
        public List<Stack> warehouse = new List<Stack>();
        public List<Stack> shelf = new List<Stack>();
        public List<Stack> ink = new List<Stack>();
    }

    [Serializable]
    public class SpellName
    {
        public string spellId;
        public string name;
    }

    [Serializable]
    public class SpellMastery
    {
        public string key;
        public float bestAccuracy;
    }

    [Serializable]
    public class SpellbookData
    {
        public List<string> ownedTomes = new List<string>();
        public string studyingTome = "";
        public int studyNightsLeft;
        public List<string> learnedSpells = new List<string>();
        public List<SpellName> customNames = new List<SpellName>();
        public List<SpellMastery> mastery = new List<SpellMastery>();
    }

    [Serializable]
    public class Experiment
    {
        public List<string> ingredients = new List<string>();
        public string result;
        public int times;
    }

    [Serializable]
    public class RecordsData
    {
        public List<string> knownRecipes = new List<string>();
        public List<Experiment> experiments = new List<Experiment>();
        public List<string> lastPot = new List<string>();
        public List<string> seenMonsters = new List<string>();
    }

    public enum CustomerStage
    {
        /// <summary>Walking in from the entrance to a shelf.</summary>
        Entering,
        /// <summary>At the shelf, looking for something.</summary>
        Browsing,
        /// <summary>Walking out, with something or without.</summary>
        Leaving
    }

    /// <summary>What a customer wants: one kind of product, a number of times.</summary>
    [Serializable]
    public class CustomerRequest
    {
        public ProductCategory wants;
        public int quantity = 1;
    }

    /// <summary>A customer who is in the shop right now.</summary>
    [Serializable]
    public class ShopCustomer
    {
        public int id;
        public CustomerRequest request = new CustomerRequest();
        public CustomerStage stage;
        /// <summary>Seconds spent in the current stage.</summary>
        public float stageTime;
        /// <summary>Set when leaving: what they took, or nothing.</summary>
        public bool bought;
        public string productId;
        public int boughtQuantity;
    }

    /// <summary>The Opening phase in progress: who is still to come, who is in the shop, and the day's totals.</summary>
    [Serializable]
    public class ShopDayData
    {
        /// <summary>This Opening phase has its customers. False in every other phase.</summary>
        public bool started;
        /// <summary>Customers who have not come in yet, in order.</summary>
        public List<CustomerRequest> queue = new List<CustomerRequest>();
        public List<ShopCustomer> inShop = new List<ShopCustomer>();
        /// <summary>Seconds until the next customer comes in.</summary>
        public float nextArrival;
        public int nextId = 1;
        public int sold;
        public int missed;
        public int income;
        public int reputationChange;
    }

    [Serializable]
    public class VendorRelation
    {
        public string vendorId;
        public int affinity;
        public int purchases;
        public bool talkedToday;
    }

    [Serializable]
    public class ScrollSpell
    {
        public string type;
        public string element;
        public int tier;
        public int ink;
        public float accuracy;
        public string name;
    }

    [Serializable]
    public class PartyMember
    {
        public string name;
        public List<ScrollSpell> spells = new List<ScrollSpell>();
    }

    /// <summary>The party waiting for its scrolls.</summary>
    [Serializable]
    public class PendingParty
    {
        public bool active;
        public int fightDay;
        public bool boss;
        public bool mainParty;
        public bool accepted;
        public string hint;
        public List<string> monsterIds = new List<string>();
        public List<PartyMember> members = new List<PartyMember>();
    }

    [Serializable]
    public class BattleRecord
    {
        public int wins;
        public int losses;
        public int mainPartyWins;
        public int mainPartyLosses;
    }

    /// <summary>
    /// The current run. Day, phase, money, reputation, energy and levels can only be changed by the
    /// classes that own their rules (DayCycle, Economy, EnergySystem).
    /// </summary>
    [Serializable]
    public class RunState
    {
        [SerializeField] internal int day;
        [SerializeField] internal DayPhase phase;
        [SerializeField] internal bool active;
        [SerializeField] internal int money;
        [SerializeField] internal int reputation;
        [SerializeField] internal int peakReputation;
        [SerializeField] internal int energy;
        [SerializeField] internal int kitchenLevel = 1;
        [SerializeField] internal int shopLevel = 1;

        public InventoryData inventory = new InventoryData();
        public SpellbookData spellbook = new SpellbookData();
        public RecordsData records = new RecordsData();
        public List<VendorRelation> vendors = new List<VendorRelation>();
        public PendingParty party = new PendingParty();
        public BattleRecord battles = new BattleRecord();
        public List<string> flags = new List<string>();
        public List<EventRecord> firedEvents = new List<EventRecord>();
        public List<Countdown> countdowns = new List<Countdown>();
        public ShopDayData shopDay = new ShopDayData();
        public BattleState battle = new BattleState();

        public int Day => day;
        public DayPhase Phase => phase;
        /// <summary>False once the run has ended.</summary>
        public bool Active => active;
        public int Money => money;
        public int Reputation => reputation;
        public int PeakReputation => peakReputation;
        public int Energy => energy;
        public int KitchenLevel => kitchenLevel;
        public int ShopLevel => shopLevel;

        public static RunState CreateNew(GameConfig config) => new RunState
        {
            day = 1,
            phase = config.startPhase,
            active = true,
            money = config.startMoney,
            reputation = config.startReputation,
            peakReputation = config.startReputation,
            energy = config.MaxEnergy(1),
            kitchenLevel = 1,
            shopLevel = 1,
            inventory = new InventoryData
            {
                materials = Copy(config.startMaterials),
                ink = Copy(config.startInks)
            }
        };

        private static List<Stack> Copy(List<Stack> stacks) =>
            stacks.ConvertAll(stack => new Stack { id = stack.id, count = stack.count });
    }
}
