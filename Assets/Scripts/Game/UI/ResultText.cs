using ThirtyDays.Core;

namespace ThirtyDays.UI
{
    /// <summary>The wording of a result, shared by the menu and the result screen.</summary>
    public static class ResultText
    {
        public static string Outcome(GameResult result) => result.outcome == GameOutcome.Win ? "ชนะ" : "แพ้";

        public static string Best(GameResult best) => best == null
            ? "ยังไม่มีสถิติ"
            : $"สถิติดีที่สุด: {Outcome(best)} · วันที่เล่น {best.daysPlayed} · ร้านระดับ {best.shopLevel} · เกรด {best.grade}";
    }
}
