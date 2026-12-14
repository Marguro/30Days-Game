using System;
using System.Collections.Generic;
using ThirtyDays.Core;
using UnityEngine;

namespace ThirtyDays.Events
{
    /// <summary>The moments at which an event's conditions are checked.</summary>
    [Flags]
    public enum EventTiming
    {
        None = 0,
        DayStart = 1,
        PhaseEntry = 2,
        /// <summary>After money, reputation or energy changes.</summary>
        ValueChanged = 4
    }

    /// <summary>
    /// One story event. Make one with Create ▸ Thirty Days ▸ Game Event and add it to the Events list in GameConfig.
    /// </summary>
    [CreateAssetMenu(fileName = "EVT_000", menuName = "Thirty Days/Game Event")]
    public class GameEvent : ScriptableObject
    {
        [Tooltip("Never change it once players have saves: the history is stored under this ID.")]
        public string id;
        public bool enabled = true;

        [Header("When")]
        public ConditionSet conditions = new ConditionSet();
        public EventTiming timing = EventTiming.PhaseEntry;
        public PhaseMask phases = PhaseMask.Delivery | PhaseMask.Preparation | PhaseMask.Opening |
                                  PhaseMask.EndOfDay | PhaseMask.Night;
        [Tooltip("Higher goes first. Equal priority goes by ID.")]
        public int priority = 100;

        [Header("How often")]
        public bool repeatable;
        [Tooltip("Days before it can happen again. A repeatable event never happens twice in one day.")]
        [Min(1)] public int cooldownDays = 1;
        [Tooltip("The last day it can happen. 0: it waits as long as it takes.")]
        [Min(0)] public int lastDay;

        [Header("What happens")]
        [TextArea] public string message;
        public List<string> flagsToSet = new List<string>();
        public int moneyChange;
        public int reputationChange;
        [Tooltip("Starts a countdown of this many days, shown in the HUD. 0: none.")]
        [Min(0)] public int countdownDays;
        [Tooltip("What is coming, as in \"<label>ในอีก 7 วัน\".")]
        public string countdownLabel = "เหตุการณ์สำคัญ";
        [Tooltip("Ends the run as won.")]
        public bool endsRunAsWin;
        [Tooltip("Which ending. Empty: the event ID.")]
        public string endingId;
    }
}
