using System;
using System.Collections.Generic;
using ThirtyDays.Core;
using ThirtyDays.Events;
using ThirtyDays.Save;
using UnityEngine;
using UnityEngine.UI;

namespace ThirtyDays.Flow
{
    public enum GameState
    {
        MainMenu,
        Initializing,
        Loading,
        Playing,
        GameOver,
        Ending
    }
    
    /// <summary>
    /// The way in for a victory. The future event system calls it; nothing else knows what winning needs.
    /// </summary>
    public interface IEndingSink
    {
        /// <summary>Ends the run as won. False if no run is being played.</summary>
        bool RequestEnding(string endingId);
    }

    /// <summary>
    /// Coordinates the life of the game: menu, new run, continue, end of run and saving.
    /// Gameplay rules live in GameSession and its systems, not here.
    /// </summary>
    public class GameManager : MonoBehaviour, IEndingSink
    {
        [SerializeField] private Button debugRep;
        /// <summary>Tests point this at a temporary folder so they never touch the player's save.</summary>
        internal static string SaveDirectoryOverride;

        [SerializeField] private GameConfig config;

        private static readonly Dictionary<GameState, GameState[]> Allowed = new Dictionary<GameState, GameState[]>
        {
            { GameState.MainMenu, new[] { GameState.Initializing, GameState.Loading } },
            { GameState.Initializing, new[] { GameState.Playing } },
            { GameState.Loading, new[] { GameState.Playing, GameState.MainMenu } },
            { GameState.Playing, new[] { GameState.GameOver, GameState.Ending, GameState.MainMenu } },
            { GameState.GameOver, new[] { GameState.MainMenu, GameState.Initializing } },
            { GameState.Ending, new[] { GameState.MainMenu, GameState.Initializing } }
        };

        private SaveManager saves;
        private bool needsSave;
        private float lastAdvance = float.NegativeInfinity;

        /// <summary>
        /// While true the customers' time stands still, as in the web prototype when a window is open.
        /// Set by the window that wants it, and reset whenever the game state changes.
        /// </summary>
        public bool ShopPaused { get; set; }

        public GameState State { get; private set; } = GameState.MainMenu;
        public GameConfig Config => config;

        /// <summary>The run being played or just finished. Null in the main menu.</summary>
        public GameSession Session { get; private set; }

        /// <summary>The result of the run that just ended. Null otherwise.</summary>
        public GameResult Result { get; private set; }

        /// <summary>The story events of the current run. Null in the main menu.</summary>
        public EventRunner Events { get; private set; }

        public event Action<GameState> StateChanged;
        /// <summary>A run was started or loaded, or the run was left.</summary>
        public event Action SessionChanged;
        public event Action<string> Message;


        private readonly Dictionary<string, Action> activityHandlers = new Dictionary<string, Action>();

        /// <summary>
        /// A window or system says what happens when an activity is done, for example the town map for "town".
        /// An activity without a handler only pays its energy. Pass null to remove the handler.
        /// </summary>
        public void SetActivityHandler(string activityId, Action handler)
        {
            if (handler == null)
                activityHandlers.Remove(activityId);
            else
                activityHandlers[activityId] = handler;
        }

        public bool HasActivityHandler(string activityId) => activityHandlers.ContainsKey(activityId);
        public GameResult Best => saves.LoadBest();
        public bool CanContinue => saves.CanContinue();

        private void Awake()
        {
            saves = new SaveManager(SaveDirectoryOverride ?? Application.persistentDataPath, config);
        }

        // Events run here, after the input of this frame, never in the middle of a transition.
        private void LateUpdate()
        {
            if (State == GameState.Playing && Events.Process())
                needsSave = true;

            SaveIfNeeded();
        }

        // The customers' clock. A window that stops the shop sets ShopPaused.
        private void Update()
        {
            if (State == GameState.Playing && !ShopPaused)
                Session.Customers.Tick(Time.deltaTime);
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused)
                SaveIfNeeded();
        }

        private void OnApplicationQuit() => SaveIfNeeded();

        private void OnDestroy() => SaveIfNeeded();

        public bool NewGame()
        {
            // An unreadable or newer save is copied before the new run writes over it.
            LoadStatus old = saves.LoadRun(out _);
            if (!TrySetState(GameState.Initializing))
                return false;

            if (old == LoadStatus.Corrupted || old == LoadStatus.Incompatible)
                saves.KeepUnreadableRun();

            saves.DeleteRun();
            Attach(new GameSession(RunState.CreateNew(config), config), true);
            TrySetState(GameState.Playing);
            needsSave = true;
            SaveIfNeeded();
            return true;
        }

        public bool ContinueGame()
        {
            if (!TrySetState(GameState.Loading))
                return false;

            LoadStatus status = saves.LoadRun(out RunState run);
            if (run == null)
            {
                TrySetState(GameState.MainMenu);
                Show(status == LoadStatus.Incompatible
                    ? "เซฟนี้มาจากเกมเวอร์ชันใหม่กว่า"
                    : status == LoadStatus.Missing ? "ไม่มีเกมที่บันทึกไว้" : "ไฟล์เซฟเสียหาย กรุณาเริ่มเกมใหม่");
                return false;
            }

            Attach(new GameSession(run, config), false);
            TrySetState(GameState.Playing);
            if (status == LoadStatus.Recovered)
                Show("กู้คืนจากไฟล์สำรอง");

            // A run that was already lost must not be left without a result screen.
            if (run.Reputation <= 0 || !run.Active)
                EndRun(GameOutcome.Lose, "");

            return true;
        }

        public bool ReturnToMenu()
        {
            SaveIfNeeded();
            if (!TrySetState(GameState.MainMenu))
                return false;

            Session = null;
            Events = null;
            Result = null;
            SessionChanged?.Invoke();
            return true;
        }

        /// <summary>Ends the phase the caller is looking at.</summary>
        public bool AdvancePhase(DayPhase expected)
        {
            if (State != GameState.Playing || Time.unscaledTime - lastAdvance < config.advanceCooldownSeconds)
                return false;

            if (!Session.Days.TryCompletePhase(expected, out string reason))
            {
                Show(reason);
                return false;
            }

            lastAdvance = Time.unscaledTime;
            return true;
        }

        /// <summary>Does an activity if the phase and energy allow it, and explains if they don't.</summary>
        public bool PerformActivity(string activityId)
        {
            if (State != GameState.Playing)
                return false;

            bool done = Session.TryPerform(activityId, out string message);
            Show(message);

            if (done && activityHandlers.TryGetValue(activityId, out Action handler))
                handler();

            return done;
        }

        public bool RequestEnding(string endingId)
        {
            // Defeat comes first: a run with no reputation left can't be won.
            if (State != GameState.Playing || Session.Economy.Reputation <= 0)
                return false;

            EndRun(GameOutcome.Win, endingId);
            return true;
        }

        public void Show(string message)
        {
            if (!string.IsNullOrEmpty(message))
                Message?.Invoke(message);
        }

        private void Attach(GameSession session, bool isNewRun)
        {
            Session = session;
            Result = null;
            needsSave = false;
            lastAdvance = float.NegativeInfinity;

            // The old session is dropped with its subscribers, so nothing needs to be unsubscribed.
            session.Changed += () => needsSave |= ReferenceEquals(Session, session);
            session.Economy.ReputationDepleted += () =>
            {
                if (ReferenceEquals(Session, session) && State == GameState.Playing)
                    EndRun(GameOutcome.Lose, "");
            };

            session.Customers.Closed += summary =>
            {
                if (ReferenceEquals(Session, session))
                    Show(summary.ToText());
            };

            Events = new EventRunner(session, config.events, this, Show, isNewRun);
            SessionChanged?.Invoke();
        }

        private void EndRun(GameOutcome outcome, string endingId)
        {
            Session.End();
            Result = GameResult.From(Session.State, config, outcome, endingId);
            saves.SubmitResult(Result);

            // A finished run can't be continued.
            saves.DeleteRun();
            needsSave = false;

            TrySetState(outcome == GameOutcome.Win ? GameState.Ending : GameState.GameOver);
        }

        private void SaveIfNeeded()
        {
            if (!needsSave || State != GameState.Playing)
                return;

            // Stays true when writing fails, so it is tried again.
            needsSave = !saves.SaveRun(Session.State);
        }

        private bool TrySetState(GameState next)
        {
            if (Array.IndexOf(Allowed[State], next) < 0)
                return false;

            State = next;
            ShopPaused = false;
            StateChanged?.Invoke(next);
            return true;
        }
    }
}
