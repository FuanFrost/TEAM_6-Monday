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

        [Header("Confirm controls screen (optional)")]
        [Tooltip("Title text; it reads JoinSettings.confirmTitle on the Confirm controls screen.")]
        public TMP_Text titleText;
        [Tooltip("Start button text; it reads JoinSettings.confirmButtonText on the Confirm controls screen.")]
        public TMP_Text startButtonText;

        [Header("Mode strip")]
        public TMP_Text modeLabel;
        public Image modeIcon;

        [Header("Hints")]
        [Tooltip("Shown when no second control exists (Detect controllers with no gamepad).")]
        public GameObject needSecondControllerBadge;
        [Tooltip("Shown when the keyboard is ignored (Detect controllers with two or more gamepads).")]
        public GameObject keyboardUnusedBadge;

        [Header("Start menu")]
        public Button soloButton;
        public TMP_Text joinInstructions;
        public Image[] leftBumpers = new Image[2];
        public Image[] rightBumpers = new Image[2];

        private bool UsesDeviceOrder => soloButton != null;

        private static int lastJoinFrame = -1;
        /// <summary>True in the frame a control joined, so the same press does not also click a button.</summary>
        public static bool JoinedThisFrame => lastJoinFrame == Time.frameCount;

        /// <summary>
        /// True while the join screen works as the Confirm controls screen opened from Choose controls: one or two
        /// controls may confirm, and confirming goes to the title menu instead of starting a match.
        /// </summary>
        public static bool ConfirmFlow { get; private set; }
        /// <summary>True once the controls were confirmed in this run; 2 Players then starts with them straight away.</summary>
        public static bool ConfirmedThisRun { get; private set; }

        private static GameObject returnOnCancel;
        private static Selectable selectWhenSolo;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            ConfirmFlow = false;
            ConfirmedThisRun = false;
            returnOnCancel = null;
            selectWhenSolo = null;
            lastJoinFrame = -1;
        }

        /// <summary>
        /// Opens the join screen as the Confirm controls screen. <paramref name="firstPad"/> (the pad that was pressed on
        /// Choose controls, if any) is already Player 1. Cancelling shows <paramref name="cancelTo"/> again; confirming
        /// with one control selects <paramref name="soloButton"/> on the title menu.
        /// </summary>
        public static void BeginConfirm(GameObject cancelTo, Selectable soloButton, Gamepad firstPad)
        {
            var menu = FindFirstObjectByType<PlayerJoinMenu>(FindObjectsInactive.Include);
            SubPanel panel = null;
            if (menu != null)
                foreach (var candidate in FindObjectsByType<SubPanel>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                    if (candidate.panel == menu.gameObject) { panel = candidate; break; }
            if (menu == null || panel == null)
            {
                Debug.LogWarning("No join screen to confirm the controls; going straight to the title menu.");
                if (soloButton != null) soloButton.transform.root.gameObject.SetActive(true);
                return;
            }

            ConfirmFlow = true;
            returnOnCancel = cancelTo;
            selectWhenSolo = soloButton;
            PlayerJoin.Clear();
            if (firstPad != null) PlayerJoin.Join(ControlScheme.Gamepad, firstPad);
            lastJoinFrame = Time.frameCount; // the press that chose the mode must not also press a button here
            panel.Open();
        }

        private bool dirty = true;
        private string normalTitle, normalStartText;
        private int selectStartFrame = -1;
        private int restoreSelectionFrame = -1;
        private GameObject selectionToRestore;

        private void Awake()
        {
            if (titleText != null) normalTitle = titleText.text;
            if (startButtonText != null) normalStartText = startButtonText.text;
            if (startButton != null) startButton.onClick.AddListener(OnStartClicked);
            if (soloButton != null) soloButton.onClick.AddListener(PlaySolo);
        }

        private void OnEnable()
        {
            if (settings != null) settings.ApplyDefaults();
            // A confirmed control may have been unplugged while the title menu was open.
            PlayerJoin.ReleaseUnplugged();
            if (UsesDeviceOrder) PlayerJoin.Clear();
            if (!UsesDeviceOrder && !ConfirmFlow && ConfirmedThisRun && PlayerJoin.Ready)
            {
                // 2 Players after the controls were confirmed for two: no need to join again.
                StartConfirmedMatch();
                return;
            }
            // Keep confirmed controls (one player confirmed: they wait here for the second); otherwise start over.
            if (!UsesDeviceOrder && !ConfirmFlow && !ConfirmedThisRun) PlayerJoin.Clear();
            ApplyScreenTexts();
            if (ConfirmFlow && PlayerJoin.AnyJoined) selectStartFrame = Time.frameCount + 1;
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
            if (ConfirmFlow)
            {
                // Closed without confirming (Back or Cancel): forget the controls and go back to Choose controls.
                ConfirmFlow = false;
                PlayerJoin.Clear();
                if (returnOnCancel != null && returnOnCancel.scene.isLoaded) returnOnCancel.SetActive(true);
            }
            // The slots are kept on purpose: Start loads the game and needs them. Back clears them (see Back).
        }

        /// <summary>Wired to the join screen's Back button: forget the controls and close.</summary>
        public void Back() => PlayerJoin.Clear();

        private void PlaySolo()
        {
            PlayerJoin.ReleaseUnplugged();
            if (!PlayerJoin.IsFilled(0) && PlayerJoin.IsFilled(1))
                PlayerJoin.Set(0, PlayerJoin.SchemeOf(1), PlayerJoin.DeviceOf(1));
            PlayerJoin.Free(1);
            if (!PlayerJoin.IsFilled(0))
            {
                if (Keyboard.current != null) PlayerJoin.Set(0, ControlScheme.KeyboardAll, Keyboard.current);
                else if (Gamepad.current != null) PlayerJoin.Set(0, ControlScheme.Gamepad, Gamepad.current);
            }
            else if (PlayerJoin.SchemeOf(0) != ControlScheme.Gamepad)
                PlayerJoin.Set(0, ControlScheme.KeyboardAll, PlayerJoin.DeviceOf(0));
            CoopSession.Choose(false);
            GameplayPause.ResetAll();
            UnityEngine.SceneManagement.SceneManager.LoadScene("LayoutScene");
        }

        /// <summary>
        /// Wired to the mode stepper's left/right buttons. Ignored once a control has joined: changing the mode clears the
        /// slots, and a joined pad pressing its confirm button on the selected stepper would throw everyone out. Back first.
        /// </summary>
        public void NextMode()
        {
            if (PlayerJoin.AnyJoined) return;
            ControlSettings.KeyboardMode = ControlSettings.KeyboardMode == KeyboardMode.Keyboard2
                ? KeyboardMode.DetectControllers : KeyboardMode.Keyboard2;
        }

        private void MarkDirty() => dirty = true;

        private void ApplyScreenTexts()
        {
            if (settings == null) return;
            if (titleText != null) titleText.text = ConfirmFlow ? settings.confirmTitle : normalTitle;
            if (startButtonText != null) startButtonText.text = ConfirmFlow ? settings.confirmButtonText : normalStartText;
        }

        // The persistent GameLoader call on the same button ignores the press while ConfirmFlow is on.
        private void OnStartClicked()
        {
            if (UsesDeviceOrder)
            {
                PlayerJoin.ReleaseUnplugged();
                if (PlayerJoin.Ready) StartConfirmedMatch();
                return;
            }
            if (ConfirmFlow && PlayerJoin.AnyJoined) Confirm();
        }

        private void Confirm()
        {
            ConfirmFlow = false; // cleared first, so closing the panel is not taken as a cancel
            ConfirmedThisRun = true;
            bool two = PlayerJoin.Ready;
            foreach (var panel in FindObjectsByType<SubPanel>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (panel.panel == gameObject) { panel.Close(); break; } // gives focus to 2 Players
            ApplyScreenTexts();
            // One control: 1 Player is the likely next step, so it gets the focus (a frame later, so this press cannot click it).
            if (!two && selectWhenSolo != null) selectWhenSolo.StartCoroutine(SelectNextFrame(selectWhenSolo));
        }

        private static System.Collections.IEnumerator SelectNextFrame(Selectable target)
        {
            yield return null;
            if (target != null && target.gameObject.activeInHierarchy && EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(target.gameObject);
        }

        private static void StartConfirmedMatch()
        {
            CoopSession.Choose(true);
            GameplayPause.ResetAll();
            UnityEngine.SceneManagement.SceneManager.LoadScene("LayoutScene");
        }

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

            // On the Confirm controls screen + / Options on a joined pad confirms at once.
            if (ConfirmFlow && PlayerJoin.AnyJoined && !JoinedThisFrame)
                foreach (var pad in Gamepad.all)
                    if (pad.startButton.wasPressedThisFrame && PlayerJoin.Contains(ControlScheme.Gamepad, pad)) { Confirm(); return; }

            if (dirty) Refresh();
        }

        private void PollJoin()
        {
            if (UsesDeviceOrder)
            {
                PollDedicatedJoins();
                return;
            }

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

        private void PollDedicatedJoins()
        {
            var keyboard = Keyboard.current;
            if (keyboard != null)
            {
                // Two people can always share the keyboard, whatever pads are plugged in. 1 Player widens it to all keys.
                // Any key of a side joins it: players try the keys they are going to play with.
                if (SideJoinPressed(keyboard, settings.confirmKeyboardKey, settings.wasdKeys))
                    TryJoin(ControlScheme.KeyboardWasd, keyboard);
                if (SideJoinPressed(keyboard, settings.confirmArrowsKey, settings.arrowKeys))
                    TryJoin(ControlScheme.KeyboardArrows, keyboard);
            }

            foreach (var pad in Gamepad.all)
            {
                if (PlayerJoin.Ready) break;
                if (pad.leftShoulder.isPressed && pad.rightShoulder.isPressed &&
                    (pad.leftShoulder.wasPressedThisFrame || pad.rightShoulder.wasPressedThisFrame))
                    TryJoin(ControlScheme.Gamepad, pad);
            }
        }

        // Space is skipped: it also presses the selected button.
        private static bool SideJoinPressed(Keyboard keyboard, Key confirm, Key[] side)
        {
            if (keyboard[confirm].wasPressedThisFrame) return true;
            foreach (var key in side)
                if (key != Key.Space && keyboard[key].wasPressedThisFrame) return true;
            return false;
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
            if (UsesDeviceOrder)
            {
                // Both in: focus 2 Players (a frame later), so Enter does not start a solo match by mistake.
                if (PlayerJoin.Ready) selectStartFrame = Time.frameCount + 1;
                return;
            }
            SwallowJoinPress();
            // Jump to Start once both are in (a later frame, so this press cannot also press Start). Keyboard players
            // get it too, so Enter starts the match without having to find the button.
            if (PlayerJoin.Ready || ConfirmFlow) selectStartFrame = Time.frameCount + 1;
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
            var pendingPad = UsesDeviceOrder ? UnassignedPad() : null;
            (Sprite left, Sprite right) bumperArt = pendingPad != null ? settings.BumperArt(pendingPad) : (null, null);
            for (int slot = 0; slot < PlayerJoin.SlotCount; slot++)
            {
                bool joined = PlayerJoin.IsFilled(slot);
                string player = "P" + (slot + 1);
                Color color = joined && UsesDeviceOrder
                    ? (slot == 0 ? new Color32(255, 153, 138, 255) : new Color32(146, 203, 255, 255))
                    : joined ? settings.joinedColor : settings.waitingColor;

                if (Has(slotLabels, slot))
                {
                    var controller = PlayerJoin.GamepadOf(slot);
                    string controlName = controller != null ? controller.displayName : SchemeName(PlayerJoin.SchemeOf(slot));
                    slotLabels[slot].text = UsesDeviceOrder
                        ? (joined ? controlName : "Waiting for input")
                        : joined ? player + ": " + controlName : player;
                    slotLabels[slot].color = color;
                }
                bool hasBumpers = Has(leftBumpers, slot) && Has(rightBumpers, slot);
                bool showBumpers = !joined && hasBumpers && bumperArt.left != null && bumperArt.right != null;
                if (hasBumpers)
                {
                    if (showBumpers)
                    {
                        leftBumpers[slot].sprite = bumperArt.left;
                        rightBumpers[slot].sprite = bumperArt.right;
                    }
                    leftBumpers[slot].transform.parent.gameObject.SetActive(showBumpers);
                }
                if (Has(slotIcons, slot))
                {
                    slotIcons[slot].sprite = joined ? IconFor(PlayerJoin.SchemeOf(slot))
                        : UsesDeviceOrder ? settings.keyboardIcon : settings.pressToJoinIcon;
                    slotIcons[slot].color = color;
                    slotIcons[slot].enabled = !showBumpers && slotIcons[slot].sprite != null;
                }
                if (Has(slotWaitingHints, slot)) slotWaitingHints[slot].SetActive(!joined);
                if (Has(slotJoinedMarks, slot)) slotJoinedMarks[slot].SetActive(joined);
                if (Has(slotPulses, slot)) slotPulses[slot].SetActive(!joined);
            }

            var mode = ControlSettings.KeyboardMode;
            int pads = Gamepad.all.Count;
            if (joinInstructions != null)
            {
                joinInstructions.text = PlayerJoin.Ready
                    ? "Both cooks are ready. Reset to change the order."
                    : pads > 0
                        ? "Keyboard: press W A S D or the arrow keys. Controller: press both bumpers."
                        : "Two on one keyboard: one presses W A S D, the other the arrow keys.";
            }
            if (modeLabel != null) modeLabel.text = settings.ModeName(mode);
            if (modeIcon != null)
            {
                modeIcon.sprite = settings.ModeIcon(mode);
                modeIcon.enabled = modeIcon.sprite != null;
            }
            if (needSecondControllerBadge != null)
                needSecondControllerBadge.SetActive(!UsesDeviceOrder && mode == KeyboardMode.DetectControllers && pads == 0 && !PlayerJoin.Ready);
            if (keyboardUnusedBadge != null)
                keyboardUnusedBadge.SetActive(!UsesDeviceOrder && mode == KeyboardMode.DetectControllers && pads >= 2);

            if (startButton != null)
            {
                // Detect controllers with no gamepad can never have two controls, so Start is locked by the slots as well.
                startButton.interactable = ConfirmFlow ? PlayerJoin.AnyJoined : PlayerJoin.Ready;
            }
        }

        private static Gamepad UnassignedPad()
        {
            var current = Gamepad.current;
            if (current != null && !PlayerJoin.Contains(ControlScheme.Gamepad, current)) return current;
            foreach (var pad in Gamepad.all)
                if (!PlayerJoin.Contains(ControlScheme.Gamepad, pad)) return pad;
            return null;
        }

        private static bool Has<T>(T[] array, int index) where T : UnityEngine.Object =>
            array != null && index < array.Length && array[index] != null;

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
