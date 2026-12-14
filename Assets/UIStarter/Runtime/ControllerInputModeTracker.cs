using UnityEngine;

/// <summary>Remembers whether the player is using a gamepad or mouse/keyboard.
/// It creates itself when the game starts; you do not need to add it to a scene.</summary>
public class ControllerInputModeTracker : MonoBehaviour
{
    [SerializeField] private float gamepadStickDeadzone = 0.35f;
    [SerializeField] private float mouseMoveDeadzone = 0.01f;

    public static bool IsControllerMode { get; private set; }

    // Runs before the first scene loads.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void CreateTracker()
    {
        if (FindFirstObjectByType<ControllerInputModeTracker>() != null)
            return;

        GameObject trackerObject = new GameObject(nameof(ControllerInputModeTracker));
        DontDestroyOnLoad(trackerObject);
        trackerObject.AddComponent<ControllerInputModeTracker>();
    }

    // Force gamepad mode.
    public static void NotifyControllerInput()
    {
        IsControllerMode = true;
    }

    // Force mouse/keyboard mode.
    public static void NotifyMouseKeyboardInput()
    {
        IsControllerMode = false;
    }

    // Switch mode depending on what was used last.
    private void Update()
    {
        if (HasMouseInputThisFrame() || HasKeyboardInputThisFrame())
        {
            IsControllerMode = false;
            return;
        }

        if (HasGamepadInputThisFrame())
            IsControllerMode = true;
    }

    private bool HasMouseInputThisFrame()
    {
        return InputCompat.HasMouseInputThisFrame(mouseMoveDeadzone);
    }

    private bool HasKeyboardInputThisFrame()
    {
        return InputCompat.AnyKeyboardKeyPressedThisFrame() && !HasGamepadButtonInputThisFrame();
    }

    private bool HasGamepadInputThisFrame()
    {
        return HasGamepadButtonInputThisFrame() ||
               Mathf.Abs(InputCompat.GetNavigationVector().x) > gamepadStickDeadzone ||
               Mathf.Abs(InputCompat.GetNavigationVector().y) > gamepadStickDeadzone;
    }

    private bool HasGamepadButtonInputThisFrame()
    {
        return InputCompat.AnyGamepadButtonPressedThisFrame();
    }
}
