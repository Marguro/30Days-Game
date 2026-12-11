using System;
using UnityEngine;

namespace PlayerEnergy
{
    /// <summary>
    /// The player's energy. It knows nothing about cooking, so anything in the game can use it.
    /// To fill it up, call Refill(). For example, when a new day starts.
    /// </summary>
    public class Energy : MonoBehaviour
    {
        [SerializeField, Min(1)] private int max = 6;

        [Tooltip("How much the player has now. You can change it while playing.")]
        [SerializeField, Min(0)] private int current = 6;

        public int Max => max;
        public int Current => current;

        /// <summary>The energy went up or down.</summary>
        public event Action Changed;

        public bool Has(int amount)
        {
            return current >= amount;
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
            current = Mathf.Min(current + amount, max);
            Changed?.Invoke();
        }

        /// <summary>Right-click this component's title and choose Refill to test it.</summary>
        [ContextMenu("Refill")]
        public void Refill()
        {
            Add(max);
        }

        // Runs when a value changes in the Inspector, so the UI follows it while playing.
        private void OnValidate()
        {
            current = Mathf.Min(current, max);
            Changed?.Invoke();
        }
    }
}
