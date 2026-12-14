using ThirtyDays.Core;
using ThirtyDays.Flow;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ThirtyDays.UI
{
    /// <summary>The one main button: its label and effect follow the current phase.</summary>
    public class PhaseActionView : ScreenView
    {
        [SerializeField] private Button button;
        [SerializeField] private TMP_Text label;

        private DayPhase shown;

        private void Awake() => button.onClick.AddListener(() => game.AdvancePhase(shown));

        protected override bool IsVisible(GameState state) => state == GameState.Playing;

        protected override void Draw()
        {
            shown = game.Session.Days.Phase;
            label.text = game.Config.Phase(shown).actionLabel;
        }
    }
}
