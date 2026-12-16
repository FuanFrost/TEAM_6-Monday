using System;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.LowLevel;

/// <summary>
/// Makes a Google Stadia controller work like any other gamepad.
///
/// WHY: on PC, Unity sees the Stadia pad as a generic "joystick" with numbered buttons, so
/// gamepad bindings and menus ignore it. This copies its buttons into a virtual Gamepad,
/// and everything that already works with a gamepad works with it too.
///
/// Nothing has to be added to a scene.
/// </summary>
public static class StadiaController
{
    private const string VirtualName = "Stadia (virtual gamepad)";

    private static Joystick stadia;
    private static Gamepad virtualPad;
    private static GamepadState lastState;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Init()
    {
        // The Input System keeps devices through a script reload, so older copies can still be there.
        Remove();

        InputSystem.onBeforeUpdate -= Copy;
        InputSystem.onBeforeUpdate += Copy;
        Application.quitting -= Remove;
        Application.quitting += Remove;
    }

    // Runs right before the Input System updates.
    private static void Copy()
    {
        if (stadia == null || !stadia.added)
        {
            stadia = InputSystem.devices.OfType<Joystick>().FirstOrDefault(IsStadia);
            if (stadia == null)
            {
                if (virtualPad != null)
                    Remove();

                return;
            }

            // The real joystick and the virtual gamepad would both drive menus and actions, so a
            // single press counted twice. Keep reading the joystick, but hide it from actions.
            if (stadia.enabled)
                InputSystem.DisableDevice(stadia, keepSendingEvents: true);
        }

        if (virtualPad == null || !virtualPad.added)
        {
            Remove();
            virtualPad = InputSystem.AddDevice<Gamepad>(VirtualName);
            lastState = default;
        }

        // Button numbers measured on a real Stadia controller.
        var state = new GamepadState
        {
            leftStick = stadia.stick.ReadValue(),
            rightStick = new Vector2(Axis("z"), -Axis("rz")),
            leftTrigger = Pressed("button20") ? 1f : 0f,
            rightTrigger = Pressed("button19") ? 1f : 0f
        };
        state = With(state, GamepadButton.South, "trigger");       // A
        state = With(state, GamepadButton.East, "button2");        // B
        state = With(state, GamepadButton.West, "button4");        // X
        state = With(state, GamepadButton.North, "button5");       // Y
        state = With(state, GamepadButton.LeftShoulder, "button7");
        state = With(state, GamepadButton.RightShoulder, "button8");
        state = With(state, GamepadButton.Select, "button11");
        state = With(state, GamepadButton.Start, "button12");
        state = With(state, GamepadButton.LeftStick, "button14");
        state = With(state, GamepadButton.RightStick, "button15");

        DpadControl dpad = stadia.allControls.OfType<DpadControl>().FirstOrDefault();
        if (dpad != null)
        {
            if (dpad.up.isPressed) state = state.WithButton(GamepadButton.DpadUp);
            if (dpad.down.isPressed) state = state.WithButton(GamepadButton.DpadDown);
            if (dpad.left.isPressed) state = state.WithButton(GamepadButton.DpadLeft);
            if (dpad.right.isPressed) state = state.WithButton(GamepadButton.DpadRight);
        }

        // Only send changes, so an idle Stadia does not take over from another gamepad.
        if (state.Equals(lastState))
            return;

        lastState = state;
        InputSystem.QueueStateEvent(virtualPad, state);
    }

    private static GamepadState With(GamepadState state, GamepadButton button, string control) =>
        Pressed(control) ? state.WithButton(button) : state;

    private static bool Pressed(string control) => Axis(control) >= 0.5f;

    // Value of a control by name, or 0 if this pad does not have it.
    private static float Axis(string control)
    {
        var found = stadia.TryGetChildControl<AxisControl>(control);
        return found != null ? found.ReadValue() : 0f;
    }

    private static bool IsStadia(Joystick device)
    {
        string details = (device.description.manufacturer + " " + device.description.product + " " +
                          device.description.capabilities).ToLowerInvariant();

        // 18d1-9400 is Google's vendor and product id (6353 and 37888 in decimal).
        return device.layout.IndexOf("18d1-9400", StringComparison.OrdinalIgnoreCase) >= 0 ||
               details.Contains("stadia") ||
               details.Contains("\"vendorid\":6353") && details.Contains("\"productid\":37888");
    }

    // Removes our virtual gamepad, and any older copy left from before a script reload.
    private static void Remove()
    {
        if (virtualPad != null && virtualPad.added)
            InputSystem.RemoveDevice(virtualPad);
        virtualPad = null;

        foreach (InputDevice device in InputSystem.devices.ToArray())
        {
            if (device.name.StartsWith(VirtualName, StringComparison.Ordinal))
                InputSystem.RemoveDevice(device);
        }
    }
}
