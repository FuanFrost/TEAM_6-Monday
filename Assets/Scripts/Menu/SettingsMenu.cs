using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// The settings screen: volume, resolution, frame limit and the list of controls.
/// The look is in the prefab Assets/Prefabs/UI/SettingsMenu; edit it freely.
/// A "Settings" button opens it by calling Open().
/// </summary>
public class SettingsMenu : MonoBehaviour
{
    /// <summary>One line of the controls list.</summary>
    [Serializable]
    private class ControlRow
    {
        [Tooltip("Action name in the Input Actions asset, \"Player\" map.")]
        public string action;
        public TMP_Text label;
        [Tooltip("Text to show instead of reading the bindings. Leave empty to read them.")]
        public string keyboardText;
        public string gamepadText;
    }

    [SerializeField] private GameObject window;
    [SerializeField] private Selectable firstSelected;

    [Header("Sliders")]
    [SerializeField] private Slider masterSlider;
    [SerializeField] private Slider sfxSlider;
    [SerializeField] private Slider resolutionSlider;
    [SerializeField] private Slider frameSlider;

    [Header("Values shown next to the sliders")]
    [SerializeField] private TMP_Text masterValue;
    [SerializeField] private TMP_Text sfxValue;
    [SerializeField] private TMP_Text resolutionValue;
    [SerializeField] private TMP_Text frameValue;

    [Header("Controls list")]
    [SerializeField] private TMP_Text deviceTitle;
    [SerializeField] private ControlRow[] rows;

    private static bool open;
    private static int closedFrame = -1;

    /// <summary>True while the settings are open (and during the frame they close), so the
    /// pause menu does not react to the same button press.</summary>
    public static bool IsOpen => open || Time.frameCount == closedFrame;

    private List<Vector2Int> resolutions;
    private bool openedFromPause;
    private bool showingGamepad;

    private void Awake()
    {
        masterSlider.onValueChanged.AddListener(v => { GameSettings.MasterVolume = v; ShowValues(); });
        sfxSlider.onValueChanged.AddListener(v => { GameSettings.SfxVolume = v; ShowValues(); });
        resolutionSlider.onValueChanged.AddListener(v => { GameSettings.SetResolution(resolutions[(int)v]); ShowValues(); });
        frameSlider.onValueChanged.AddListener(v => { GameSettings.FrameLimit = GameSettings.FrameLimits[(int)v]; ShowValues(); });
        window.SetActive(false);
    }

    // Leaving the scene with the menu open must not leave it "open" forever.
    private void OnDestroy()
    {
        if (window != null && window.activeSelf)
            open = false;
    }

    public void Open()
    {
        // The press that joined a controller on the main menu must not also open this window.
        if (PlayerJoinMenu.ControllerJoinedThisFrame)
            return;

        LoadSliders();
        window.SetActive(true);
        open = true;

        // Draw above the pause panel (its order is 1000). Unity only accepts this once active.
        var canvas = window.GetComponent<Canvas>();
        canvas.overrideSorting = true;
        canvas.sortingOrder = 1100;
        openedFromPause = BattlePauseMenuController.IsPauseMenuOpen;

        showingGamepad = ControllerInputModeTracker.IsControllerMode;
        ShowControls();

        if (showingGamepad && EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(firstSelected.gameObject);
    }

    public void Close()
    {
        if (!window.activeSelf)
            return;

        window.SetActive(false);
        open = false;
        closedFrame = Time.frameCount;
        PlayerPrefs.Save();
    }

    private void Update()
    {
        if (!window.activeSelf)
            return;

        // Switch the controls list when the player changes between keyboard and gamepad.
        if (showingGamepad != ControllerInputModeTracker.IsControllerMode)
        {
            showingGamepad = ControllerInputModeTracker.IsControllerMode;
            ShowControls();
        }

        bool back = InputCompat.EscapePressedThisFrame() || InputCompat.GamepadStartPressedThisFrame() ||
                    InputCompat.GamepadEastPressedThisFrame();

        if (back || (openedFromPause && !BattlePauseMenuController.IsPauseMenuOpen))
            Close();
    }

    // Put the sliders where the saved values are, without triggering their events.
    private void LoadSliders()
    {
        resolutions = GameSettings.Resolutions();

        masterSlider.SetValueWithoutNotify(GameSettings.MasterVolume);
        sfxSlider.SetValueWithoutNotify(GameSettings.SfxVolume);

        resolutionSlider.wholeNumbers = true;
        resolutionSlider.maxValue = resolutions.Count - 1;
        int current = resolutions.IndexOf(new Vector2Int(Screen.width, Screen.height));
        resolutionSlider.SetValueWithoutNotify(current >= 0 ? current : resolutions.Count - 1);

        frameSlider.wholeNumbers = true;
        frameSlider.maxValue = GameSettings.FrameLimits.Length - 1;
        frameSlider.SetValueWithoutNotify(Mathf.Max(0, Array.IndexOf(GameSettings.FrameLimits, GameSettings.FrameLimit)));

        ShowValues();
    }

    private void ShowValues()
    {
        masterValue.text = Mathf.RoundToInt(masterSlider.value * 100f) + "%";
        sfxValue.text = Mathf.RoundToInt(sfxSlider.value * 100f) + "%";

        Vector2Int size = resolutions[(int)resolutionSlider.value];
        resolutionValue.text = size.x + " x " + size.y;

        int limit = GameSettings.FrameLimits[(int)frameSlider.value];
        frameValue.text = limit > 0 ? limit + " FPS" : "No limit";
    }

    private void ShowControls()
    {
        deviceTitle.text = showingGamepad ? "Controls - Gamepad" : "Controls - Keyboard";

        InputActionMap map = InputSystem.actions != null ? InputSystem.actions.FindActionMap("Player") : null;
        foreach (ControlRow row in rows)
        {
            string text = showingGamepad ? row.gamepadText : row.keyboardText;
            row.label.text = string.IsNullOrEmpty(text) ? Bindings(map?.FindAction(row.action), showingGamepad) : text;
        }
    }

    // The keys or buttons bound to an action for one kind of device, e.g. "Left Shift / Left Ctrl".
    private static string Bindings(InputAction action, bool gamepad)
    {
        if (action == null)
            return "-";

        string device = gamepad ? "<Gamepad>" : "<Keyboard>";
        var names = new List<string>();
        foreach (InputBinding binding in action.bindings)
        {
            if (binding.effectivePath == null || !binding.effectivePath.StartsWith(device))
                continue;

            // Passing the real pad gives its own names, such as "A" instead of "Button South".
            string name = InputControlPath.ToHumanReadableString(binding.effectivePath,
                InputControlPath.HumanReadableStringOptions.OmitDevice, gamepad ? Gamepad.current : null);
            // Unity's generic names are long; show the usual letters instead.
            name = name.Replace("Button South", "A").Replace("Button East", "B").Replace("Button West", "X")
                .Replace("Button North", "Y").Replace("Right Shoulder", "RB").Replace("Left Shoulder", "LB");
            if (!names.Contains(name))
                names.Add(name);
        }

        return names.Count > 0 ? string.Join(" / ", names) : "-";
    }
}
