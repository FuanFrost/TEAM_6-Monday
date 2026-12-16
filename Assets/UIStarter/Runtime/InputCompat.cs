using UnityEngine;

using UnityEngine.InputSystem;

/// <summary>Small shortcuts to ask the keyboard, mouse and gamepad what was just pressed.
/// The menus use this. Gameplay uses the Input Actions asset instead.</summary>
public static class InputCompat
{
    // Confirm: Enter, Space, gamepad A or Start.
    public static bool SubmitPressedThisFrame()
    {
        if (Keyboard.current != null &&
            (Keyboard.current.enterKey.wasPressedThisFrame ||
             Keyboard.current.numpadEnterKey.wasPressedThisFrame ||
             Keyboard.current.spaceKey.wasPressedThisFrame))
        {
            return true;
        }

        if (Gamepad.current != null &&
            (Gamepad.current.buttonSouth.wasPressedThisFrame ||
             Gamepad.current.startButton.wasPressedThisFrame))
        {
            return true;
        }

        return false;
    }

    // Back: Escape, Backspace, gamepad B or Select (true while held).
    public static bool CancelHeld()
    {
        if (Keyboard.current != null &&
            (Keyboard.current.escapeKey.isPressed ||
             Keyboard.current.backspaceKey.isPressed))
        {
            return true;
        }

        if (Gamepad.current != null &&
            (Gamepad.current.buttonEast.isPressed ||
             Gamepad.current.selectButton.isPressed))
        {
            return true;
        }

        return false;
    }

    // Mouse click or screen tap.
    public static bool LeftClickPressedThisFrame()
    {
        if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
            return true;

        if (Touchscreen.current != null &&
            Touchscreen.current.primaryTouch.press.wasPressedThisFrame)
        {
            return true;
        }

        return false;
    }

    // Escape was pressed on this frame.
    public static bool EscapePressedThisFrame()
    {
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            return true;

        return false;
    }

    // Start button was pressed on this frame.
    public static bool GamepadStartPressedThisFrame()
    {
        if (Gamepad.current != null && Gamepad.current.startButton.wasPressedThisFrame)
            return true;

        return false;
    }

    // East button (B on Xbox) was pressed on this frame.
    public static bool GamepadEastPressedThisFrame()
    {
        if (Gamepad.current != null && Gamepad.current.buttonEast.wasPressedThisFrame)
            return true;

        return false;
    }

    // East button (B on Xbox) is being held.
    public static bool GamepadEastHeld()
    {
        if (Gamepad.current != null && Gamepad.current.buttonEast.isPressed)
            return true;

        return false;
    }

    // Used to detect that the player switched to keyboard.
    public static bool AnyKeyboardKeyPressedThisFrame()
    {
        if (Keyboard.current != null && Keyboard.current.anyKey.wasPressedThisFrame)
            return true;

        return false;
    }

    // Used to detect that the player switched to gamepad.
    public static bool AnyGamepadButtonPressedThisFrame()
    {
        if (Gamepad.current != null)
        {
            return Gamepad.current.buttonSouth.wasPressedThisFrame ||
                   Gamepad.current.buttonNorth.wasPressedThisFrame ||
                   Gamepad.current.buttonEast.wasPressedThisFrame ||
                   Gamepad.current.buttonWest.wasPressedThisFrame ||
                   Gamepad.current.startButton.wasPressedThisFrame ||
                   Gamepad.current.selectButton.wasPressedThisFrame ||
                   Gamepad.current.leftShoulder.wasPressedThisFrame ||
                   Gamepad.current.rightShoulder.wasPressedThisFrame ||
                   Gamepad.current.leftStickButton.wasPressedThisFrame ||
                   Gamepad.current.rightStickButton.wasPressedThisFrame ||
                   Gamepad.current.dpad.up.wasPressedThisFrame ||
                   Gamepad.current.dpad.down.wasPressedThisFrame ||
                   Gamepad.current.dpad.left.wasPressedThisFrame ||
                   Gamepad.current.dpad.right.wasPressedThisFrame;
        }

        return false;
    }

    // Left stick, or the d-pad if the stick is resting.
    public static Vector2 GetNavigationVector()
    {
        Vector2 vector = Vector2.zero;

        if (Gamepad.current != null)
        {
            vector = Gamepad.current.leftStick.ReadValue();
            if (vector.sqrMagnitude < 0.0001f)
                vector = Gamepad.current.dpad.ReadValue();
        }

        if (vector.sqrMagnitude > 0.0001f)
            return vector;

        return Vector2.zero;
    }

    // Mouse clicked, scrolled or moved more than the dead zone.
    public static bool HasMouseInputThisFrame(float mouseMoveDeadzone)
    {
        if (LeftClickPressedThisFrame() ||
            (Mouse.current != null && Mouse.current.rightButton.wasPressedThisFrame) ||
            (Mouse.current != null && Mouse.current.middleButton.wasPressedThisFrame))
        {
            return true;
        }

        if (Mouse.current != null)
        {
            if (Mathf.Abs(Mouse.current.scroll.ReadValue().y) > 0.001f)
                return true;

            Vector2 delta = Mouse.current.delta.ReadValue();
            if (Mathf.Abs(delta.x) > mouseMoveDeadzone || Mathf.Abs(delta.y) > mouseMoveDeadzone)
                return true;
        }

        return false;
    }
}
