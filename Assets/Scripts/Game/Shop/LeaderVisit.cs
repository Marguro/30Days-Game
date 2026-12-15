using ThirtyDays.Core;
using ThirtyDays.Flow;
using UnityEngine;

namespace ThirtyDays.Shop
{
    /// <summary>
    /// Shows the party leader at the counter during the Delivery phase: walks in when the phase starts and walks
    /// out when it ends. A run loaded in the middle of Delivery shows the leader already standing there.
    /// Only the picture; what the leader says and takes is a separate story.
    /// </summary>
    public class LeaderVisit : MonoBehaviour
    {
        [SerializeField] private GameManager game;
        [SerializeField] private CustomerWalker leader;

        private GameSession watched;

        private void OnEnable()
        {
            game.SessionChanged += OnSessionChanged;
            OnSessionChanged();
        }

        private void OnDisable()
        {
            game.SessionChanged -= OnSessionChanged;
            Watch(null);
        }

        private void OnSessionChanged()
        {
            Watch(game.Session);
            if (watched == null)
                leader.Vanish();
            else if (watched.Days.Phase == DayPhase.Delivery)
                leader.StandAtCounter();
            else
                leader.Vanish();
        }

        private void Watch(GameSession session)
        {
            if (watched != null)
            {
                watched.Days.PhaseEntered -= OnPhaseEntered;
                watched.Days.PhaseExited -= OnPhaseExited;
            }

            watched = session;

            if (watched != null)
            {
                watched.Days.PhaseEntered += OnPhaseEntered;
                watched.Days.PhaseExited += OnPhaseExited;
            }
        }

        private void OnPhaseEntered(DayPhase phase)
        {
            if (phase == DayPhase.Delivery)
                leader.WalkToCounter();
        }

        private void OnPhaseExited(DayPhase phase)
        {
            if (phase == DayPhase.Delivery)
                leader.WalkOut();
        }
    }
}
