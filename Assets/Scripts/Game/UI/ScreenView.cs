using ThirtyDays.Flow;
using ThirtyDays.Presentation;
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

        // A screen change closes at once, so nothing from the old screen lingers over the new one.
        private void OnStateChanged(GameState state) => Refresh(closeInstantly: true);

        /// <summary>True when something else covers the change, so this view's own fade would only be in the way.</summary>
        protected virtual bool SwitchesInstantly => false;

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
        protected void Redraw() => Refresh(closeInstantly: false);

        private void Refresh(bool closeInstantly)
        {
            bool visible = IsVisible(game.State);
            if (content.TryGetComponent(out PanelTransition transition))
                transition.Show(visible, SwitchesInstantly || !visible && closeInstantly);
            else
                content.SetActive(visible);

            OnVisibility(visible);
            if (visible)
                Draw();
        }

        /// <summary>Called at every redraw, also while hidden, for views with things outside their content.</summary>
        protected virtual void OnVisibility(bool visible)
        {
        }
    }
}
