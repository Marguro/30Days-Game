using System;
using UnityEngine;

namespace Upgrades
{
    /// <summary>
    /// The player's coins. It is an asset, so anything can use it without a link in the scene:
    /// the shop can add coins, and the upgrade window can spend them.
    /// It starts again with Start Coins every time the game starts.
    /// </summary>
    [CreateAssetMenu(fileName = "Wallet", menuName = "Scriptable Objects/Wallet")]
    public class Wallet : ScriptableObject
    {
        [Tooltip("The coins the player has when the game starts.")]
        [SerializeField, Min(0)] private int startCoins = 150;

        // Not saved in the asset, so playing never changes the file.
        [NonSerialized] private bool hasStarted;
        [SerializeField] private int coins;

        public int Coins
        {
            get
            {
                StartIfNeeded();
                return coins;
            }
        }

        /// <summary>The coins went up or down.</summary>
        public event Action Changed;

        public bool Has(int amount)
        {
            return Coins >= amount;
        }

        public void Add(int amount)
        {
            StartIfNeeded();
            coins += amount;
            Changed?.Invoke();
        }

        /// <summary>Pays some coins. False, and nothing is paid, if there aren't enough.</summary>
        public bool TrySpend(int amount)
        {
            if (!Has(amount))
                return false;

            coins -= amount;
            Changed?.Invoke();
            return true;
        }

        /// <summary>For testing: select the asset while playing, then right-click its title.</summary>
        [ContextMenu("Add 100 Coins")]
        private void AddTestCoins()
        {
            Add(100);
        }

        private void StartIfNeeded()
        {
            if (hasStarted)
                return;

            hasStarted = true;
            coins = startCoins;
        }

#if UNITY_EDITOR
        // Unity keeps an asset in memory between two tests, so start again each time Play is pressed.
        private void OnEnable()
        {
            UnityEditor.EditorApplication.playModeStateChanged -= OnPlayModeChanged;
            UnityEditor.EditorApplication.playModeStateChanged += OnPlayModeChanged;
        }

        private void OnPlayModeChanged(UnityEditor.PlayModeStateChange change)
        {
            if (change == UnityEditor.PlayModeStateChange.ExitingEditMode)
                hasStarted = false;
        }
#endif
    }
}
