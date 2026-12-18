using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace CookingGame
{
    /// <summary>
    /// Opens and closes the pause menu. Structure follows the Wednesday project's pause controller,
    /// but input comes from the project's input action asset instead of reading devices directly.
    ///
    /// How it works:
    /// - The Pause action (Esc / Start) toggles the menu. Cancel (B / Esc) closes a sub-panel first,
    ///   then the menu itself.
    /// - Opening pauses the round (<see cref="KitchenRoundHost.PauseRound"/>) and freezes time through
    ///   <see cref="GameplayPause"/>, then selects the first button so keyboard and gamepad work at once.
    /// - It never opens during the results screen or while a key is being rebound.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PauseMenuController : MonoBehaviour
    {
        [Tooltip("Round to pause and resume.")]
        public KitchenRoundHost host;
        [Tooltip("Panel shown while paused. It starts disabled; this component stays on an always-active parent.")]
        public GameObject pausePanel;
        [Tooltip("Button selected when the menu opens (normally Resume).")]
        public Selectable firstSelected;
        [Tooltip("UI/Pause action (Esc, Start).")]
        public InputActionReference pauseAction;
        [Tooltip("UI/Cancel action (B, Esc). Closes a sub-panel first, then the menu.")]
        public InputActionReference cancelAction;
        [Tooltip("Panels opened from the pause menu (settings, controls). Cancel closes these before the menu.")]
        public GameObject[] subPanels = new GameObject[0];
        [Tooltip("Optional: the Resume button. It is greyed out and cannot be used while a joined gamepad is unplugged.")]
        public Button resumeButton;

        /// <summary>True while the pause menu is open.</summary>
        public static bool IsOpen { get; private set; }

        private bool enabledPause;
        private int lastToggleFrame = -1;
        private TMPro.TMP_Text resumeLabel;
        private string resumeText;

        private void OnEnable()
        {
            resumeLabel = resumeButton != null ? resumeButton.GetComponentInChildren<TMPro.TMP_Text>(true) : null;
            if (resumeLabel != null) resumeText = resumeLabel.text;
            if (pauseAction == null || cancelAction == null)
            {
                Debug.LogError("Assign the UI/Pause and UI/Cancel actions on Pause Menu Controller.", this);
                enabled = false;
                return;
            }
            // The UI input module only enables Navigate/Submit/Cancel, so Pause must be enabled here.
            enabledPause = !pauseAction.action.enabled;
            if (enabledPause) pauseAction.action.Enable();
            pauseAction.action.performed += OnPause;
            cancelAction.action.performed += OnCancel;
            PlayerJoin.DeviceLost += OnDeviceLost;
            PlayerJoin.DeviceRestored += OnDeviceRestored;
        }

        private void OnDisable()
        {
            if (pauseAction != null)
            {
                pauseAction.action.performed -= OnPause;
                if (enabledPause) pauseAction.action.Disable();
            }
            if (cancelAction != null) cancelAction.action.performed -= OnCancel;
            PlayerJoin.DeviceLost -= OnDeviceLost;
            PlayerJoin.DeviceRestored -= OnDeviceRestored;
            enabledPause = false;
            if (IsOpen) CloseNow();
        }

        // A joined gamepad was unplugged: pause so nobody loses the round, and keep it paused until it is back.
        private void OnDeviceLost(int slot)
        {
            if (!IsOpen && CanOpen()) Open();
            RefreshResume();
        }

        private void OnDeviceRestored(int slot) => RefreshResume();

        private void RefreshResume()
        {
            bool lost = PlayerJoin.AnyDeviceLost;
            if (resumeButton != null) resumeButton.interactable = !lost;
            if (resumeLabel != null) resumeLabel.text = lost ? "Reconnect Controller" : resumeText;
        }

        private void OnPause(InputAction.CallbackContext context)
        {
            // Esc is bound to both Pause and Cancel and the two callbacks can arrive in either order,
            // so only the first one in a frame counts (otherwise Esc would close and re-open the menu).
            if (lastToggleFrame == Time.frameCount || SubPanel.LastCloseFrame == Time.frameCount) return;
            if (IsOpen) { if (!SubPanel.AnyOpen) HandleBack(); }
            else if (CanOpen()) Open();
        }

        private void OnCancel(InputAction.CallbackContext context)
        {
            if (lastToggleFrame == Time.frameCount || SubPanel.LastCloseFrame == Time.frameCount) return;
            if (IsOpen && !SubPanel.AnyOpen) HandleBack();
        }

        private bool CanOpen()
        {
            if (SubPanel.AnyOpen) return false;
            if (Input.GameInput.IsRebinding || GameplayPause.ResultsShown) return false;
            return host == null || host.Round == null || host.Round.Snapshot.Phase != RoundPhase.Results;
        }

        /// <summary>Closes the topmost sub-panel, or the menu when none is open.</summary>
        private void HandleBack()
        {
            if (Input.GameInput.IsRebinding) return; // Esc cancels the rebind, not the menu.
            lastToggleFrame = Time.frameCount;
            foreach (GameObject panel in subPanels)
            {
                if (panel != null && panel.activeSelf)
                {
                    panel.SetActive(false);
                    SelectFirst();
                    return;
                }
            }
            Close();
        }

        /// <summary>Pauses the round and shows the menu.</summary>
        public void Open()
        {
            if (IsOpen) return;
            lastToggleFrame = Time.frameCount;
            IsOpen = true;
            host?.PauseRound();
            GameplayPause.SetMenuOpen(true);
            if (pausePanel != null) pausePanel.SetActive(true);
            RefreshResume();
            SelectFirst();
        }

        /// <summary>
        /// Hides the menu and resumes the round. Also wired to the Resume button.
        /// Does nothing while a joined gamepad is unplugged: the round stays paused until it is back.
        /// </summary>
        public void Close()
        {
            if (!IsOpen || PlayerJoin.AnyDeviceLost) return;
            CloseNow();
        }

        private void CloseNow()
        {
            if (!IsOpen) return;
            IsOpen = false;
            foreach (GameObject panel in subPanels)
                if (panel != null) panel.SetActive(false);
            if (pausePanel != null) pausePanel.SetActive(false);
            host?.ResumeRound();
            GameplayPause.SetMenuOpen(false);
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
        }

        /// <summary>Wired to the Main Menu button: leaves the match.</summary>
        public void BackToMainMenu()
        {
            IsOpen = false;
            GameplayPause.ResetAll();
            UnityEngine.SceneManagement.SceneManager.LoadScene("MainMenu");
        }

        private void SelectFirst()
        {
            if (EventSystem.current != null && firstSelected != null)
            {
                var target = firstSelected.IsInteractable() ? firstSelected : firstSelected.FindSelectableOnDown();
                EventSystem.current.SetSelectedGameObject(target != null ? target.gameObject : null);
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => IsOpen = false;
    }
}
