using System;

namespace ThirtyDays.Core
{
    /// <summary>
    /// One run being played: its data and the small systems that own the rules.
    /// Gameplay features reach the run through this object.
    /// </summary>
    public class GameSession
    {
        /// <param name="random">Picks the customers. Tests pass a seeded one.</param>
        public GameSession(RunState state, GameConfig config, Random random = null)
        {
            State = state;
            Config = config;
            Economy = new Economy(state, config);
            Energy = new EnergySystem(state, config);
            Days = new DayCycle(state, Energy);
            Shop = new ShopSystem(state, config, Days, Economy);
            Customers = new CustomerQueue(state, config, Days, Economy, Shop, random ?? new Random());
            Town = new TownSystem(state, config, Days, Economy);
            // Its own dice, so a fight never changes which customers come.
            Battle = new BattleSystem(state, config, Days, new Random());

            Economy.Changed += RaiseChanged;
            Energy.Changed += RaiseChanged;
            Shop.Changed += RaiseChanged;
            Customers.Changed += RaiseChanged;
            Town.Changed += RaiseChanged;
            Battle.Changed += RaiseChanged;
            Days.PhaseEntered += _ => RaiseChanged();
        }

        public RunState State { get; }
        public GameConfig Config { get; }
        public DayCycle Days { get; }
        public Economy Economy { get; }
        public EnergySystem Energy { get; }
        public ShopSystem Shop { get; }
        public CustomerQueue Customers { get; }
        public TownSystem Town { get; }
        public BattleSystem Battle { get; }

        /// <summary>Something in the run changed: redraw, and save soon.</summary>
        public event Action Changed;

        /// <summary>Can this be done now? If not, <paramref name="message"/> says why in a short sentence.</summary>
        public bool CanPerform(ActivityDefinition activity, out string message)
        {
            message = null;

            if (activity == null || !State.Active)
                message = "ตอนนี้ทำไม่ได้";
            else if (!Days.IsAllowed(activity.allowedPhases))
                message = $"ยังไม่สามารถ{activity.displayName}ได้ในช่วง{Config.Phase(Days.Phase).periodName}";
            else if (!Energy.Has(activity.energyCost))
                message = $"พลังงานไม่พอสำหรับ{activity.displayName}";

            return message == null;
        }

        /// <summary>Checks the rules and pays the energy. Call it from gameplay logic, not only from buttons.</summary>
        public bool TryPerform(string activityId, out string message)
        {
            ActivityDefinition activity = Config.FindActivity(activityId);
            return CanPerform(activity, out message) && Energy.TrySpend(activity.energyCost);
        }

        /// <summary>For changes made to the run data directly, such as an event's flags and countdowns.</summary>
        internal void MarkChanged() => RaiseChanged();

        /// <summary>Closes the run: nothing can change after this.</summary>
        internal void End()
        {
            State.active = false;
            RaiseChanged();
        }

        private void RaiseChanged() => Changed?.Invoke();
    }
}
