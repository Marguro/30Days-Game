using System;
using UnityEngine;

namespace Upgrades
{
    /// <summary>
    /// The level the player's kitchen has now. It is an asset, so the main game and the minigame can both use it
    /// without a link in the scene: the upgrade window changes it, and the kitchen parts read it when they open.
    /// It starts again at Start Level every time the game starts.
    /// </summary>
    [CreateAssetMenu(fileName = "KitchenProgress", menuName = "Scriptable Objects/Kitchen Progress")]
    public class KitchenProgress : ScriptableObject
    {
        [SerializeField] private KitchenLevels levels;

        [Tooltip("The level the player has when the game starts.")]
        [SerializeField, Min(1)] private int startLevel = 1;

        // Not saved in the asset, so playing never changes the file.
        [NonSerialized] private bool hasStarted;
        [NonSerialized] private int level;

        public int Level
        {
            get
            {
                StartIfNeeded();
                return level;
            }
        }

        public int MaxLevel => levels.Count;
        public KitchenLevel Current => levels.Get(Level);

        /// <summary>The level the player can buy next, or null at the max level.</summary>
        public KitchenLevel Next => Level < MaxLevel ? levels.Get(Level + 1) : null;

        /// <summary>The level went up.</summary>
        public event Action Changed;

        public bool CanBuyNext(Wallet wallet)
        {
            return Next != null && wallet.Has(Next.price);
        }

        /// <summary>Pays for the next level and goes up. False, and nothing changes, if the player can't.</summary>
        public bool TryBuyNext(Wallet wallet)
        {
            if (!CanBuyNext(wallet))
                return false;

            wallet.TrySpend(Next.price);
            level++;
            Changed?.Invoke();
            return true;
        }

        /// <summary>The picture of a part at the level now, or null if it keeps its own picture.</summary>
        public Sprite GetLook(KitchenPartName part)
        {
            return levels.GetLook(part, Level);
        }

        /// <summary>For testing: select the asset while playing, then right-click its title.</summary>
        [ContextMenu("Next Level For Free")]
        private void GoUpForFree()
        {
            if (Level >= MaxLevel)
                return;

            level++;
            Changed?.Invoke();
        }

        private void StartIfNeeded()
        {
            if (hasStarted)
                return;

            hasStarted = true;
            level = Mathf.Clamp(startLevel, 1, levels.Count);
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
