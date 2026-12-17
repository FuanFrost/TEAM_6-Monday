using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using TMPro;
public class GameLoader : MonoBehaviour
{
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

