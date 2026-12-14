using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>Pause menu: opens with Escape or Start, freezes time and selects the first button.
/// Gameplay scripts should check InputBlocked before reading input.</summary>
public class BattlePauseMenuController : MonoBehaviour
{
    [Header("Pause UI")]
    [SerializeField] private GameObject pauseUiRoot;
    [SerializeField] private Transform navigationRoot;
    [SerializeField] private Selectable initialSelection;
    [SerializeField] private UICanvasSelectionFrame selectionFrame;
    [SerializeField] private ControllerUINavigationController navigationController;
    [SerializeField] private bool hidePauseUiRootWhenClosed = true;
    [SerializeField] private bool pauseGameTime = true;
    [SerializeField] private float inputBlockDurationAfterPauseClose = 0.2f;

    [Header("Input")]
    [SerializeField] private bool startButtonTogglesPause = true;
    [SerializeField] private bool eastButtonClosesPause = true;

    public static bool IsPauseMenuOpen { get; private set; }

    // True while paused and briefly after, so the button that closes the menu does not also jump.
    public static bool InputBlocked => IsPauseMenuOpen || Time.unscaledTime < blockedUntil;
    private static float blockedUntil;

    // Set false while a result screen or cutscene is up.
    public bool CanPause { get; set; } = true;

    private bool previousEastPressed;
    private float previousTimeScale = 1f;

    // Start the level with the menu closed.
    private void Awake()
    {
        AutoAssignMissingReferences();
        SetPauseOpen(false, true);
    }

    // Find anything that was not set in the Inspector.
    private void AutoAssignMissingReferences()
    {
        if (pauseUiRoot == null)
            pauseUiRoot = FindChildGameObjectByName(transform.root, "Pause Panel");

        if (navigationRoot == null && pauseUiRoot != null)
            navigationRoot = pauseUiRoot.transform;

        if (initialSelection == null && navigationRoot != null)
            initialSelection = GetFirstUsableSelectable();

        if (selectionFrame == null)
            selectionFrame = FindFirstObjectByType<UICanvasSelectionFrame>(FindObjectsInactive.Include);

        if (navigationController == null)
            navigationController = FindFirstObjectByType<ControllerUINavigationController>(FindObjectsInactive.Include);
    }

    // Search all children, including hidden ones.
    private GameObject FindChildGameObjectByName(Transform root, string childName)
    {
        if (root == null || string.IsNullOrWhiteSpace(childName))
            return null;

        Transform[] children = root.GetComponentsInChildren<Transform>(true);
        for (int i = 0; i < children.Length; i++)
        {
            if (children[i] != null && children[i].name == childName)
                return children[i].gameObject;
        }

        return null;
    }

    private void OnDestroy()
    {
        // Leaving the scene while paused must not freeze the next one.
        if (!IsPauseMenuOpen)
            return;

        IsPauseMenuOpen = false;
        if (pauseGameTime)
            Time.timeScale = 1f;
    }

    // Listen for the pause buttons every frame.
    private void Update()
    {
        if (!CanPause)
        {
            if (IsPauseMenuOpen)
                SetPauseOpen(false);

            return;
        }

        // The settings screen handles Back itself; do not close the pause menu at the same time.
        if (SettingsMenu.IsOpen)
        {
            previousEastPressed = InputCompat.GamepadEastHeld();
            return;
        }

        HandleGamepadInput();
        HandlePauseInput();
    }

    // For UI buttons.
    public void OpenPauseMenu()
    {
        SetPauseOpen(true);
    }

    // For the Resume button.
    public void ClosePauseMenu()
    {
        SetPauseOpen(false);
    }

    // Open if closed, close if open.
    public void TogglePauseMenu()
    {
        SetPauseOpen(!IsPauseMenuOpen);
    }

    // Start or Escape toggles the menu.
    private void HandlePauseInput()
    {
        if (!startButtonTogglesPause)
            return;

        if (InputCompat.GamepadStartPressedThisFrame())
        {
            ControllerInputModeTracker.NotifyControllerInput();
            TogglePauseMenu();
            return;
        }

        if (InputCompat.EscapePressedThisFrame())
        {
            ControllerInputModeTracker.NotifyMouseKeyboardInput();
            TogglePauseMenu();
        }
    }

    // B closes the menu. We compare with the last frame to react only once.
    private void HandleGamepadInput()
    {
        bool eastPressed = InputCompat.GamepadEastHeld();
        if (eastButtonClosesPause && IsPauseMenuOpen && eastPressed && !previousEastPressed)
        {
            ControllerInputModeTracker.NotifyControllerInput();
            SetPauseOpen(false);
        }

        previousEastPressed = eastPressed;
    }

    // The one place that opens or closes the menu.
    private void SetPauseOpen(bool open, bool instant = false)
    {
        if (!instant && !open && IsPauseMenuOpen)
            blockedUntil = Time.unscaledTime + inputBlockDurationAfterPauseClose;

        // Closing a menu that was never open must not touch the time scale.
        bool changed = open != IsPauseMenuOpen;
        IsPauseMenuOpen = open;

        if (open && changed)
            Sfx.Play(Sound.PauseOpen);

        if (pauseGameTime && changed)
        {
            if (open)
            {
                previousTimeScale = Time.timeScale;
                Time.timeScale = 0f;
            }
            else
            {
                Time.timeScale = previousTimeScale <= 0f ? 1f : previousTimeScale;
            }
        }

        if (pauseUiRoot != null && hidePauseUiRootWhenClosed)
            pauseUiRoot.SetActive(open);

        if (open)
        {
            if (navigationController != null)
                navigationController.RefreshNavigation();

            if (ControllerInputModeTracker.IsControllerMode)
                SelectInitialButton();

            return;
        }

        if (!instant)
            ClearPauseSelection();
    }

    // Gamepad players need a button selected to move around.
    private void SelectInitialButton()
    {
        if (EventSystem.current == null)
            return;

        Selectable selection = IsSelectableUsable(initialSelection)
            ? initialSelection
            : GetFirstUsableSelectable();

        if (selection != null)
            EventSystem.current.SetSelectedGameObject(selection.gameObject);
    }

    // First visible, clickable element in the menu.
    private Selectable GetFirstUsableSelectable()
    {
        if (navigationRoot == null)
            return null;

        Selectable[] selectables = navigationRoot.GetComponentsInChildren<Selectable>(true);
        for (int i = 0; i < selectables.Length; i++)
        {
            if (IsSelectableUsable(selectables[i]))
                return selectables[i];
        }

        return null;
    }

    // Visible and clickable.
    private bool IsSelectableUsable(Selectable selectable)
    {
        return selectable != null &&
               selectable.gameObject.activeInHierarchy &&
               selectable.IsInteractable();
    }

    // Remove the highlight when the menu closes.
    private void ClearPauseSelection()
    {
        if (EventSystem.current == null)
            return;

        GameObject selectedObject = EventSystem.current.currentSelectedGameObject;
        if (selectedObject == null)
            return;

        Transform root = navigationRoot != null
            ? navigationRoot
            : pauseUiRoot != null
                ? pauseUiRoot.transform
                : null;

        if (root != null && selectedObject.transform.IsChildOf(root))
            EventSystem.current.SetSelectedGameObject(null);
    }
}
