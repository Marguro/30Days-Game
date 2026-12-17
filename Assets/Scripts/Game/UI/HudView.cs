using System.Linq;
using ThirtyDays.Core;
using ThirtyDays.Flow;
using ThirtyDays.Presentation;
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
        [Header("Feedback")]
        [SerializeField] private ValuePulse energyPulse;
        [SerializeField] private ValuePulse moneyPulse;
        [SerializeField] private ValuePulse reputationPulse;
        [SerializeField] private BannerView banner;

        // What was last drawn, to announce only what changed during this run.
        private GameSession drawn;
        private int drawnDay, drawnShopLevel;
        private DayPhase drawnPhase;

        private void Awake() => menuButton.onClick.AddListener(() => game.ReturnToMenu());

        protected override bool IsVisible(GameState state) => state == GameState.Playing;

        // Soonest first. A countdown disappears the day after it ends.
        private static string Countdowns(RunState state) => string.Join("\n", state.countdowns
            .Where(c => c.targetDay >= state.Day)
            .OrderBy(c => c.targetDay)
            .Select(c => c.targetDay == state.Day ? $"{c.label}วันนี้" : $"{c.label}ในอีก {c.targetDay - state.Day} วัน"));

        private void Announce(GameSession session)
        {
            if (session.Days.Day != drawnDay)
                banner.Show($"{dayText.text}  ยท  {phaseText.text}");
            else if (session.Days.Phase != drawnPhase)
                banner.Show(phaseText.text);
            else if (session.Shop.Level > drawnShopLevel)
                banner.Show($"⭐ ร้านระดับ {session.Shop.Level}");
        }

        protected override void Draw()
        {
            GameSession session = game.Session;
            dayText.text = $"วันที่ {session.Days.Day}";
            phaseText.text = session.Config.Phase(session.Days.Phase).displayName;
            bool sameRun = session == drawn;
            if (!sameRun)
            {
                energyPulse.Forget();
                moneyPulse.Forget();
                reputationPulse.Forget();
            }

            int most = session.Energy.Max;
            energyPulse.Show(session.Energy.Current, value => $"พลังงาน {value}/{most}");
            moneyPulse.Show(session.Economy.Money, value => $"เงิน {value}");
            reputationPulse.Show(session.Economy.Reputation, value => $"ชื่อเสียง {value}");

            if (sameRun)
                Announce(session);

            drawn = session;
            drawnDay = session.Days.Day;
            drawnPhase = session.Days.Phase;
            drawnShopLevel = session.Shop.Level;
            if (countdownText != null)
                countdownText.text = Countdowns(session.State);
        }
    }
}
