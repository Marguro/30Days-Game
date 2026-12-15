using System;

namespace ThirtyDays.Core
{
    /// <summary>The only writer of money and reputation.</summary>
    public class Economy
    {
        private readonly RunState state;
        private readonly GameConfig config;

        public Economy(RunState state, GameConfig config)
        {
            this.state = state;
            this.config = config;
        }

        public event Action Changed;

        /// <summary>Reputation just reached 0. Raised at the moment of the change, once.</summary>
        public event Action ReputationDepleted;

        public int Money => state.money;
        public int Reputation => state.reputation;
        public int PeakReputation => state.peakReputation;

        public void AddMoney(int amount)
        {
            if (!state.active || amount <= 0)
                return;

            state.money += amount;
            Changed?.Invoke();
        }

        public bool TrySpendMoney(int amount)
        {
            if (!state.active || amount < 0 || state.money < amount)
                return false;

            state.money -= amount;
            Changed?.Invoke();
            return true;
        }

        public void ChangeReputation(int delta)
        {
            if (!state.active)
                return;

            int before = state.reputation;
            state.reputation = Math.Max(0, Math.Min(config.maxReputation, before + delta));
            if (state.reputation == before)
                return;

            state.peakReputation = Math.Max(state.peakReputation, state.reputation);
            Changed?.Invoke();

            if (state.reputation == 0)
                ReputationDepleted?.Invoke();
        }
    }
}
