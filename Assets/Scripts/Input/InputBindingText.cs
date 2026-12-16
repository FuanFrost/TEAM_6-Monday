using System.Collections.Generic;
using UnityEngine.InputSystem;

/// <summary>
/// Turns an input action into readable text such as "Space / Up" or "A". Used by the settings
/// controls list and by the on-screen button prompts, so both always show the real bindings.
/// Why a helper: the same lookup was private to SettingsMenu; now every UI script can share it.
/// </summary>
public static class InputBindingText
{
    /// <summary>
    /// The keys or buttons bound to an action for one kind of device, e.g. "Left Shift / Left Ctrl".
    /// Gamepad buttons are shown as A/B/X/Y and LB/RB instead of Unity's generic names.
    /// </summary>
    /// <param name="action">The action to describe. Null gives "-".</param>
    /// <param name="gamepad">True for gamepad bindings, false for keyboard.</param>
    /// <returns>Binding names joined with " / ", or "-" if the device has none.</returns>
    public static string For(InputAction action, bool gamepad)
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
