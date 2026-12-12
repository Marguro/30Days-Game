using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Upgrades
{
    /// <summary>
    /// The Upgrade button and its window. The window shows the kitchen level and the coins,
    /// and buys the next level. It only uses the assets, so it doesn't need to know the minigame.
    /// </summary>
    public class UpgradeUI : MonoBehaviour
    {
        [Header("Data")]
        [SerializeField] private KitchenProgress progress;
        [SerializeField] private Wallet wallet;
        [Tooltip("Shown after the energy, so the player knows what energy is for.")]
        [SerializeField] private string energyNote = "1 pot = 1 Energy";

        [Header("Keys")]
        [SerializeField] private Key closeKey = Key.Escape;

        [Header("Button")]
        [SerializeField] private Button openButton;
        [Tooltip("The button hides while any of these is showing, like the minigame's cooking screen. Set it in the scene.")]
        [SerializeField] private List<GameObject> hideWhileShowing = new List<GameObject>();

        [Header("Window")]
        [SerializeField] private GameObject window;
        [SerializeField] private TMP_Text energyText;
        [SerializeField] private Button buyButton;
        [SerializeField] private TMP_Text buyNameText;
        [Tooltip("The part of the buy button after the name: the new energy and the price. Hidden at the max level.")]
        [SerializeField] private GameObject buyDetails;
        [SerializeField] private TMP_Text buyEnergyText;
        [SerializeField] private TMP_Text buyPriceText;
        [SerializeField] private TMP_Text coinsText;
        [SerializeField] private Button closeButton;
        [Tooltip("The dark area around the window. Tapping it closes the window.")]
        [SerializeField] private Button shade;

        public bool IsOpen => window.activeSelf;

        private void Awake()
        {
            openButton.onClick.AddListener(Open);
            buyButton.onClick.AddListener(Buy);
            closeButton.onClick.AddListener(Close);
            shade.onClick.AddListener(Close);

            Close();
        }

        private void OnEnable()
        {
            progress.Changed += Refresh;
            wallet.Changed += Refresh;
            Refresh();
        }

        private void OnDisable()
        {
            progress.Changed -= Refresh;
            wallet.Changed -= Refresh;
        }

        private void Update()
        {
            bool isHidden = hideWhileShowing.Any(other => other != null && other.activeInHierarchy);
            if (isHidden && IsOpen)
                Close();

            openButton.gameObject.SetActive(!isHidden && !IsOpen);

            // A phone has no keyboard.
            Keyboard keyboard = Keyboard.current;
            if (IsOpen && keyboard != null && keyboard[closeKey].wasPressedThisFrame)
                Close();
        }

        public void Open()
        {
            window.SetActive(true);
            Refresh();
        }

        public void Close()
        {
            window.SetActive(false);
        }

        private void Buy()
        {
            progress.TryBuyNext(wallet);
        }

        private void Refresh()
        {
            KitchenLevel current = progress.Current;
            KitchenLevel next = progress.Next;

            energyText.text = $"Energy per day: <b>{current.maxEnergy}</b>  (level {progress.Level}/{progress.MaxLevel})  ·  {energyNote}";
            coinsText.text = wallet.Coins.ToString();

            buyNameText.text = next != null ? next.name : "Max level";
            buyDetails.SetActive(next != null);
            buyButton.interactable = progress.CanBuyNext(wallet);

            if (next == null)
                return;

            buyEnergyText.text = $"Energy {next.maxEnergy}";
            buyPriceText.text = next.price.ToString();
        }
    }
}
