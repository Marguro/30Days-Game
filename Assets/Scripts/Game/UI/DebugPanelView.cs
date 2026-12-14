using ThirtyDays.Flow;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace ThirtyDays.UI
{
    /// <summary>
    /// F1 opens test buttons, in the editor and development builds only. It exists because nothing in the game
    /// changes reputation or buys a kitchen yet. The full debug menu is a separate story (KAN-77).
    /// </summary>
    public class DebugPanelView : MonoBehaviour
    {
        [SerializeField] private GameManager game;
        [SerializeField] private GameObject content;
        [SerializeField] private Button addMoneyButton;
        [SerializeField] private Button loseReputationButton;
        [SerializeField] private Button upgradeKitchenButton;
        [SerializeField] private Button winButton;

        private void Awake()
        {
            content.SetActive(false);
            if (!Debug.isDebugBuild)
            {
                Destroy(gameObject);
                return;
            }

            addMoneyButton.onClick.AddListener(() => game.Session?.Economy.AddMoney(500));
            loseReputationButton.onClick.AddListener(() => game.Session?.Economy.ChangeReputation(-10));
            upgradeKitchenButton.onClick.AddListener(() =>
            {
                if (game.Session != null && !game.Session.Energy.TryUpgradeKitchen(game.Session.Economy))
                    game.Show("อัปเกรดครัวไม่ได้");
            });
            winButton.onClick.AddListener(() => game.RequestEnding("debug"));
        }

        private void Update()
        {
            if (game.State != GameState.Playing)
                content.SetActive(false);
            else if (Keyboard.current != null && Keyboard.current.f1Key.wasPressedThisFrame)
                content.SetActive(!content.activeSelf);
        }
    }
}
