using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace CookingGame
{
    /// <summary>
    /// The "Choose controls" screen shown when the title screen first opens in a run of the game. The player must pick
    /// "Keyboard 2" or "Detect controllers" before anything else on the title screen works, because the two-player join
    /// screen depends on it. Nothing closes it except picking an option. The choice is saved and can be changed later in
    /// Settings (Keys tab) or on the join screen. Once chosen it does not come back until the game is restarted.
    /// Switch-style detection: pressing a button on any gamepad (or plugging one in) while the prompt is open picks
    /// "Detect controllers" by itself, so a player with a pad never has to find the option. The keyboard picks by
    /// choosing a card (Keyboard 2 by default when no pad is connected).
    /// Put this on the prompt panel itself; the panel stays active in the scene and hides itself when it is not needed.
    /// </summary>
    [DefaultExecutionOrder(-2000)]
    [DisallowMultipleComponent]
    public sealed class ControlModePrompt : MonoBehaviour
    {
        [Tooltip("Names and icons of the two modes.")]
        public JoinSettings joinSettings;
        [Tooltip("Hidden while the prompt is open (the title menu board).")]
        public GameObject hideWhileOpen;
        [Tooltip("Button selected when the prompt closes (normally the Start button of the title menu).")]
        public Selectable selectAfter;
        [Tooltip("One option button per mode, in the order of the KeyboardMode enum: Keyboard 2, then Detect controllers.")]
        public Button[] options = new Button[2];
        [Tooltip("Optional: icon image of each option, filled from the Join Settings asset.")]
        public Image[] optionIcons = new Image[2];
        [Tooltip("Optional: name text of each option, filled from the Join Settings asset.")]
        public TMP_Text[] optionNames = new TMP_Text[2];

        private int pendingChoice = -1;
        private int pendingChoiceFrame;
        private Gamepad pendingPad;
        private bool offeredControllerSetup;

        private void Awake()
        {
            // Already chosen in this run (for example coming back from a match): stay out of the way.
            if (ControlSettings.ChosenThisRun) gameObject.SetActive(false);
        }

        private void OnEnable()
        {
            if (joinSettings != null) joinSettings.ApplyDefaults();
            for (int i = 0; i < options.Length; i++)
            {
                if (options[i] == null) continue;
                int mode = i;
                options[i].onClick.RemoveAllListeners();
                options[i].onClick.AddListener(() => Choose(mode));
                var kind = (KeyboardMode)i;
                if (joinSettings == null) continue;
                if (i < optionNames.Length && optionNames[i] != null) optionNames[i].text = joinSettings.ModeName(kind);
                if (i < optionIcons.Length && optionIcons[i] != null)
                {
                    optionIcons[i].sprite = joinSettings.ModeIcon(kind);
                    optionIcons[i].enabled = optionIcons[i].sprite != null;
                }
            }
            if (hideWhileOpen != null) hideWhileOpen.SetActive(false);

            InputSystem.onDeviceChange += OnDeviceChange;

            // Start on the mode that fits the connected controls: Detect when a gamepad is already plugged in,
            // otherwise the mode the player used last time. Enter on the keyboard keeps it.
            pendingChoice = -1;
            pendingPad = null;
            SelectPreferredCard();
            if (!offeredControllerSetup && Gamepad.all.Count > 0) QueueControllerMode(null);
        }

        // The card that fits the connected controls: Detect when a gamepad is plugged in, otherwise the last used mode.
        private void SelectPreferredCard()
        {
            int saved = Gamepad.all.Count > 0 ? (int)KeyboardMode.DetectControllers : (int)ControlSettings.KeyboardMode;
            var first = saved >= 0 && saved < options.Length && options[saved] != null ? options[saved] : (options.Length > 0 ? options[0] : null);
            if (first != null && EventSystem.current != null) EventSystem.current.SetSelectedGameObject(first.gameObject);
        }

        private void OnDisable() => InputSystem.onDeviceChange -= OnDeviceChange;

        private void OnDeviceChange(InputDevice device, InputDeviceChange change)
        {
            // A gamepad plugged in while the prompt is open counts as detected.
            if ((change == InputDeviceChange.Added || change == InputDeviceChange.Reconnected) && device is Gamepad)
                QueueControllerMode(null);
        }

        private void QueueControllerMode(Gamepad pad)
        {
            offeredControllerSetup = true;
            pendingChoice = (int)KeyboardMode.DetectControllers;
            pendingChoiceFrame = Time.frameCount;
            pendingPad = pad;
        }

        private void Update()
        {
            // The frame after a pad was detected, with the press already used up: now it is safe to show the menu.
            if (pendingChoice >= 0 && Time.frameCount > pendingChoiceFrame)
            {
                Choose(pendingChoice);
                return;
            }

            // Closing the Confirm controls screen with Back shows the title menu for a frame: keep it hidden while this is open.
            if (hideWhileOpen != null && hideWhileOpen.activeSelf) hideWhileOpen.SetActive(false);

            var events = EventSystem.current;
            // The EventSystem's own first selection (the hidden Start button) must not win while the prompt is open.
            if (pendingChoice < 0 && events != null
                && (events.currentSelectedGameObject == null || !events.currentSelectedGameObject.transform.IsChildOf(transform)))
                SelectPreferredCard();

            // Runs before the EventSystem. The detecting press is used up in this frame: nothing is selected, so it cannot
            // click a card, and the title menu (with Start) only appears next frame, so it cannot press Start either.
            // (Nintendo's A is buttonEast and PlayStation's Cross is buttonSouth, so every face button counts.)
            if (pendingChoice >= 0) return;
            foreach (var pad in Gamepad.all)
            {
                if (!PressedThisFrame(pad)) continue;
                QueueControllerMode(pad);
                if (events != null) events.SetSelectedGameObject(null);
                return;
            }
        }

        private static bool PressedThisFrame(Gamepad pad) =>
            pad.buttonSouth.wasPressedThisFrame || pad.buttonEast.wasPressedThisFrame || pad.buttonWest.wasPressedThisFrame
            || pad.buttonNorth.wasPressedThisFrame || pad.startButton.wasPressedThisFrame || pad.selectButton.wasPressedThisFrame
            || pad.leftShoulder.wasPressedThisFrame || pad.rightShoulder.wasPressedThisFrame;

        /// <summary>
        /// Saves the picked mode (0 = Keyboard 2, 1 = Detect controllers) and opens the Confirm controls screen. The title
        /// menu appears once the controls are confirmed; Back there returns here.
        /// </summary>
        public void Choose(int mode)
        {
            if (!System.Enum.IsDefined(typeof(KeyboardMode), mode)) return;
            ControlSettings.ConfirmChoice((KeyboardMode)mode);
            var pad = pendingPad;
            pendingChoice = -1;
            pendingPad = null;
            gameObject.SetActive(false);
            PlayerJoinMenu.BeginConfirm(gameObject, selectAfter, pad);
        }
    }
}
