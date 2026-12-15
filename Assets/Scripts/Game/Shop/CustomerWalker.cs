using System;
using UnityEngine;

namespace ThirtyDays.Shop
{
    public enum WalkerState
    {
        /// <summary>Out of the shop, not drawn.</summary>
        Away,
        Arriving,
        /// <summary>Standing in front of the counter.</summary>
        AtCounter,
        Leaving
    }

    /// <summary>
    /// A visitor that walks in from the entrance, stops in front of the counter and walks out again.
    /// It only moves. What the visitor wants and what happens at the counter belongs to the system that calls it
    /// (the party leader visit now, customers who buy later).
    /// </summary>
    public class CustomerWalker : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer sprite;
        [Tooltip("Where the visitor appears, outside the screen.")]
        [SerializeField] private Transform entrance;
        [Tooltip("Where the visitor stands in front of the counter.")]
        [SerializeField] private Transform counterSpot;
        [Tooltip("Units per second. The web prototype uses 130 px/s in, 150 px/s out.")]
        [SerializeField, Min(0.1f)] private float walkInSpeed = 2.6f;
        [SerializeField, Min(0.1f)] private float walkOutSpeed = 3f;

        public WalkerState State { get; private set; } = WalkerState.Away;

        /// <summary>Reached the spot in front of the counter.</summary>
        public event Action Arrived;
        /// <summary>Walked out of the shop.</summary>
        public event Action Left;

        private void Awake() => Apply(WalkerState.Away);

        /// <summary>Starts walking in. Ignored if already in the shop.</summary>
        public void WalkToCounter()
        {
            if (State != WalkerState.Away && State != WalkerState.Leaving)
                return;

            if (State == WalkerState.Away)
                transform.position = entrance.position;

            Apply(WalkerState.Arriving);
        }

        /// <summary>Starts walking out. Ignored if not in the shop.</summary>
        public void WalkOut()
        {
            if (State == WalkerState.Away || State == WalkerState.Leaving)
                return;

            Apply(WalkerState.Leaving);
        }

        /// <summary>Puts the visitor at the counter now, for a run that is loaded in the middle of a visit.</summary>
        public void StandAtCounter()
        {
            transform.position = counterSpot.position;
            Apply(WalkerState.AtCounter);
        }

        /// <summary>Removes the visitor now, with no walking.</summary>
        public void Vanish() => Apply(WalkerState.Away);

        private void Update()
        {
            if (State == WalkerState.Arriving)
            {
                Step(counterSpot.position, walkInSpeed);
                if (Reached(counterSpot.position))
                {
                    Apply(WalkerState.AtCounter);
                    Arrived?.Invoke();
                }
            }
            else if (State == WalkerState.Leaving)
            {
                Step(entrance.position, walkOutSpeed);
                if (Reached(entrance.position))
                {
                    Apply(WalkerState.Away);
                    Left?.Invoke();
                }
            }
        }

        private void Step(Vector3 target, float speed) =>
            transform.position = Vector3.MoveTowards(transform.position, target, speed * Time.deltaTime);

        private bool Reached(Vector3 target) => (transform.position - target).sqrMagnitude < 0.0001f;

        private void Apply(WalkerState state)
        {
            State = state;
            sprite.enabled = state != WalkerState.Away;
        }
    }
}
