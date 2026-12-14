using ThirtyDays.Flow;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ThirtyDays.UI
{
    public class MainMenuView : ScreenView
    {
        [SerializeField] private Button continueButton;
        [SerializeField] private Button newGameButton;
        [SerializeField] private TMP_Text bestText;

        private void Awake()
        {
            continueButton.onClick.AddListener(() => game.ContinueGame());
            newGameButton.onClick.AddListener(() => game.NewGame());
        }

        protected override bool IsVisible(GameState state) => state == GameState.MainMenu;

        protected override void Draw()
        {
            continueButton.interactable = game.CanContinue;
            bestText.text = ResultText.Best(game.Best);
        }
    }
}
