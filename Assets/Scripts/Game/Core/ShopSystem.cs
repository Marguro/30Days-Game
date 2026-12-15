using System;

namespace ThirtyDays.Core
{
    /// <summary>
    /// The only writer of the shelf and the shop level: moves finished goods between the warehouse and the shelf,
    /// and sells shop upgrades. Numbers and allowed phases come from GameConfig.
    /// Every method that can refuse says why in a short Thai sentence.
    /// </summary>
    public class ShopSystem
    {
        private readonly RunState state;
        private readonly GameConfig config;
        private readonly DayCycle days;
        private readonly Economy economy;

        public ShopSystem(RunState state, GameConfig config, DayCycle days, Economy economy)
        {
            this.state = state;
            this.config = config;
            this.days = days;
            this.economy = economy;
        }

        public event Action Changed;

        public int Level => state.shopLevel;
        public bool IsMaxLevel => Level >= config.MaxShopLevel;
        public int Capacity => config.ShelfCapacity(Level);
        public int Used => Stacks.Total(state.inventory.shelf);
        public int Free => Math.Max(0, Capacity - Used);

        /// <summary>Price of the next level. 0 at the highest level.</summary>
        public int UpgradeCost => IsMaxLevel ? 0 : config.ShopUpgradeCost(Level);

        public int InStorage(string productId) => Stacks.Count(state.inventory.warehouse, productId);
        public int OnShelf(string productId) => Stacks.Count(state.inventory.shelf, productId);

        /// <summary>Can the shelf be changed now?</summary>
        public bool CanStock(out string message)
        {
            message = null;
            if (!state.active)
                message = "ตอนนี้ทำไม่ได้";
            else if (!days.IsAllowed(config.stockPhases))
                message = $"ยังไม่สามารถจัดชั้นวางได้ในช่วง{config.Phase(days.Phase).periodName}";

            return message == null;
        }

        /// <summary>Moves up to <paramref name="amount"/> of a product from the warehouse to the shelf.</summary>
        public bool TryStock(string productId, int amount, out string message)
        {
            if (!CanStock(out message))
                return false;

            if (amount <= 0 || config.FindProduct(productId) == null)
            {
                message = "ไม่พบสินค้า";
                return false;
            }

            if (InStorage(productId) == 0)
                message = "ไม่มีของในคลัง";
            else if (Free == 0)
                message = "ชั้นวางเต็ม";

            if (message != null)
                return false;

            int moved = Stacks.Take(state.inventory.warehouse, productId, Math.Min(amount, Free));
            Stacks.Add(state.inventory.shelf, productId, moved);
            Changed?.Invoke();
            return true;
        }

        /// <summary>Moves up to <paramref name="amount"/> of a product from the shelf back to the warehouse.</summary>
        public bool TryUnstock(string productId, int amount, out string message)
        {
            if (!CanStock(out message))
                return false;

            if (amount <= 0 || OnShelf(productId) == 0)
            {
                message = "ไม่มีของบนชั้น";
                return false;
            }

            int moved = Stacks.Take(state.inventory.shelf, productId, amount);
            Stacks.Add(state.inventory.warehouse, productId, moved);
            Changed?.Invoke();
            return true;
        }

        /// <summary>Takes goods off the shelf because they were sold. Returns how many were taken.</summary>
        internal int RemoveFromShelf(string productId, int amount)
        {
            int taken = state.active ? Stacks.Take(state.inventory.shelf, productId, amount) : 0;
            if (taken > 0)
                Changed?.Invoke();

            return taken;
        }

        /// <summary>Fills the shelf with everything in the warehouse, in the order of GameConfig.products.</summary>
        public bool StockAll(out string message)
        {
            if (!CanStock(out message))
                return false;

            int total = 0;
            foreach (ProductDefinition product in config.products)
            {
                if (product == null || Free == 0)
                    continue;

                int moved = Stacks.Take(state.inventory.warehouse, product.id, Free);
                Stacks.Add(state.inventory.shelf, product.id, moved);
                total += moved;
            }

            if (total == 0)
            {
                message = Free == 0 ? "ชั้นวางเต็ม" : "ไม่มีของในคลัง";
                return false;
            }

            message = $"เติมชั้น +{total}";
            Changed?.Invoke();
            return true;
        }

        /// <summary>Buys the next shop level: a bigger shelf. Only in the phases GameConfig.upgradePhases allows.</summary>
        public bool TryUpgrade(out string message)
        {
            message = null;
            if (!state.active)
                message = "ตอนนี้ทำไม่ได้";
            else if (!days.IsAllowed(config.upgradePhases))
                message = $"ยังไม่สามารถขยายร้านได้ในช่วง{config.Phase(days.Phase).periodName}";
            else if (IsMaxLevel)
                message = "ร้านอยู่ระดับสูงสุดแล้ว";
            else if (economy.Money < UpgradeCost)
                message = "เงินไม่พอสำหรับขยายร้าน";

            if (message != null)
                return false;

            if (!economy.TrySpendMoney(UpgradeCost))
                return false;

            state.shopLevel++;
            message = "ขยายร้านแล้ว!";
            Changed?.Invoke();
            return true;
        }
    }
}
