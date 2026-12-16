using System;
using ThirtyDays.Core;

namespace ThirtyDays.Save
{
    /// <summary>What the slot list shows about one save, without handing out the run itself.</summary>
    public class SaveSlotInfo
    {
        public int slot;
        public LoadStatus status;
        public int day;
        public DayPhase phase;
        public int money;
        public int reputation;
        /// <summary>Local time. Null when the slot is empty or the save is from before times were stored.</summary>
        public DateTime? savedAt;

        public bool IsEmpty => status == LoadStatus.Missing;
        public bool CanLoad => status == LoadStatus.Ok || status == LoadStatus.Recovered;
    }
}
