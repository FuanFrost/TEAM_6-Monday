using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace CookingGame
{
    /// <summary>
    /// The 2 Players join screen. Pressing a key or a gamepad button joins that control to the first free slot
    /// (the first control to press is Player 1). What a key press joins depends on the keyboard mode:
    /// <list type="bullet">
    /// <item><b>Keyboard 2</b>: a WASD-side key joins the WASD control, an arrow-side key joins the arrows control.</item>
    /// <item><b>Detect controllers</b>: with two or more gamepads only gamepads join; with one gamepad (or none) the whole
    /// keyboard joins as ONE control. With no gamepad a second control is impossible, so Start stays locked.</item>
    /// </list>
    /// Ported from the Wednesday project. Runs before the EventSystem, so the press that joins a control is swallowed and
    /// never also clicks a button. All visuals are optional references to a prefab; the logic works without them.
    /// </summary>
    [DefaultExecutionOrder(-2000)]
    [DisallowMultipleComponent]
    public sealed class PlayerJoinMenu : MonoBehaviour
    {
        [Tooltip("Keys, buttons, colours, icons and the default keyboard mode.")]
        public JoinSettings settings;
        [Tooltip("Locked until both players have joined.")]
        public Button startButton;

        [Header("Slot visuals (index 0 = Player 1, index 1 = Player 2)")]
        public Image[] slotIcons = new Image[2];
        public TMP_Text[] slotLabels = new TMP_Text[2];
        [Tooltip("Shown only while the slot is empty (the pulsing 'press a key or button' hint).")]
        public GameObject[] slotWaitingHints = new GameObject[2];
        [Tooltip("Shown only once the slot has joined (a check mark).")]
        public GameObject[] slotJoinedMarks = new GameObject[2];
        [Tooltip("Optional: the empty slot's icon breathes while it waits for a control.")]
        public UIPulse[] slotPulses = new UIPulse[2];

        [Header("Mode strip")]
        public TMP_Text modeLabel;
        public Image modeIcon;

        [Header("Hints")]
        [Tooltip("Shown when no second control exists (Detect controllers with no gamepad).")]
        public GameObject needSecondControllerBadge;
        [Tooltip("Shown when the keyboard is ignored (Detect controllers with two or more gamepads).")]
        public GameObject keyboardUnusedBadge;

        private static int lastJoinFrame = -1;
        /// <summary>True in the frame a control joined, so the same press does not also click a button.</summary>
        public static bool JoinedThisFrame => lastJoinFrame == Time.frameCount;

        private bool dirty = true;
        private int selectStartFrame = -1;
        private int restoreSelectionFrame = -1;
        private GameObject selectionToRestore;

        private void OnEnable()
        {
            if (settings != null) settings.ApplyDefaults();
            PlayerJoin.Clear();
            PlayerJoin.Changed += MarkDirty;
            ControlSettings.Changed += OnModeChanged;
            InputSystem.onDeviceChange += OnDeviceChange;
            dirty = true;
            Refresh();
        }

        private void OnDisable()
        {
            PlayerJoin.Changed -= MarkDirty;
            ControlSettings.Changed -= OnModeChanged;
            InputSystem.onDeviceChange -= OnDeviceChange;
            // The slots are kept on purpose: Start loads the game and needs them. Back clears them (see Back).
        }

        /// <summary>Wired to the join screen's Back button: forget the controls and close.</summary>
        public void Back() => PlayerJoin.Clear();

        /// <summary>Wired to the mode stepper's left/right buttons.</summary>
        public void NextMode() => ControlSettings.KeyboardMode = ControlSettings.KeyboardMode == KeyboardMode.Keyboard2
            ? KeyboardMode.DetectControllers : KeyboardMode.Keyboard2;

        private void MarkDirty() => dirty = true;

        private void OnModeChanged()
        {
            // A different mode means different rules for who may join: start over.
            PlayerJoin.Clear();
            dirty = true;
        }

        private void OnDeviceChange(InputDevice device, InputDeviceChange change)
        {
            if (device is Gamepad) dirty = true; // the pad count decides what the keyboard may do
        }

        private void Update()
        {
            if (settings == null) return;
            HandleSelectionRestore();

            // Free a slot whose gamepad was unplugged, so someone else can take it.
            PlayerJoin.ReleaseUnplugged();

            if (!PlayerJoin.Ready) PollJoin();

            if (dirty) Refresh();
        }

        private void PollJoin()
        {
            int pads = Gamepad.all.Count;
            var mode = ControlSettings.KeyboardMode;
            var keyboard = Keyboard.current;

            if (keyboard != null)
            {
                if (mode == KeyboardMode.Keyboard2)
                {
                    foreach (var key in settings.wasdKeys)
                        if (keyboard[key].wasPressedThisFrame) { TryJoin(ControlScheme.KeyboardWasd, keyboard); break; }
                    if (!PlayerJoin.Ready)
                        foreach (var key in settings.arrowKeys)
                            if (keyboard[key].wasPressedThisFrame) { TryJoin(ControlScheme.KeyboardArrows, keyboard); break; }
                }
                else if (pads <= 1 && !PlayerJoin.HasKeyboard)
                {
                    foreach (var key in keyboard.allKeys)
                    {
                        if (!key.wasPressedThisFrame || settings.IsExcluded(key.keyCode)) continue;
                        TryJoin(ControlScheme.KeyboardAll, keyboard);
                        break;
                    }
                }
            }

            if (PlayerJoin.Ready) return;
            foreach (var pad in Gamepad.all)
            {
                if (PlayerJoin.Contains(ControlScheme.Gamepad, pad) || !PressedThisFrame(pad)) continue;
                TryJoin(ControlScheme.Gamepad, pad);
                if (PlayerJoin.Ready) break;
            }
        }

        private bool PressedThisFrame(Gamepad pad)
        {
            foreach (var button in settings.gamepadButtons)
                if (pad[button].wasPressedThisFrame) return true;
            return false;
        }

        private void TryJoin(ControlScheme scheme, InputDevice device)
        {
            if (PlayerJoin.Join(scheme, device) < 0) return;
            dirty = true;
            lastJoinFrame = Time.frameCount;
            SwallowJoinPress();
            // Jump to Start once both are in (a later frame, so this press cannot also press Start). Keyboard players
            // get it too, so Enter starts the match without having to find the button.
            if (PlayerJoin.Ready) selectStartFrame = Time.frameCount + 1;
        }

        // The press that joins a control must not also press the selected button. The selection is cleared for this
        // frame (this runs before the EventSystem) and given back on the next one.
        private void SwallowJoinPress()
        {
            var events = EventSystem.current;
            if (events == null) return;
            if (events.currentSelectedGameObject != null)
            {
                selectionToRestore = events.currentSelectedGameObject;
                events.SetSelectedGameObject(null);
            }
            restoreSelectionFrame = Time.frameCount + 1;
        }

        private void HandleSelectionRestore()
        {
            if (restoreSelectionFrame >= 0 && Time.frameCount >= restoreSelectionFrame)
            {
                restoreSelectionFrame = -1;
                if (selectionToRestore != null && selectionToRestore.activeInHierarchy
                    && EventSystem.current != null && EventSystem.current.currentSelectedGameObject == null)
                    EventSystem.current.SetSelectedGameObject(selectionToRestore);
                selectionToRestore = null;
            }

            if (selectStartFrame >= 0 && Time.frameCount >= selectStartFrame)
            {
                selectStartFrame = -1;
                if (startButton != null && startButton.interactable && EventSystem.current != null)
                    EventSystem.current.SetSelectedGameObject(startButton.gameObject);
            }
        }

        private void Refresh()
        {
            dirty = false;
            for (int slot = 0; slot < PlayerJoin.SlotCount; slot++)
            {
                bool joined = PlayerJoin.IsFilled(slot);
                string player = "P" + (slot + 1);
                Color color = joined ? settings.joinedColor : settings.waitingColor;

                if (Has(slotLabels, slot))
                {
                    slotLabels[slot].text = joined ? player + ": " + SchemeName(PlayerJoin.SchemeOf(slot)) : player;
                    slotLabels[slot].color = color;
                }
                if (Has(slotIcons, slot))
                {
                    slotIcons[slot].sprite = joined ? IconFor(PlayerJoin.SchemeOf(slot)) : settings.pressToJoinIcon;
                    slotIcons[slot].color = color;
                    slotIcons[slot].enabled = slotIcons[slot].sprite != null;
                }
                if (Has(slotWaitingHints, slot)) slotWaitingHints[slot].SetActive(!joined);
                if (Has(slotJoinedMarks, slot)) slotJoinedMarks[slot].SetActive(joined);
                if (Has(slotPulses, slot)) slotPulses[slot].SetActive(!joined);
            }

            var mode = ControlSettings.KeyboardMode;
            int pads = Gamepad.all.Count;
            if (modeLabel != null) modeLabel.text = settings.ModeName(mode);
            if (modeIcon != null)
            {
                modeIcon.sprite = settings.ModeIcon(mode);
                modeIcon.enabled = modeIcon.sprite != null;
            }
            if (needSecondControllerBadge != null)
                needSecondControllerBadge.SetActive(mode == KeyboardMode.DetectControllers && pads == 0 && !PlayerJoin.Ready);
            if (keyboardUnusedBadge != null)
                keyboardUnusedBadge.SetActive(mode == KeyboardMode.DetectControllers && pads >= 2);

            if (startButton != null)
            {
                // Detect controllers with no gamepad can never have two controls, so Start is locked by the slots as well.
                startButton.interactable = PlayerJoin.Ready;
            }
        }

        private static bool Has<T>(T[] array, int index) where T : class => array != null && index < array.Length && array[index] != null;

        private static string SchemeName(ControlScheme scheme) => scheme switch
        {
            ControlScheme.KeyboardWasd => "Keyboard (WASD)",
            ControlScheme.KeyboardArrows => "Keyboard (arrows)",
            ControlScheme.KeyboardAll => "Keyboard",
            _ => "Controller"
        };

        private Sprite IconFor(ControlScheme scheme) => scheme switch
        {
            ControlScheme.KeyboardWasd => settings.keyboardWasdIcon,
            ControlScheme.KeyboardArrows => settings.keyboardArrowsIcon,
            ControlScheme.KeyboardAll => settings.keyboardIcon,
            _ => settings.gamepadIcon
        };
    }
}
