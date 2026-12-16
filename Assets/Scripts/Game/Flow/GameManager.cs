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
            { GameState.Playing, new[] { GameState.GameOver, GameState.Ending, GameState.MainMenu, GameState.Loading } },
            { GameState.GameOver, new[] { GameState.MainMenu, GameState.Initializing } },
            { GameState.Ending, new[] { GameState.MainMenu, GameState.Initializing } }
        };

        private SaveManager saves;
        private bool needsSave;
        private float autosaveAt;
        private float lastAdvance = float.NegativeInfinity;

        /// <summary>
        /// While true the customers and the party fight stand still, as in the web prototype when a window is open.
        /// Set by the window that wants it, and reset whenever the game state changes.
        /// </summary>
        public bool ShopPaused { get; set; }

        /// <summary>A window on top of everything is open, so the windows under it ignore the keyboard.</summary>
        public bool ModalOpen { get; set; }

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
        /// <summary>How many slots the player can save to. They are numbered from 1; 0 is the autosave.</summary>
        public int SlotCount => config.manualSaveSlots;
        public SaveSlotInfo Slot(int slot) => saves.Info(slot);

        private void Awake()
        {
            saves = new SaveManager(SaveDirectoryOverride ?? Application.persistentDataPath, config);
        }

        // Events run here, after the input of this frame, never in the middle of a transition.
        private void LateUpdate()
        {
            if (State == GameState.Playing && Events.Process())
                MarkDirty();

            if (needsSave && Time.unscaledTime >= autosaveAt)
                Autosave();
        }

        // The clock of the customers and the fight. A window that stops the shop sets ShopPaused.
        private void Update()
        {
            if (State != GameState.Playing || ShopPaused)
                return;

            Session.Customers.Tick(Time.deltaTime);
            Session.Battle.Tick(Time.deltaTime);
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused)
                Flush();
        }

        private void OnApplicationQuit() => Flush();

        private void OnDestroy() => Flush();

        public bool NewGame()
        {
            if (!TrySetState(GameState.Initializing))
                return false;

            // The old autosave goes. One that can't be loaded stays, and is copied aside when written over.
            if (saves.CanContinue())
                saves.DeleteRun();

            Attach(new GameSession(RunState.CreateNew(config), config), true);
            TrySetState(GameState.Playing);
            Autosave();
            return true;
        }

        /// <summary>Loads the autosave.</summary>
        public bool ContinueGame() => LoadSlot(SaveManager.AutoSlot);

        /// <summary>Loads a slot, from the menu or in the middle of a run. A failed load changes nothing.</summary>
        public bool LoadSlot(int slot)
        {
            if (State != GameState.MainMenu && State != GameState.Playing)
                return false;

            Flush();
            LoadStatus status = saves.Load(slot, out RunState run);
            if (run == null)
            {
                Show(status == LoadStatus.Incompatible
                    ? "เซฟนี้มาจากเกมเวอร์ชันใหม่กว่า"
                    : status == LoadStatus.Missing ? "ไม่มีเกมที่บันทึกไว้" : "ไฟล์เซฟเสียหาย กรุณาเริ่มเกมใหม่");
                return false;
            }

            TrySetState(GameState.Loading);
            Attach(new GameSession(run, config), false);
            TrySetState(GameState.Playing);

            // The loaded run is now the one being played, so "continue" must lead to it.
            if (slot != SaveManager.AutoSlot)
                Autosave();

            if (status == LoadStatus.Recovered)
                Show("กู้คืนจากไฟล์สำรอง");

            // A run that was already lost must not be left without a result screen.
            if (run.Reputation <= 0 || !run.Active)
                EndRun(GameOutcome.Lose, "");

            return true;
        }

        /// <summary>Saves the run being played, as it is now, to one of the player's slots.</summary>
        public bool SaveToSlot(int slot)
        {
            if (State != GameState.Playing || slot < 1 || slot > SlotCount)
                return false;

            bool saved = saves.Save(slot, Session.State);
            Show(saved ? $"บันทึกลงช่อง {slot} แล้ว" : "บันทึกไม่สำเร็จ");
            return saved;
        }

        /// <summary>Deletes a slot. The autosave can't be deleted while its run is being played.</summary>
        public bool DeleteSlot(int slot)
        {
            if (slot == SaveManager.AutoSlot && State == GameState.Playing)
                return false;

            saves.Delete(slot);
            return true;
        }

        public bool ReturnToMenu()
        {
            Flush();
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
            if (State != GameState.Playing || Session.State.battle.active)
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
            session.Changed += () =>
            {
                if (ReferenceEquals(Session, session))
                    MarkDirty();
            };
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

        // The first change starts the wait; later ones ride along with it.
        private void MarkDirty()
        {
            if (!needsSave)
                autosaveAt = Time.unscaledTime + config.autosaveDelaySeconds;

            needsSave = true;
        }

        // Called when the run is about to be left. Customers and fighters move without marking the run changed, so
        // an open shop or a running fight is always written.
        private void Flush()
        {
            if (State == GameState.Playing && (needsSave || Session.Days.Phase == DayPhase.Opening || Session.State.battle.active))
                Autosave();
        }

        private void Autosave()
        {
            if (State != GameState.Playing)
                return;

            // Stays true when writing fails, so it is tried again after the same wait.
            needsSave = !saves.SaveRun(Session.State);
            if (needsSave)
                autosaveAt = Time.unscaledTime + config.autosaveDelaySeconds;
        }

        private bool TrySetState(GameState next)
        {
            if (Array.IndexOf(Allowed[State], next) < 0)
                return false;

            State = next;
            ShopPaused = false;
            ModalOpen = false;
            StateChanged?.Invoke(next);
            return true;
        }
    }
}
