using ThirtyDays.Core;
using ThirtyDays.Flow;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ThirtyDays.UI
{
    public class GameResultView : ScreenView
    {
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text statsText;
        [SerializeField] private TMP_Text bestText;
        [SerializeField] private Button menuButton;
        [SerializeField] private Button newGameButton;

        private void Awake()
        {
            menuButton.onClick.AddListener(() => game.ReturnToMenu());
            newGameButton.onClick.AddListener(() => game.NewGame());
        }

        protected override bool IsVisible(GameState state) => state == GameState.GameOver || state == GameState.Ending;

        protected override void Draw()
        {
            GameResult result = game.Result;
            titleText.text = result.outcome == GameOutcome.Win ? "ชนะ!" : "ปิดกิจการ";
            statsText.text = $"วันที่เล่น: {result.daysPlayed}\n" +
                             $"ผล: {ResultText.Outcome(result)}\n" +
                             $"ระดับร้าน: {result.shopLevel}\n" +
                             $"เกรดร้าน: {result.grade}";
            bestText.text = ResultText.Best(game.Best);
        }
    }
}
