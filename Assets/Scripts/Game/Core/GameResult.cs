using System;

namespace ThirtyDays.Core
{
    public enum GameOutcome
    {
        Lose,
        Win
    }

    /// <summary>How a run ended. Also the format of the best record.</summary>
    [Serializable]
    public class GameResult
    {
        public GameOutcome outcome;
        public int daysPlayed;
        public int shopLevel;
        public float score;
        public string grade;
        public string endingId;

        public static GameResult From(RunState state, GameConfig config, GameOutcome outcome, string endingId = "")
        {
            float score = state.Reputation
                          + state.battles.wins * config.scorePerWin
                          + Math.Min(state.Money / config.moneyPerScorePoint, config.moneyScoreCap);

            return new GameResult
            {
                outcome = outcome,
                daysPlayed = state.Day,
                shopLevel = state.ShopLevel,
                score = score,
                grade = score >= config.gradeS ? "S" : score >= config.gradeA ? "A" : score >= config.gradeB ? "B" : "C",
                endingId = endingId
            };
        }

        /// <summary>Best record ranking: a win beats a loss, then the higher score, then more days.</summary>
        public bool IsBetterThan(GameResult other)
        {
            if (other == null)
                return true;
            if (outcome != other.outcome)
                return outcome == GameOutcome.Win;
            if (!score.Equals(other.score))
                return score > other.score;
            return daysPlayed > other.daysPlayed;
        }
    }
}
