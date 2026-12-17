using System.Collections.Generic;
using ThirtyDays.Core;
using ThirtyDays.Flow;
using ThirtyDays.Presentation;
using ThirtyDays.Town;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace ThirtyDays.UI
{
    /// <summary>
    /// The town map: one button per vendor in GameConfig.vendors, placed by the vendor's map position, each showing
    /// the closeness. Pressing one goes into that stall. It opens when the "town" activity is done (the activity
    /// button, or M), and closing it goes back to the shop. Esc leaves a stall first and then the map.
    /// </summary>
    public class TownMapView : ScreenView
    {
        [SerializeField] private StallPanelView stall;
        [SerializeField] private RectTransform buttonArea;
        [SerializeField] private Button buttonTemplate;
        [SerializeField] private Button closeButton;
        [SerializeField] private PopUpBook book;
        [Tooltip("The town drawn behind the map.")]
        [SerializeField] private TownScene town;
        [Tooltip("The shop's UI, hidden while the player is in town.")]
        [SerializeField] private GameObject[] hideWhileOpen;

        private readonly List<Button> buttons = new List<Button>();
        private bool isOpen;
        private bool covering;

        private void Awake()
        {
            buttonTemplate.gameObject.SetActive(false);
            foreach (VendorDefinition vendor in game.Config.vendors)
            {
                Button button = Instantiate(buttonTemplate, buttonArea);
                button.gameObject.name = vendor.id;
                button.gameObject.SetActive(true);

                var rect = (RectTransform)button.transform;
                rect.anchorMin = rect.anchorMax = vendor.mapPosition;
                rect.pivot = new Vector2(0.5f, 0.5f);
                rect.anchoredPosition = Vector2.zero;

                VendorDefinition chosen = vendor;
                button.onClick.AddListener(() => book.EnterStall(() => stall.Open(chosen)));
                buttons.Add(button);
            }

            closeButton.onClick.AddListener(() => book.LeaveTown(Close));
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            stall.Opened += Redraw;
            stall.Closed += Redraw;
            game.SetActivityHandler(TownSystem.ActivityId, Open);
        }

        protected override void OnDisable()
        {
            game.SetActivityHandler(TownSystem.ActivityId, null);
            stall.Opened -= Redraw;
            stall.Closed -= Redraw;
            base.OnDisable();
        }

        private void Update()
        {
            if (game.State != GameState.Playing)
            {
                isOpen = false;
                return;
            }

            Keyboard keyboard = Keyboard.current;
            if (keyboard == null || game.ModalOpen || book.IsTurning)
                return;

            // M does what the activity button does, with the same checks and the same messages.
            if (!isOpen)
            {
                if (keyboard.mKey.wasPressedThisFrame && !game.ShopPaused)
                    game.PerformActivity(TownSystem.ActivityId);

                return;
            }

            if (keyboard.escapeKey.wasPressedThisFrame)
            {
                if (stall.IsOpen)
                    book.LeaveStall(stall.Close);
                else
                    book.LeaveTown(Close);
            }
        }

        // The map is only shown while no stall is open: a stall takes the whole screen.
        protected override bool IsVisible(GameState state) => state == GameState.Playing && isOpen && !stall.IsOpen;

        protected override bool SwitchesInstantly => stall.IsOpen || book.IsSwapping;

        // The town and the shop's buttons live outside this view. A stall takes over both while it is open.
        protected override void OnVisibility(bool visible)
        {
            if (visible)
            {
                town.Show(game.Config.vendors, SwitchesInstantly);
                CoverShop(true);
                return;
            }

            town.Hide(SwitchesInstantly || game.State != GameState.Playing);
            if (covering && !stall.IsOpen)
                CoverShop(false);
        }

        private void CoverShop(bool cover)
        {
            covering = cover;
            foreach (GameObject each in hideWhileOpen)
                each.SetActive(!cover);
        }

        protected override void Draw()
        {
            for (int i = 0; i < buttons.Count; i++)
            {
                VendorDefinition vendor = game.Config.vendors[i];
                int closeness = game.Session.Town.Affinity(vendor.id);
                buttons[i].GetComponentInChildren<TMP_Text>().text =
                    $"{vendor.mapIcon} {vendor.npcName}\nสนิท {closeness}/{game.Config.maxAffinity}";
            }
        }

        protected override void OnRunReplaced() => isOpen = false;

        private void Open() => book.EnterTown(() =>
        {
            isOpen = true;
            Redraw();
        });

        private void Close()
        {
            isOpen = false;
            Redraw();
        }
    }
}
