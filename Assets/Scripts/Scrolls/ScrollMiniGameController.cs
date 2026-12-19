using System;
using UnityEngine;

namespace Scrolls
{
    public enum ScrollMiniGameState
    {
        Writing,
        Finished
    }

    /// <summary>
    /// Runs the whole minigame: Writing, then Finished.
    /// The main game listens to Finished to go on with the night, and calls Prepare before the next time.
    /// It doesn't count days, because the main game does that.
    /// </summary>
    public class ScrollMiniGameController : MonoBehaviour
    {
        [Header("Parts of the prefab")]
        [SerializeField] private ScrollParty party;
        [SerializeField] private ScrollDrawer drawer;

        /// <summary>The player put the scrolls away and goes to sleep.</summary>
        public event Action Finished;

        public ScrollMiniGameState State { get; private set; } = ScrollMiniGameState.Writing;

        /// <summary>Empties the paper and all the scrolls, so the player can write again.</summary>
        public void Prepare()
        {
            drawer.Clear();
            party.ClearScrolls();
            State = ScrollMiniGameState.Writing;
        }

        /// <summary>Ends the minigame. The scrolls keep their spells, so the main game can still read them.</summary>
        public void Finish()
        {
            if (State != ScrollMiniGameState.Writing)
                return;

            State = ScrollMiniGameState.Finished;
            Finished?.Invoke();
        }
    }
}
