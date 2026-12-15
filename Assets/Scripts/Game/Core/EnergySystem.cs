using System;

namespace ThirtyDays.Core
{
    /// <summary>Energy and the kitchen level that sets its maximum. The maximum is never stored.</summary>
    public class EnergySystem
    {
        private readonly RunState state;
        private readonly GameConfig config;

        public EnergySystem(RunState state, GameConfig config)
        {
            this.state = state;
            this.config = config;
        }

        public event Action Changed;

        public int Current => state.energy;
        public int Max => config.MaxEnergy(state.kitchenLevel);
        public bool IsKitchenMaxed => state.kitchenLevel >= config.MaxKitchenLevel;

        /// <summary>Price of the next kitchen level, or 0 at the last one.</summary>
        public int NextUpgradeCost => IsKitchenMaxed ? 0 : config.kitchenUpgradeCosts[state.kitchenLevel - 1];

        public bool Has(int amount) => amount >= 0 && state.energy >= amount;

        public bool TrySpend(int amount)
        {
            if (!Has(amount))
                return false;

            if (amount == 0)
                return true;

            state.energy -= amount;
            Changed?.Invoke();
            return true;
        }

        /// <summary>A new morning: full again. Nothing left over is added on top.</summary>
        internal void RefillForNewDay()
        {
            state.energy = Max;
            Changed?.Invoke();
        }

        /// <summary>Pays for a bigger kitchen. The extra capacity can be used right away, as in the prototype.</summary>
        public bool TryUpgradeKitchen(Economy economy)
        {
            if (!state.active || IsKitchenMaxed || !economy.TrySpendMoney(NextUpgradeCost))
                return false;

            int before = Max;
            state.kitchenLevel++;
            state.energy += Max - before;
            Changed?.Invoke();
            return true;
        }
    }
}
