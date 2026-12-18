using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace CookingGame
{
    /// <summary>
    /// Tuning for the join screen: which keys and buttons join a player, colours, icons and the default keyboard mode.
    /// The player's own choice (the mode) is stored by <see cref="ControlSettings"/>, not here.
    /// </summary>
    [CreateAssetMenu(menuName = "Cooking Game/Join Settings", fileName = "JoinSettings")]
    public sealed class JoinSettings : ScriptableObject
    {
        [Header("Defaults")]
        [Tooltip("Keyboard mode used until the player picks one.")]
        public KeyboardMode defaultMode = KeyboardMode.Keyboard2;

        [Header("Join keys")]
        [Tooltip("Pressing one of these keys joins the WASD side of the keyboard.")]
        public Key[] wasdKeys =
        {
            Key.W, Key.A, Key.S, Key.D, Key.Space, Key.E, Key.Q, Key.LeftShift
        };
        [Tooltip("Pressing one of these keys joins the arrow side of the keyboard.")]
        public Key[] arrowKeys =
        {
            Key.UpArrow, Key.DownArrow, Key.LeftArrow, Key.RightArrow,
            Key.RightShift, Key.RightCtrl, Key.Slash, Key.Period
        };
        [Tooltip("When only one control exists the whole keyboard counts as one. Any key except the excluded ones joins it.")]
        public Key[] excludedKeys = { Key.Escape, Key.Enter, Key.NumpadEnter };

        [Tooltip("Dedicated keyboard claim key in Confirm Controls.")]
        public Key confirmKeyboardKey = Key.E;
        [Tooltip("Dedicated arrow-side claim key when sharing a keyboard.")]
        public Key confirmArrowsKey = Key.Slash;

        [Header("Join buttons")]
        [Tooltip("Gamepad buttons that join a player. East is Cancel and Start is Pause, so they are left out on purpose.")]
        public GamepadButton[] gamepadButtons = { GamepadButton.South, GamepadButton.East, GamepadButton.West, GamepadButton.North };

        [Header("Colours")]
        public Color waitingColor = new Color(0.6f, 0.6f, 0.6f, 1f);
        public Color joinedColor = Color.white;

        [Header("Slot icons (existing project sprites)")]
        public Sprite keyboardWasdIcon;
        public Sprite keyboardArrowsIcon;
        public Sprite keyboardIcon;
        public Sprite gamepadIcon;
        public Sprite xboxLeftBumper;
        public Sprite xboxRightBumper;
        public Sprite playStationLeftBumper;
        public Sprite playStationRightBumper;
        public Sprite switchLeftBumper;
        public Sprite switchRightBumper;
        [Tooltip("Shown on an empty slot, pulsing.")]
        public Sprite pressToJoinIcon;
        [Tooltip("Shown when a second control is needed (Detect controllers with no gamepad).")]
        public Sprite needSecondControllerIcon;

        [Header("Confirm controls screen")]
        [Tooltip("Title of the join screen when it opens right after Choose controls.")]
        public string confirmTitle = "CONFIRM CONTROLS";
        [Tooltip("Text of its Start button there. One or two controls can confirm.")]
        public string confirmButtonText = "CONFIRM";

        [Header("Mode cards")]
        public string keyboard2Name = "Keyboard 2";
        public Sprite keyboard2Icon;
        public string detectControllersName = "Detect controllers";
        public Sprite detectControllersIcon;

        /// <summary>Pushes the default mode to <see cref="ControlSettings"/>. Call it when a menu opens.</summary>
        public void ApplyDefaults() => ControlSettings.DefaultMode = defaultMode;

        public string ModeName(KeyboardMode mode) =>
            mode == KeyboardMode.Keyboard2 ? keyboard2Name : detectControllersName;

        public Sprite ModeIcon(KeyboardMode mode) =>
            mode == KeyboardMode.Keyboard2 ? keyboard2Icon : detectControllersIcon;

        public bool IsWasdKey(Key key) => System.Array.IndexOf(wasdKeys, key) >= 0;
        public bool IsArrowKey(Key key) => System.Array.IndexOf(arrowKeys, key) >= 0;
        public bool IsExcluded(Key key) => System.Array.IndexOf(excludedKeys, key) >= 0;

        public (Sprite left, Sprite right) BumperArt(Gamepad pad)
        {
            if (pad.layout.IndexOf("Switch", System.StringComparison.OrdinalIgnoreCase) >= 0)
                return (switchLeftBumper, switchRightBumper);
            if (InputSystem.IsFirstLayoutBasedOnSecond(pad.layout, "DualShockGamepad") ||
                pad.layout.IndexOf("DualSense", System.StringComparison.OrdinalIgnoreCase) >= 0)
                return (playStationLeftBumper, playStationRightBumper);
            return (xboxLeftBumper, xboxRightBumper);
        }
    }
}
