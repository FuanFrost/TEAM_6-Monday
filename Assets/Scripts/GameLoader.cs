using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using TMPro;
public class GameLoader : MonoBehaviour
{
    [SerializeField] private CookingGame.SubPanel controllerSetup;
    [SerializeField] private GameObject menuTitle;
    [SerializeField] private GameObject menuPreview;
    private bool pendingControllerSetup;

    private void Awake()
    {
        if (menuPreview != null) menuPreview.SetActive(true);
    }

    private void OnEnable() => InputSystem.onDeviceChange += OnDeviceChange;
    private void OnDisable() => InputSystem.onDeviceChange -= OnDeviceChange;

    private void OnDeviceChange(InputDevice device, InputDeviceChange change)
    {
        if (controllerSetup == null || controllerSetup.panel.activeSelf || !(device is Gamepad)) return;
        if (change == InputDeviceChange.Added || change == InputDeviceChange.Reconnected)
            pendingControllerSetup = true;
    }

    private void Update()
    {
        if (!pendingControllerSetup || CookingGame.SubPanel.AnyOpen ||
            controllerSetup.hideWhileOpen == null || !controllerSetup.hideWhileOpen.activeInHierarchy) return;
        pendingControllerSetup = false;
        if (Gamepad.all.Count > 0) controllerSetup.Open();
    }

    private void LateUpdate()
    {
        if (menuTitle == null || controllerSetup == null || controllerSetup.hideWhileOpen == null) return;
        bool show = controllerSetup.hideWhileOpen.activeInHierarchy;
        if (menuTitle.activeSelf != show) menuTitle.SetActive(show);
    }

    public void StartButtonPressed()
    {
        // One player: every device drives the single cook, so forget any controls chosen on the join screen.
        CookingGame.PlayerJoin.Clear();
        CookingGame.CoopSession.Choose(false);
        CookingGame.GameplayPause.ResetAll();
        SceneManager.LoadScene("LayoutScene");

    }

    /// <summary>Join screen Start button: two cooks, each with the control they joined with.</summary>
    public void StartJoinedCoopPressed()
    {
        // On the Confirm controls screen the same button only confirms (PlayerJoinMenu handles it).
        if (CookingGame.PlayerJoinMenu.ConfirmFlow) return;
        CookingGame.PlayerJoin.ReleaseUnplugged();
        if (!CookingGame.PlayerJoin.Ready) return;
        CookingGame.CoopSession.Choose(true);
        CookingGame.GameplayPause.ResetAll();
        SceneManager.LoadScene("LayoutScene");
    }

    /// <summary>Starts the same kitchen with two cooks sharing the keyboard (or a gamepad).</summary>
    public void StartCoopButtonPressed()
    {
        CookingGame.CoopSession.Choose(true);
        CookingGame.GameplayPause.ResetAll();
        SceneManager.LoadScene("LayoutScene");
    }


    public void QuitButtonPressed()
    {
        Application.Quit();
    }
}

