using System;
using System.Collections.Generic;

namespace ThirtyDays.Core
{
    /// <summary>What happened in one Opening phase, for the closing message.</summary>
    public readonly struct ShopSummary
    {
        public readonly int sold;
        public readonly int missed;
        public readonly int income;
        public readonly int reputationChange;

        public ShopSummary(int sold, int missed, int income, int reputationChange)
        {
            this.sold = sold;
            this.missed = missed;
            this.income = income;
            this.reputationChange = reputationChange;
        }

        public string ToText() =>
            $"ปิดร้าน: ขายได้ {sold} · พลาด {missed} · รายได้ {income} · ชื่อเสียง {reputationChange:+0;-0;±0}";
    }

    /// <summary>
    /// The customers of one Opening phase. They come in one after another, several at a time, walk to a shelf,
    /// take what they want from it by themselves, pay, and leave. The player does not serve anyone; the player
    /// keeps the shelf stocked.
    ///
    /// Time passes only when <see cref="Tick"/> is called, so the game can pause it. Walking is a duration here,
    /// not a distance: views draw each customer from their stage and the time spent in it.
    /// When the last customer has left, the phase ends.
    /// </summary>
    public class CustomerQueue
    {
        private readonly RunState state;
        private readonly GameConfig config;
        private readonly DayCycle days;
        private readonly Economy economy;
        private readonly ShopSystem shop;
        private readonly Random random;

        public CustomerQueue(RunState state, GameConfig config, DayCycle days, Economy economy, ShopSystem shop, Random random)
        {
            this.state = state;
            this.config = config;
            this.days = days;
            this.economy = economy;
            this.shop = shop;
            this.random = random;

            days.PhaseEntered += OnPhaseEntered;
            days.PhaseExited += OnPhaseExited;
            days.AddBlocker(BlockClosing);

            // A run that starts in the Opening phase never "enters" it.
            if (state.active && state.phase == DayPhase.Opening && !Day.started)
                Open();
        }

        /// <summary>A customer came in, bought, missed or left. Not raised for the passing of time.</summary>
        public event Action Changed;
        /// <summary>The last customer has left. The phase ends right after this.</summary>
        public event Action<ShopSummary> Closed;

        private ShopDayData Day => state.shopDay;

        /// <summary>The customers in the shop now.</summary>
        public IReadOnlyList<ShopCustomer> InShop => Day.inShop;
        /// <summary>Customers who have not come in yet.</summary>
        public int Waiting => Day.queue.Count;
        public int Sold => Day.sold;
        public int Missed => Day.missed;
        public int Income => Day.income;

        /// <summary>Lets time pass. Call it every frame while the shop is running.</summary>
        public void Tick(float seconds)
        {
            if (!state.active || state.phase != DayPhase.Opening || !Day.started || seconds <= 0f)
                return;

            ArriveWhenDue(seconds);

            // Customers can leave during this loop, so it counts down.
            for (int i = Day.inShop.Count - 1; i >= 0; i--)
                Advance(Day.inShop[i], seconds);
        }

        private void ArriveWhenDue(float seconds)
        {
            Day.nextArrival -= seconds;
            if (Day.queue.Count == 0 || Day.nextArrival > 0f)
                return;

            Day.inShop.Add(new ShopCustomer
            {
                id = Day.nextId++,
                request = Day.queue[0],
                stage = CustomerStage.Entering
            });
            Day.queue.RemoveAt(0);
            Day.nextArrival = config.customerArrivalSeconds;
            Changed?.Invoke();
        }

        private void Advance(ShopCustomer customer, float seconds)
        {
            customer.stageTime += seconds;

            switch (customer.stage)
            {
                case CustomerStage.Entering:
                    if (customer.stageTime >= config.customerWalkInSeconds)
                        Enter(customer);
                    break;
                case CustomerStage.Browsing:
                    Browse(customer);
                    break;
                case CustomerStage.Leaving:
                    if (customer.stageTime >= config.customerWalkOutSeconds)
                        Leave(customer);
                    break;
            }
        }

        private void Enter(ShopCustomer customer)
        {
            customer.stage = CustomerStage.Browsing;
            customer.stageTime = 0f;
            Changed?.Invoke();
        }

        // After a short look they take something if the shelf has it. If not, they keep looking until they give up:
        // goods put on the shelf in the meantime still count.
        private void Browse(ShopCustomer customer)
        {
            if (customer.stageTime < config.customerBrowseSeconds)
                return;

            if (TryBuy(customer))
                return;

            if (customer.stageTime >= config.customerPatienceSeconds)
                GiveUp(customer);
        }

        private bool TryBuy(ShopCustomer customer)
        {
            var choices = new List<ProductDefinition>();
            foreach (ProductDefinition product in config.products)
                if (product != null && product.category == customer.request.wants && shop.OnShelf(product.id) > 0)
                    choices.Add(product);

            if (choices.Count == 0)
                return false;

            ProductDefinition chosen = choices[random.Next(choices.Count)];
            int quantity = Math.Min(customer.request.quantity, shop.OnShelf(chosen.id));
            int payment = quantity * chosen.sellPrice;
            shop.RemoveFromShelf(chosen.id, quantity);
            economy.AddMoney(payment);

            Day.sold++;
            Day.income += payment;
            if (Day.sold % Math.Max(1, config.salesPerReputationPoint) == 0)
                ChangeReputation(1);

            customer.bought = true;
            customer.productId = chosen.id;
            customer.boughtQuantity = quantity;
            StartLeaving(customer);
            return true;
        }

        private void GiveUp(ShopCustomer customer)
        {
            Day.missed++;
            ChangeReputation(-config.missedReputationPenalty);
            StartLeaving(customer);
        }

        private void StartLeaving(ShopCustomer customer)
        {
            customer.stage = CustomerStage.Leaving;
            customer.stageTime = 0f;
            Changed?.Invoke();
        }

        private void Leave(ShopCustomer customer)
        {
            Day.inShop.Remove(customer);
            Changed?.Invoke();

            if (Day.queue.Count > 0 || Day.inShop.Count > 0)
                return;

            Closed?.Invoke(new ShopSummary(Day.sold, Day.missed, Day.income, Day.reputationChange));
            days.TryCompletePhase(DayPhase.Opening, out _);
        }

        private void OnPhaseEntered(DayPhase phase)
        {
            if (phase == DayPhase.Opening)
                Open();
        }

        private void OnPhaseExited(DayPhase phase)
        {
            if (phase != DayPhase.Opening)
                return;

            Day.started = false;
            Day.queue.Clear();
            Day.inShop.Clear();
        }

        // The shop can't be closed while customers are coming or in the shop. When the last one leaves it closes by itself.
        private string BlockClosing() =>
            state.phase == DayPhase.Opening && Day.started && (Day.queue.Count > 0 || Day.inShop.Count > 0)
                ? "ยังมีลูกค้าอยู่ รอให้ลูกค้าออกจากร้านก่อน"
                : null;

        private void Open()
        {
            Day.started = true;
            Day.sold = Day.missed = Day.income = Day.reputationChange = 0;
            Day.nextArrival = 0f;
            Day.inShop.Clear();

            int count = config.customersBase
                        + economy.Reputation / Math.Max(1, config.reputationPerExtraCustomer)
                        + random.Next(0, config.customersRandomExtra + 1);

            Day.queue.Clear();
            for (int i = 0; i < count; i++)
            {
                Day.queue.Add(new CustomerRequest
                {
                    wants = random.NextDouble() < config.foodChance ? ProductCategory.Food : ProductCategory.Potion,
                    quantity = random.Next(config.minQuantity, Math.Max(config.minQuantity, config.maxQuantity) + 1)
                });
            }

            Changed?.Invoke();
        }

        private void ChangeReputation(int delta)
        {
            int before = economy.Reputation;
            economy.ChangeReputation(delta);
            Day.reputationChange += economy.Reputation - before;
        }
    }
}
