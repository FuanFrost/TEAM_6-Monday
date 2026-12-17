using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using TMPro;
public class GameOverScript : MonoBehaviour
{

    public GameObject gameParent;
    public GameObject gameOverParent;

    public void GameOver()
    {
        //gameParent.SetActive(false);
        //gameOverParent.SetActive(true);

    }

    public void RetryButtonPressed()
    {
        CookingGame.GameplayPause.ResetAll(); // The results screen froze time; run it again before reloading.

        //SceneManager.LoadScene("GameScene");

        //gameOverParent.SetActive(false);
        //gameParent.SetActive(true);

        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);

    }


    public void BackToMenuButtonPressed()
    {

        //gameOverParent.SetActive(false);
        //gameParent.SetActive(true);
        CookingGame.GameplayPause.ResetAll();
        SceneManager.LoadScene("MainMenu");
    }

}
