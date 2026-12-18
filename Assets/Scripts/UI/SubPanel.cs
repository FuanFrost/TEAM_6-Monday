using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace CookingGame
{
    /// <summary>
    /// A panel opened from a menu (settings, controls, credits). Opening it hides the menu buttons' focus
    /// and selects the panel's first control; Cancel (Esc / B) or the Back button closes it and gives
    /// focus back to the button that opened it. Works in the main menu and in the pause menu.
    /// </summary>
    public sealed class SubPanel : MonoBehaviour
    {
        [Tooltip("Panel to show. This component stays on an always-active parent.")]
        public GameObject panel;
        [Tooltip("Control selected when the panel opens.")]
        public Selectable firstSelected;
        [Tooltip("Menu button that opened the panel; it gets focus back on close.")]
        public Selectable opener;
        [Tooltip("Optional menu panel hidden while this panel is open (so two panels never overlap).")]
        public GameObject hideWhileOpen;
        [Tooltip("UI/Cancel action.")]
        public InputActionReference cancelAction;

        /// <summary>True while any sub panel is open; the pause menu uses it to stay open behind them.</summary>
        public static bool AnyOpen { get; private set; }
        /// <summary>Frame in which a sub panel last closed (stops one Esc from also closing the menu below).</summary>
        public static int LastCloseFrame { get; private set; } = -10;

        private int lastRebindFrame = -10;

        private void OnEnable()
        {
            if (cancelAction != null) cancelAction.action.performed += OnCancel;
        }

        private void OnDisable()
        {
            if (cancelAction != null) cancelAction.action.performed -= OnCancel;
            if (panel != null && panel.activeSelf) Close();
        }

        private void Update()
        {
            if (Input.GameInput.IsRebinding) lastRebindFrame = Time.frameCount;
        }

        /// <summary>Wired to the button that opens the panel.</summary>
        public void Open()
        {
            if (panel == null) return;
            panel.SetActive(true);
            if (hideWhileOpen != null) hideWhileOpen.SetActive(false);
            AnyOpen = true;
            if (EventSystem.current != null && firstSelected != null)
                EventSystem.current.SetSelectedGameObject(firstSelected.gameObject);
        }

        /// <summary>Wired to the panel's Back button.</summary>
        public void Close()
        {
            if (panel == null || !panel.activeSelf) return;
            panel.SetActive(false);
            if (hideWhileOpen != null) hideWhileOpen.SetActive(true);
            AnyOpen = false;
            LastCloseFrame = Time.frameCount;
            if (EventSystem.current != null && opener != null)
                EventSystem.current.SetSelectedGameObject(opener.gameObject);
        }

        private void OnCancel(InputAction.CallbackContext context)
        {
            // Esc also cancels a key rebind; do not close the panel for that same press.
            if (panel == null || !panel.activeInHierarchy || LastCloseFrame == Time.frameCount ||
                Time.frameCount - lastRebindFrame <= 1) return;
            Close();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() { AnyOpen = false; LastCloseFrame = -10; }
    }
}
