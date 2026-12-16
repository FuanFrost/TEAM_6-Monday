using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// The settings screen: master, music and effects volume, resolution, frame limit and the list
/// of controls. Why: the player must be able to tune sound and see the real keys without leaving the game.
/// The look is in the prefab Assets/Prefabs/UI/SettingsMenu; edit it freely.
/// A "Settings" button opens it by calling Open(). Values are stored by GameSettings.
/// </summary>
public class SettingsMenu : MonoBehaviour
{
    /// <summary>One line of the controls list.</summary>
    [Serializable]
    private class ControlRow
    {
        [Tooltip("Action name in the Input Actions asset, \"Player\" map.")]
        public string action;
        [Tooltip("Text object that shows the key or button names.")]
        public TMP_Text label;
        [Tooltip("Text to show instead of reading the bindings. Leave empty to read them.")]
        public string keyboardText;
        [Tooltip("Same as Keyboard Text, for the gamepad. Leave empty to read the bindings.")]
        public string gamepadText;
    }

    [Tooltip("The panel that is shown and hidden. It needs a Canvas so it can draw above the pause menu.")]
    [SerializeField] private GameObject window;
    [Tooltip("Control the gamepad cursor starts on when the window opens.")]
    [SerializeField] private Selectable firstSelected;

    [Header("Sliders")]
    [Tooltip("Master volume slider, 0 to 1.")]
    [SerializeField] private Slider masterSlider;
    [Tooltip("Music volume slider, 0 to 1. Optional: leave empty if the prefab has no music row.")]
    [SerializeField] private Slider musicSlider;
    [Tooltip("Sound effects volume slider, 0 to 1.")]
    [SerializeField] private Slider sfxSlider;
    [Tooltip("Resolution slider; its range is filled in from the monitor.")]
    [SerializeField] private Slider resolutionSlider;
    [Tooltip("Frame limit slider; its range comes from GameSettings.FrameLimits.")]
    [SerializeField] private Slider frameSlider;

    [Header("Values shown next to the sliders")]
    [Tooltip("Shows the master volume as a percentage.")]
    [SerializeField] private TMP_Text masterValue;
    [Tooltip("Shows the music volume as a percentage. Optional.")]
    [SerializeField] private TMP_Text musicValue;
    [Tooltip("Shows the effects volume as a percentage.")]
    [SerializeField] private TMP_Text sfxValue;
    [Tooltip("Shows the chosen resolution, for example 1920 x 1080.")]
    [SerializeField] private TMP_Text resolutionValue;
    [Tooltip("Shows the chosen frame limit.")]
    [SerializeField] private TMP_Text frameValue;

    [Header("Controls list")]
    [Tooltip("Heading of the controls list; says Keyboard or Gamepad.")]
    [SerializeField] private TMP_Text deviceTitle;
    [Tooltip("One row per action. The key names are read from the Input Actions asset.")]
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
        if (musicSlider != null)
            musicSlider.onValueChanged.AddListener(v => { GameSettings.MusicVolume = v; ShowValues(); });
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

    /// <summary>Shows the window. Hook this to the Settings button's OnClick.</summary>
    public void Open()
    {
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

    /// <summary>Hides the window and saves the options. Hook this to the Back button's OnClick.</summary>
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
        if (musicSlider != null)
            musicSlider.SetValueWithoutNotify(GameSettings.MusicVolume);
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
        if (musicSlider != null && musicValue != null)
            musicValue.text = Mathf.RoundToInt(musicSlider.value * 100f) + "%";
        sfxValue.text = Mathf.RoundToInt(sfxSlider.value * 100f) + "%";

        Vector2Int size = resolutions[(int)resolutionSlider.value];
        resolutionValue.text = size.x + " x " + size.y;

        int limit = GameSettings.FrameLimits[(int)frameSlider.value];
        frameValue.text = limit > 0 ? limit + " FPS" : "No limit";
    }

    private void ShowControls()
    {
        deviceTitle.text = showingGamepad ? "Controls - Gamepad" : "Controls - Keyboard";

        InputActionMap map = InputSystem.actions.FindActionMap("Player", true);
        foreach (ControlRow row in rows)
        {
            string text = showingGamepad ? row.gamepadText : row.keyboardText;
            row.label.text = string.IsNullOrEmpty(text)
                ? InputBindingText.For(map.FindAction(row.action), showingGamepad)
                : text;
        }
    }
}
