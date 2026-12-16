using System;
using System.Collections.Generic;
using System.Collections.Generic;
using System.IO;
using ThirtyDays.Core;
using UnityEngine;

namespace ThirtyDays.Save
{
    public enum LoadStatus
    {
        Ok,
        /// <summary>The main file was bad; the backup was used.</summary>
        Recovered,
        Missing,
        Corrupted,
        /// <summary>Written by a newer version of the game.</summary>
        Incompatible
    }

    [Serializable]
    internal class RunFile
    {
        public int version;
        /// <summary>UTC ticks. 0 in saves from before slots.</summary>
        public long savedAt;
        public RunState run;
    }

    [Serializable]
    internal class RecordsFile
    {
        public int version;
        public GameResult best;
    }

    /// <summary>
    /// Persistence of the save slots and, separately, of the permanent records.
    /// Slot 0 is the autosave of the run being played; the others are saved by the player.
    /// No gameplay class touches files: it only fills RunState.
    /// </summary>
    public class SaveManager
    {
        /// <summary>Raise it when the meaning of saved data changes, and convert older files in <see cref="Migrate"/>.</summary>
        public const int Version = 1;

        public const int AutoSlot = 0;

        private readonly GameConfig config;
        private readonly string directory;
        private readonly SaveService records;
        private readonly Dictionary<int, SaveService> files = new Dictionary<int, SaveService>();
        // What the slot list shows, read from disk once and forgotten when that slot is written or deleted.
        private readonly Dictionary<int, SaveSlotInfo> infos = new Dictionary<int, SaveSlotInfo>();

        public SaveManager(string directory, GameConfig config)
        {
            this.config = config;
            this.directory = directory;
            records = new SaveService(Path.Combine(directory, "records.json"));
        }

        // The autosave keeps the name the game has always used, so a run saved before slots carries on.
        private SaveService File(int slot)
        {
            if (!files.TryGetValue(slot, out SaveService file))
            {
                string name = slot == AutoSlot ? "run.json" : $"slot{slot}.json";
                files[slot] = file = new SaveService(Path.Combine(directory, name));
            }

            return file;
        }

        public bool Save(int slot, RunState state)
        {
            // A file that can't be loaded is copied before it is written over.
            LoadStatus old = Info(slot).status;
            if (old == LoadStatus.Corrupted || old == LoadStatus.Incompatible)
                File(slot).SetAside(".unreadable");

            infos.Remove(slot);
            var content = new RunFile { version = Version, savedAt = DateTime.UtcNow.Ticks, run = state };
            return File(slot).Write(JsonUtility.ToJson(content));
        }

        public LoadStatus Load(int slot, out RunState state)
        {
            LoadStatus status = Read(slot, out RunFile file);
            state = file?.run;
            return status;
        }

        public SaveSlotInfo Info(int slot)
        {
            if (infos.TryGetValue(slot, out SaveSlotInfo info))
                return info;

            info = new SaveSlotInfo { slot = slot, status = Read(slot, out RunFile file) };
            if (file != null)
            {
                info.day = file.run.Day;
                info.phase = file.run.Phase;
                info.money = file.run.Money;
                info.reputation = file.run.Reputation;
                if (file.savedAt > 0)
                    info.savedAt = new DateTime(file.savedAt, DateTimeKind.Utc).ToLocalTime();
            }

            infos[slot] = info;
            return info;
        }

        public void Delete(int slot)
        {
            infos.Remove(slot);
            File(slot).Delete();
        }

        public bool SaveRun(RunState state) => Save(AutoSlot, state);

        public LoadStatus LoadRun(out RunState state) => Load(AutoSlot, out state);

        public bool CanContinue() => Info(AutoSlot).CanLoad;

        public void DeleteRun() => Delete(AutoSlot);

        // The file is returned only when it can be loaded.
        private LoadStatus Read(int slot, out RunFile file)
        {
            file = null;
            SaveService source = File(slot);
            if (!source.Exists)
                return LoadStatus.Missing;

            LoadStatus main = Parse(source.Read(), out file);
            if (main == LoadStatus.Ok)
                return main;

            // A newer file is not broken: don't fall back to an older one and overwrite it.
            if (main == LoadStatus.Incompatible)
                return main;

            return Parse(source.ReadBackup(), out file) == LoadStatus.Ok ? LoadStatus.Recovered : LoadStatus.Corrupted;
        }

        public GameResult LoadBest() => ReadRecords(records.Read()) ?? ReadRecords(records.ReadBackup());

        /// <summary>Stores the result if it beats the best one. True if it did.</summary>
        public bool SubmitResult(GameResult result)
        {
            if (!result.IsBetterThan(LoadBest()))
                return false;

            records.Write(JsonUtility.ToJson(new RecordsFile { version = Version, best = result }));
            return true;
        }

        private static GameResult ReadRecords(string json)
        {
            RecordsFile file = FromJson<RecordsFile>(json);

            // JsonUtility creates an empty object for a missing field, so check it holds a real result.
            return file != null && file.version > 0 && file.best != null && file.best.daysPlayed > 0 ? file.best : null;
        }

        private LoadStatus Parse(string json, out RunFile result)
        {
            result = null;
            RunFile file = FromJson<RunFile>(json);
            if (file == null || file.version <= 0)
                return LoadStatus.Corrupted;
            if (file.version > Version)
                return LoadStatus.Incompatible;

            Migrate(file);
            if (!IsValid(file.run))
                return LoadStatus.Corrupted;

            Repair(file.run);
            result = file;
            return LoadStatus.Ok;
        }

        private static T FromJson<T>(string json) where T : class
        {
            if (string.IsNullOrWhiteSpace(json))
                return null;

            try
            {
                return JsonUtility.FromJson<T>(json);
            }
            catch (ArgumentException)
            {
                return null;
            }
        }

        // Version 1 is the first format, so there is nothing to convert yet.
        private static void Migrate(RunFile file)
        {
            file.version = Version;
        }

        // Values without which the run can't be trusted.
        private bool IsValid(RunState state) =>
            state != null
            && state.day >= 1
            && Enum.IsDefined(typeof(DayPhase), state.phase)
            && state.money >= 0
            && state.reputation >= 0;

        // Values that can safely be pulled back into range, for example after a balance change.
        private void Repair(RunState state)
        {
            state.reputation = Math.Min(state.reputation, config.maxReputation);
            state.peakReputation = Math.Max(state.peakReputation, state.reputation);
            state.kitchenLevel = Mathf.Clamp(state.kitchenLevel, 1, config.MaxKitchenLevel);
            state.shopLevel = Mathf.Clamp(state.shopLevel, 1, config.MaxShopLevel);
            state.energy = Mathf.Clamp(state.energy, 0, config.MaxEnergy(state.kitchenLevel));

            // Vendors: closeness stays between 0 and the maximum, even if the maximum was lowered.
            state.vendors.RemoveAll(vendor => vendor == null || string.IsNullOrEmpty(vendor.vendorId));
            foreach (VendorRelation vendor in state.vendors)
            {
                vendor.affinity = Mathf.Clamp(vendor.affinity, 0, config.maxAffinity);
                vendor.purchases = Mathf.Max(0, vendor.purchases);
            }

            // Customers: a save from before they existed has none; a save outside Opening has nobody in the shop.
            state.shopDay ??= new ShopDayData();
            state.shopDay.queue ??= new List<CustomerRequest>();
            state.shopDay.inShop ??= new List<ShopCustomer>();
            state.shopDay.queue.RemoveAll(customer => customer == null);
            state.shopDay.inShop.RemoveAll(customer => customer == null || customer.request == null);
            state.shopDay.nextId = Math.Max(1, state.shopDay.nextId);
            if (state.phase != DayPhase.Opening)
            {
                state.shopDay.started = false;
                state.shopDay.queue.Clear();
                state.shopDay.inShop.Clear();
            }
        }
    }
}
