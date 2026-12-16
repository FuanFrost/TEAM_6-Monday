using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Shows the key or button bound to an action (for example "Space" or "A") on a TMP label, and
/// switches between keyboard and gamepad text when the player changes device.
/// Why: the on-screen ability buttons should always tell the player the real control, even after
/// rebinding in the input asset. Uses the shared InputBindingText helper.
/// Where to edit: add to the TMP text child ("Prompt") of each ability button and pick the action
/// (Player/Jump, Player/Attack, Player/Crouch) in the field below.
/// </summary>
[RequireComponent(typeof(TMP_Text))]
public class InputPromptLabel : MonoBehaviour
{
    [Tooltip("The input action to describe, e.g. Player/Jump for the Bat button.")]
    [SerializeField] private InputActionReference action;

    [Tooltip("Optional text shown before the binding, e.g. \"[\" for a bracketed look. Leave empty for plain text.")]
    [SerializeField] private string prefix = "";

    [Tooltip("Optional text shown after the binding, e.g. \"]\".")]
    [SerializeField] private string suffix = "";

    private TMP_Text label;
    private bool lastGamepadMode;
    private bool hasShown;

    /// <summary>Caches the TMP text.</summary>
    private void Awake()
    {
        label = GetComponent<TMP_Text>();
    }

    /// <summary>Shows the prompt as soon as the object becomes visible.</summary>
    private void OnEnable()
    {
        Refresh();
    }

    /// <summary>
    /// Watches for a device change. ControllerInputModeTracker has no event, so a cheap bool
    /// compare each frame is used; the text is rebuilt only when the mode really changed.
    /// </summary>
    private void Update()
    {
        if (!hasShown || ControllerInputModeTracker.IsControllerMode != lastGamepadMode)
            Refresh();
    }

    /// <summary>Rebuilds the label text for the current device. Empty if no action is assigned.</summary>
    public void Refresh()
    {
        if (label == null) label = GetComponent<TMP_Text>();
        if (label == null) return;

        lastGamepadMode = ControllerInputModeTracker.IsControllerMode;
        hasShown = true;

        if (action == null || action.action == null)
        {
            label.text = "";
            return;
        }

        // The HUD has room for one binding; Settings keeps the complete list of alternatives.
        string binding = InputBindingText.For(action.action, lastGamepadMode);
        int separator = binding.IndexOf(" / ", System.StringComparison.Ordinal);
        if (separator >= 0) binding = binding.Substring(0, separator);
        label.text = prefix + binding + suffix;
    }
}
