using ThirtyDays.Flow;
using UnityEngine;

namespace ThirtyDays.UI
{
    /// <summary>
    /// Base of every view: redraws when the game state, the run or its data changes.
    /// Views only read the game and send requests to the GameManager.
    /// The object with this component must stay active; hide its <see cref="content"/> instead.
    /// </summary>
    public abstract class ScreenView : MonoBehaviour
    {
        [SerializeField] protected GameManager game;
        [SerializeField] protected GameObject content;

        private Core.GameSession watched;

        protected virtual void OnEnable()
        {
            game.StateChanged += OnStateChanged;
            game.SessionChanged += OnSessionChanged;
            OnSessionChanged();
        }

        protected virtual void OnDisable()
        {
            game.StateChanged -= OnStateChanged;
            game.SessionChanged -= OnSessionChanged;
            Watch(null);
        }

        // Start runs after every Awake, so the first draw can safely read the save files.
        protected virtual void Start() => Redraw();

        /// <summary>Is this view shown in this state?</summary>
        protected abstract bool IsVisible(GameState state);

        /// <summary>Fill the widgets. Only called while visible.</summary>
        protected abstract void Draw();

        private void OnStateChanged(GameState state) => Redraw();

        private void OnSessionChanged()
        {
            bool replaced = game.Session != watched;
            Watch(game.Session);
            if (replaced)
                OnRunReplaced();

            if (didStart)
                Redraw();
        }

        /// <summary>Another run is now being played, or none. Windows that were open for the old one close here.</summary>
        protected virtual void OnRunReplaced()
        {
        }

        private void Watch(Core.GameSession session)
        {
            if (watched != null)
                watched.Changed -= Redraw;

            watched = session;

            if (watched != null)
                watched.Changed += Redraw;
        }

        /// <summary>Draws again now. Views call it when something other than the game changes, such as opening a window.</summary>
        protected void Redraw()
        {
            bool visible = IsVisible(game.State);
            content.SetActive(visible);
            if (visible)
                Draw();
        }
    }
}
