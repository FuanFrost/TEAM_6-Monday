using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using TMPro;
public class GameLoader : MonoBehaviour
{
    public void StartButtonPressed()
    {
        CookingGame.GameplayPause.ResetAll();
        SceneManager.LoadScene("LayoutScene");

    }


    public void QuitButtonPressed()
    {
        Application.Quit();
    }
}

