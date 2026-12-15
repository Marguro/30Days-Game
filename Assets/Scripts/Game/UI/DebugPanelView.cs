using ThirtyDays.Core;
using ThirtyDays.Flow;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace ThirtyDays.UI
{
    /// <summary>
    /// F1 opens test buttons, in the editor and development builds only. It exists because nothing in the game
    /// changes reputation, buys a kitchen or makes goods yet. The full debug menu is a separate story (KAN-77).
    /// </summary>
    public class DebugPanelView : MonoBehaviour
    {
        [SerializeField] private GameManager game;
        [SerializeField] private GameObject content;
        [SerializeField] private Button addMoneyButton;
        [SerializeField] private Button loseReputationButton;
        [SerializeField] private Button upgradeKitchenButton;
        [SerializeField] private Button winButton;
        [SerializeField] private Button addGoodsButton;

        private int nextProduct;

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
            addGoodsButton.onClick.AddListener(AddGoods);
        }

        // Puts 2 of the next product in the warehouse, as cooking will later. The shelf window moves them to the shelf.
        private void AddGoods()
        {
            if (game.Session == null || game.Config.products.Count == 0)
                return;

            ProductDefinition product = game.Config.products[nextProduct++ % game.Config.products.Count];
            Stacks.Add(game.Session.State.inventory.warehouse, product.id, 2);
            game.Session.MarkChanged();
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
