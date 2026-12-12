using System;
using UnityEngine;

namespace PlayerEnergy
{
    /// <summary>
    /// The player's energy. It is an asset, like the Wallet, so anything can use it without a link in the scene:
    /// the pot spends it, the kitchen upgrade raises the max, and a day system can call Refill() when a new day starts.
    /// It starts again full every time the game starts.
    /// </summary>
    [CreateAssetMenu(fileName = "Energy", menuName = "Scriptable Objects/Energy")]
    public class Energy : ScriptableObject
    {
        [Tooltip("The most energy when the game starts. The kitchen level can change it while playing.")]
        [SerializeField, Min(1)] private int startMax = 6;

        [Header("While playing (starts again when Play starts)")]
        [SerializeField, Min(1)] private int max = 6;
        [SerializeField, Min(0)] private int current = 6;

        [NonSerialized] private bool hasStarted;

        public int Max
        {
            get
            {
                StartIfNeeded();
                return max;
            }
        }

        public int Current
        {
            get
            {
                StartIfNeeded();
                return current;
            }
        }

        /// <summary>The energy went up or down.</summary>
        public event Action Changed;

        public bool Has(int amount)
        {
            return Current >= amount;
        }

        /// <summary>Uses some energy. False, and nothing is used, if there isn't enough.</summary>
        public bool TrySpend(int amount)
        {
            if (!Has(amount))
                return false;

            current -= amount;
            Changed?.Invoke();
            return true;
        }

        /// <summary>Gives some energy back, but never more than Max.</summary>
        public void Add(int amount)
        {
            StartIfNeeded();
            current = Mathf.Min(current + amount, max);
            Changed?.Invoke();
        }

        /// <summary>Changes the most energy. When it goes up, the player also gets the extra energy, so 6/6 becomes 9/9.</summary>
        public void SetMax(int newMax)
        {
            StartIfNeeded();
            newMax = Mathf.Max(1, newMax);
            if (newMax == max)
                return;

            current = Mathf.Clamp(current + newMax - max, 0, newMax);
            max = newMax;
            Changed?.Invoke();
        }

        /// <summary>Fills the energy up. Call it when a new day starts.
        /// To test it: select the asset while playing, then right-click its title.</summary>
        [ContextMenu("Refill")]
        public void Refill()
        {
            StartIfNeeded();
            current = max;
            Changed?.Invoke();
        }

        private void StartIfNeeded()
        {
            if (hasStarted)
                return;

            hasStarted = true;
            max = startMax;
            current = startMax;
        }

        // Runs when a value changes in the Inspector, so the UI follows it while playing.
        private void OnValidate()
        {
            current = Mathf.Min(current, max);
            Changed?.Invoke();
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
