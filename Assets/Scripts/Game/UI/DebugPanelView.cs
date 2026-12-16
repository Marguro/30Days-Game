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
        [SerializeField] private Button testFightButton;
        [Tooltip("A test fight doesn't start over these windows.")]
        [SerializeField] private GameObject[] closeFirst;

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
            testFightButton.onClick.AddListener(TestFight);
        }

        // A practice fight with the party and monsters of the battle config. It pays and costs nothing.
        private void TestFight()
        {
            if (game.Session == null)
                return;

            foreach (GameObject window in closeFirst)
            {
                if (window.activeInHierarchy)
                {
                    game.Show("ปิดหน้าต่างก่อน");
                    return;
                }
            }

            BattleConfig rules = game.Config.battle;
            if (rules == null || !game.Session.Battle.Start(rules.testParty, rules.testMonsters, false, practice: true))
                game.Show("เริ่มต่อสู้ไม่ได้");
            else
                content.SetActive(false);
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
