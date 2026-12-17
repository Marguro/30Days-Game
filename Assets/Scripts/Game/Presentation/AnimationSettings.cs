using System;
using UnityEngine;

namespace ThirtyDays.Presentation
{
    /// <summary>The groups the player can switch on and off. The number is used in the saved key, so add new ones at the end.</summary>
    public enum MotionKind
    {
        Ui,
        Pages,
        Environment,
        Particles,
        Shake
    }

    /// <summary>
    /// The player's animation choices. They belong to the player, not to a run, so they are kept in PlayerPrefs and
    /// not in a save slot. Everything that moves asks here first. Game rules never read this.
    /// </summary>
    public static class AnimationSettings
    {
        /// <summary>Where the choices are kept. Tests swap it, so they never touch the player's own.</summary>
        public interface IStore
        {
            bool Read(string key, bool fallback);
            void Write(string key, bool value);
        }

        private sealed class PrefsStore : IStore
        {
            public bool Read(string key, bool fallback) => PlayerPrefs.GetInt(key, fallback ? 1 : 0) != 0;

            public void Write(string key, bool value)
            {
                PlayerPrefs.SetInt(key, value ? 1 : 0);
                PlayerPrefs.Save();
            }
        }

        private const string MasterKey = "animation.master";
        private const string ReducedKey = "animation.reducedMotion";

        private static IStore store = new PrefsStore();

        public static event Action Changed;

        public static bool Master
        {
            get => store.Read(MasterKey, true);
            set => Write(MasterKey, value);
        }

        /// <summary>Fewer movements: short fades stay, everything that slides, scales, shakes or floats stops.</summary>
        public static bool ReducedMotion
        {
            get => store.Read(ReducedKey, false);
            set => Write(ReducedKey, value);
        }

        /// <summary>The player's own switch for this group, whatever the other switches say.</summary>
        public static bool IsOn(MotionKind kind) => store.Read(Key(kind), true);

        public static void Set(MotionKind kind, bool on) => Write(Key(kind), on);

        /// <summary>May things of this group be animated now? Under reduced motion only the UI may, by fading.</summary>
        public static bool Allows(MotionKind kind) =>
            Master && IsOn(kind) && (kind == MotionKind.Ui || !ReducedMotion);

        /// <summary>May UI things move or change size, and not only fade?</summary>
        public static bool AllowsUiMovement => Allows(MotionKind.Ui) && !ReducedMotion;

        /// <summary>Keeps the choices somewhere else; null goes back to PlayerPrefs.</summary>
        public static void UseStore(IStore other)
        {
            store = other ?? new PrefsStore();
            Changed?.Invoke();
        }

        private static string Key(MotionKind kind) => "animation." + (int)kind;

        private static void Write(string key, bool value)
        {
            store.Write(key, value);
            Changed?.Invoke();
        }
    }
}
