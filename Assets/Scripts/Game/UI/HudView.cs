using System.Linq;
using ThirtyDays.Core;
using ThirtyDays.Flow;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ThirtyDays.UI
{
    /// <summary>Day, phase, energy, money and reputation, plus the way back to the menu.</summary>
    public class HudView : ScreenView
    {
        [SerializeField] private TMP_Text dayText;
        [SerializeField] private TMP_Text phaseText;
        [SerializeField] private TMP_Text energyText;
        [SerializeField] private TMP_Text moneyText;
        [SerializeField] private TMP_Text reputationText;
        [SerializeField] private Button menuButton;
        [SerializeField] private TMP_Text countdownText;

        private void Awake() => menuButton.onClick.AddListener(() => game.ReturnToMenu());

        protected override bool IsVisible(GameState state) => state == GameState.Playing;

        // Soonest first. A countdown disappears the day after it ends.
        private static string Countdowns(RunState state) => string.Join("\n", state.countdowns
            .Where(c => c.targetDay >= state.Day)
            .OrderBy(c => c.targetDay)
            .Select(c => c.targetDay == state.Day ? $"{c.label}วันนี้" : $"{c.label}ในอีก {c.targetDay - state.Day} วัน"));

        protected override void Draw()
        {
            GameSession session = game.Session;
            dayText.text = $"วันที่ {session.Days.Day}";
            phaseText.text = session.Config.Phase(session.Days.Phase).displayName;
            energyText.text = $"พลังงาน {session.Energy.Current}/{session.Energy.Max}";
            moneyText.text = $"เงิน {session.Economy.Money}";
            reputationText.text = $"ชื่อเสียง {session.Economy.Reputation}";
            if (countdownText != null)
                countdownText.text = Countdowns(session.State);
        }
    }
}
