using System;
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
        public RunState run;
    }

    [Serializable]
    internal class RecordsFile
    {
        public int version;
        public GameResult best;
    }

    /// <summary>
    /// Persistence of the current run and, separately, of the permanent records.
    /// No gameplay class touches files: it only fills RunState.
    /// </summary>
    public class SaveManager
    {
        /// <summary>Raise it when the meaning of saved data changes, and convert older files in <see cref="Migrate"/>.</summary>
        public const int Version = 1;

        private readonly GameConfig config;
        private readonly SaveService run;
        private readonly SaveService records;

        public SaveManager(string directory, GameConfig config)
        {
            this.config = config;
            run = new SaveService(Path.Combine(directory, "run.json"));
            records = new SaveService(Path.Combine(directory, "records.json"));
        }

        public bool SaveRun(RunState state) =>
            run.Write(JsonUtility.ToJson(new RunFile { version = Version, run = state }, true));

        public LoadStatus LoadRun(out RunState state)
        {
            state = null;
            if (!run.Exists)
                return LoadStatus.Missing;

            LoadStatus main = Parse(run.Read(), out state);
            if (main == LoadStatus.Ok)
                return main;

            // A newer file is not broken: don't fall back to an older one and overwrite it.
            if (main == LoadStatus.Incompatible)
                return main;

            return Parse(run.ReadBackup(), out state) == LoadStatus.Ok ? LoadStatus.Recovered : LoadStatus.Corrupted;
        }

        public bool CanContinue()
        {
            LoadStatus status = LoadRun(out _);
            return status == LoadStatus.Ok || status == LoadStatus.Recovered;
        }

        /// <summary>Call before writing over a run that could not be loaded.</summary>
        public void KeepUnreadableRun() => run.SetAside(".unreadable");

        public void DeleteRun() => run.Delete();

        public GameResult LoadBest() => ReadRecords(records.Read()) ?? ReadRecords(records.ReadBackup());

        /// <summary>Stores the result if it beats the best one. True if it did.</summary>
        public bool SubmitResult(GameResult result)
        {
            if (!result.IsBetterThan(LoadBest()))
                return false;

            records.Write(JsonUtility.ToJson(new RecordsFile { version = Version, best = result }, true));
            return true;
        }

        private static GameResult ReadRecords(string json)
        {
            RecordsFile file = FromJson<RecordsFile>(json);

            // JsonUtility creates an empty object for a missing field, so check it holds a real result.
            return file != null && file.version > 0 && file.best != null && file.best.daysPlayed > 0 ? file.best : null;
        }

        private LoadStatus Parse(string json, out RunState state)
        {
            state = null;
            RunFile file = FromJson<RunFile>(json);
            if (file == null || file.version <= 0)
                return LoadStatus.Corrupted;
            if (file.version > Version)
                return LoadStatus.Incompatible;

            Migrate(file);
            if (!IsValid(file.run))
                return LoadStatus.Corrupted;

            Repair(file.run);
            state = file.run;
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
