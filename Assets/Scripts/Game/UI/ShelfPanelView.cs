using System.Collections.Generic;
using ThirtyDays.Core;
using ThirtyDays.Flow;
using ThirtyDays.Presentation;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace ThirtyDays.UI
{
    /// <summary>
    /// The shelf window: move goods from the warehouse to the shelf, fill the shelf, and buy a bigger shop.
    /// It shows the run and sends requests to ShopSystem, which decides. Refusals are shown as a message.
    /// One row per product in GameConfig.products; rows with nothing in the warehouse or on the shelf are hidden.
    /// </summary>
    public class ShelfPanelView : ScreenView
    {
        [SerializeField] private Button openButton;
        [SerializeField] private Button closeButton;
        [SerializeField] private Button fillAllButton;
        [SerializeField] private Button upgradeButton;
        [SerializeField] private TMP_Text titleText;
        [SerializeField] private TMP_Text emptyText;
        [SerializeField] private TMP_Text upgradeText;
        [SerializeField] private TMP_Text upgradeButtonText;
        [SerializeField] private Transform rowArea;
        [SerializeField] private ShelfRowView rowTemplate;

        private readonly List<ShelfRowView> rows = new List<ShelfRowView>();
        [SerializeField] private RowEntrance entrance;
        [SerializeField] private ItemFlyer flyer;
        [SerializeField] private VfxPlayer vfx;

        private bool isOpen;
        // The window has just opened: its rows come in, and nothing in them counts as a change.
        private bool entering;

        private void Awake()
        {
            rowTemplate.gameObject.SetActive(false);
            for (int i = 0; i < game.Config.products.Count; i++)
            {
                ShelfRowView row = Instantiate(rowTemplate, rowArea);
                row.gameObject.name = game.Config.products[i].id;

                string id = game.Config.products[i].id;
                row.MoveRequested += amount => Move(id, amount);
                rows.Add(row);
            }

            openButton.onClick.AddListener(Open);
            closeButton.onClick.AddListener(Close);
            fillAllButton.onClick.AddListener(() =>
            {
                ShopSystem shop = game.Session.Shop;
                var before = new int[rows.Count];
                for (int i = 0; i < rows.Count; i++)
                    before[i] = shop.OnShelf(game.Config.products[i].id);

                shop.StockAll(out string message);
                for (int i = 0; i < rows.Count; i++)
                {
                    if (shop.OnShelf(game.Config.products[i].id) > before[i])
                        ShowMove(i, toShelf: true);
                }

                game.Show(message);
            });
            upgradeButton.onClick.AddListener(() =>
            {
                if (game.Session.Shop.TryUpgrade(out string message))
                    vfx.Play("sparkle", titleText.rectTransform);

                game.Show(message);
            });
        }

        private void Update()
        {
            if (!isOpen)
                return;

            if (game.State != GameState.Playing
                || !game.ModalOpen && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
                Close();
        }

        protected override bool IsVisible(GameState state) => state == GameState.Playing && isOpen;

        protected override void Draw()
        {
            ShopSystem shop = game.Session.Shop;
            titleText.text = $"📦 ชั้นวาง {shop.Used}/{shop.Capacity}";

            int shown = 0;
            for (int i = 0; i < rows.Count; i++)
            {
                ProductDefinition product = game.Config.products[i];
                int inStorage = shop.InStorage(product.id);
                int onShelf = shop.OnShelf(product.id);
                bool visible = inStorage > 0 || onShelf > 0;

                rows[i].gameObject.SetActive(visible);
                if (visible)
                {
                    rows[i].Show(product, inStorage, onShelf, quiet: entering);
                    shown++;
                }
            }

            emptyText.gameObject.SetActive(shown == 0);
            if (entering)
            {
                entering = false;
                entrance.Play();
            }
            fillAllButton.interactable = shop.Free > 0;

            upgradeText.text = $"ระดับร้าน {shop.Level}/{game.Config.MaxShopLevel} · ชั้นวางจุได้ {shop.Capacity} ช่อง";
            upgradeButton.interactable = !shop.IsMaxLevel && game.Session.Economy.Money >= shop.UpgradeCost;
            upgradeButtonText.text = shop.IsMaxLevel
                ? "ร้านใหญ่สุดแล้ว"
                : $"ขยายร้าน ({shop.UpgradeCost} 💰)";
        }

        protected override void OnRunReplaced() => isOpen = false;

        private void Open()
        {
            if (game.State != GameState.Playing)
                return;

            if (!game.Session.Shop.CanStock(out string message))
            {
                game.Show(message);
                return;
            }

            isOpen = true;
            entering = true;
            game.ShopPaused = true; // customers wait while the shelf is being arranged
            Redraw();
        }

        private void Close()
        {
            isOpen = false;
            game.ShopPaused = false;
            Redraw();
        }

        // A refusal always has a message; a success may too ("เติมชั้น +4").
        private void Move(string productId, int amount)
        {
            ShopSystem shop = game.Session.Shop;
            int before = shop.OnShelf(productId);
            string message;
            if (amount > 0)
                shop.TryStock(productId, amount, out message);
            else
                shop.TryUnstock(productId, -amount, out message);

            if (shop.OnShelf(productId) != before)
                ShowMove(game.Config.products.FindIndex(product => product.id == productId), toShelf: amount > 0);

            game.Show(message);
        }

        // The goods have moved already; this shows which way they went. The title holds the shelf's count.
        private void ShowMove(int row, bool toShelf)
        {
            var icon = rows[row].Icon;
            RectTransform count = titleText.rectTransform, own = icon.rectTransform;
            flyer.Fly(icon, toShelf ? own : count, toShelf ? count : own);
        }
    }
}
