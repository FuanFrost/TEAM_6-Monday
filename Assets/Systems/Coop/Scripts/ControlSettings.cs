using System;
using UnityEngine;

namespace CookingGame
{
    /// <summary>How the keyboard counts as a control in two-player rounds.</summary>
    public enum KeyboardMode
    {
        /// <summary>WASD is one control and the arrow keys are another, so two people can share a keyboard.</summary>
        Keyboard2,
        /// <summary>Count real gamepads. With fewer than two, the whole keyboard counts as ONE control.</summary>
        DetectControllers
    }

    /// <summary>
    /// The player's choice of keyboard mode. It is a persisted player choice, so it lives in PlayerPrefs
    /// (a ScriptableObject would not survive a build). The default value comes from <see cref="JoinSettings"/>.
    /// The Settings screen and the join screen both read and write this one value.
    /// </summary>
    public static class ControlSettings
    {
        private const string PrefsKey = "HeartyHarvey.KeyboardMode";

        /// <summary>Used until the player picks a mode. <see cref="JoinSettings.ApplyDefaults"/> sets it.</summary>
        public static KeyboardMode DefaultMode { get; set; } = KeyboardMode.Keyboard2;

        /// <summary>Raised after the mode changes.</summary>
        public static event Action Changed;

        public static KeyboardMode KeyboardMode
        {
            get
            {
                int stored = PlayerPrefs.GetInt(PrefsKey, (int)DefaultMode);
                return Enum.IsDefined(typeof(KeyboardMode), stored) ? (KeyboardMode)stored : DefaultMode;
            }
            set
            {
                if (value == KeyboardMode) return;
                PlayerPrefs.SetInt(PrefsKey, (int)value);
                PlayerPrefs.Save();
                Changed?.Invoke();
            }
        }

        /// <summary>True once the player has picked a mode on the title screen during this run of the game.</summary>
        public static bool ChosenThisRun { get; private set; }

        /// <summary>Saves the mode the player picked on the title screen and marks the choice as made for this run.</summary>
        public static void ConfirmChoice(KeyboardMode mode)
        {
            KeyboardMode = mode;
            ChosenThisRun = true;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset()
        {
            Changed = null;
            ChosenThisRun = false;
        }
    }
}
