using System;
using UnityEngine;

namespace CookingGame
{
    /// <summary>
    /// Single owner of <see cref="Time.timeScale"/> for "freeze" situations.
    ///
    /// Several systems want to stop the game: the pause menu, the end-of-round screen and the dash
    /// hit-stop. If each of them wrote <c>Time.timeScale</c> directly they would undo each other (for
    /// example a dash ending while the pause menu is open would set the time scale back to 1).
    /// Instead they only report their state here and this class applies the result:
    /// time runs only when nothing wants it frozen.
    /// </summary>
    public static class GameplayPause
    {
        /// <summary>True while the pause menu is open.</summary>
        public static bool MenuOpen { get; private set; }

        /// <summary>True while the end-of-round screen is shown.</summary>
        public static bool ResultsShown { get; private set; }

        /// <summary>True when the pause menu or the results screen needs time stopped.</summary>
        public static bool IsFrozen => MenuOpen || ResultsShown;

        /// <summary>Raised after the frozen state changes (use it to drop buffered input).</summary>
        public static event Action Changed;

        /// <summary>Opens or closes the pause menu state and applies the time scale.</summary>
        public static void SetMenuOpen(bool open)
        {
            if (MenuOpen == open) return;
            MenuOpen = open;
            Apply();
        }

        /// <summary>Marks the results screen as shown or hidden and applies the time scale.</summary>
        public static void SetResults(bool shown)
        {
            if (ResultsShown == shown) return;
            ResultsShown = shown;
            Apply();
        }

        /// <summary>Clears every freeze reason and runs time again. Call before loading a scene.</summary>
        public static void ResetAll()
        {
            MenuOpen = false;
            ResultsShown = false;
            Apply();
        }

        private static void Apply()
        {
            Time.timeScale = IsFrozen ? 0f : 1f;
            Changed?.Invoke();
        }

        // Statics survive a Play session when domain reload is off, so clear them on every start.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            MenuOpen = false;
            ResultsShown = false;
            Changed = null;
        }
    }
}
