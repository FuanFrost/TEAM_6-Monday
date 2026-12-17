using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using TMPro;
public class GameLoader : MonoBehaviour
{
    public void StartButtonPressed()
    {
        CookingGame.CoopSession.Choose(false);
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

