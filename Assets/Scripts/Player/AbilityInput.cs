using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Routes the player's Jump / Attack / Crouch input to the three on-screen ability buttons.
/// Why: the game logic already lives behind the buttons' onClick wiring (Bat, Bark, Duck), so
/// keyboard, gamepad and mouse all go through exactly one path and the buttons stay the single
/// source of truth. It also stops the UI from stealing Space/Enter after a click (the button
/// would stay "selected" and fire again), and ignores input while a menu or story is open.
/// Where to edit: add to the Player object (it needs the PlayerInput with Behavior =
/// Broadcast Messages) and drag the three buttons from the HUD into the fields below.
/// </summary>
public class AbilityInput : MonoBehaviour
{
    /// <summary>
    /// Set to true by the story/dialogue system while a conversation is running so no ability fires.
    /// Why static: the story director lives in another scene object and should not need a reference to the player.
    /// </summary>
    public static bool ExternalBlock;

    [Header("Buttons (HUD)")]
    [Tooltip("The Bat (float) button. Pressing Jump invokes its onClick if it is interactable.")]
    [SerializeField] private Button batButton;

    [Tooltip("The Bark button. Pressing Attack invokes its onClick if it is interactable.")]
    [SerializeField] private Button barkButton;

    [Tooltip("The Duck button. Pressing Crouch invokes its onClick if it is interactable.")]
    [SerializeField] private Button duckButton;

    /// <summary>True while any menu, pause screen or story blocks the abilities.</summary>
    private static bool Blocked => ExternalBlock || BattlePauseMenuController.InputBlocked;

    /// <summary>
    /// Removes keyboard/gamepad navigation from the three buttons so Space/Enter/A can never
    /// "click" a selected ability button a second time. Mouse clicks still work.
    /// </summary>
    private void Awake()
    {
        DisableNavigation(batButton);
        DisableNavigation(barkButton);
        DisableNavigation(duckButton);
    }

    /// <summary>
    /// Clears the EventSystem selection when a click left one of the ability buttons selected.
    /// Why: a selected button reacts to the Submit action (Space/Enter), repeating the ability.
    /// </summary>
    private void LateUpdate()
    {
        EventSystem es = EventSystem.current;
        if (es == null) return;

        GameObject selected = es.currentSelectedGameObject;
        if (selected == null) return;

        if (IsAbilityButton(selected, batButton) || IsAbilityButton(selected, barkButton) ||
            IsAbilityButton(selected, duckButton))
            es.SetSelectedGameObject(null);
    }

    /// <summary>PlayerInput message: Jump pressed. Triggers the Bat button. Fires on press only.</summary>
    public void OnJump(InputValue value)
    {
        if (value.isPressed) Press(batButton);
    }

    /// <summary>
    /// PlayerInput message: Attack pressed. Triggers the Bark button. Fires on press only.
    /// A mouse click over any UI element is ignored, otherwise clicking a menu button would also bark.
    /// </summary>
    public void OnAttack(InputValue value)
    {
        if (!value.isPressed) return;

        bool fromMouse = Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
        if (fromMouse && EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
            return;

        Press(barkButton);
    }

    /// <summary>PlayerInput message: Crouch pressed. Triggers the Duck button. Fires on press only.</summary>
    public void OnCrouch(InputValue value)
    {
        if (value.isPressed) Press(duckButton);
    }

    /// <summary>Invokes the button's onClick if input is allowed and the button is usable.</summary>
    private static void Press(Button button)
    {
        if (Blocked || button == null || !button.IsActive() || !button.interactable) return;
        button.onClick.Invoke();
    }

    /// <summary>Sets a button's navigation to None (null-safe).</summary>
    private static void DisableNavigation(Button button)
    {
        if (button == null) return;
        Navigation nav = button.navigation;
        nav.mode = Navigation.Mode.None;
        button.navigation = nav;
    }

    /// <summary>True if the selected object is the given button or one of its children.</summary>
    private static bool IsAbilityButton(GameObject selected, Button button)
    {
        return button != null && (selected == button.gameObject || selected.transform.IsChildOf(button.transform));
    }
}
