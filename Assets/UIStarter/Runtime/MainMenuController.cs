using UnityEngine;
using UnityEngine.SceneManagement;
#if UNITY_EDITOR
using UnityEditor;
#endif

/// <summary>Scene changes for menu buttons. Hook a button's OnClick to one of these methods.
/// The scene names are set in the Inspector and must be in the Build Settings.</summary>
public class MainMenuController : MonoBehaviour
{
    [SerializeField] private string gameSceneName = "MainScene";
    [SerializeField] private string homeSceneName = "StartScene";
    [SerializeField] private string winSceneName = "YouWinScene";
    [SerializeField] private string loseSceneName = "YouLoseScene";

    // Play button.
    public void StartGame()
    {
        LoadGameScene();
    }

    public void LoadGameScene()
    {
        Load(gameSceneName);
    }

    public void LoadHomeScene()
    {
        Load(homeSceneName);
    }

    public void LoadWinScene()
    {
        Load(winSceneName);
    }

    public void LoadLoseScene()
    {
        Load(loseSceneName);
    }

    // Reload the current level.
    public void RestartCurrentScene()
    {
        Time.timeScale = 1f;
        Scene activeScene = SceneManager.GetActiveScene();
        if (activeScene.IsValid() && !string.IsNullOrEmpty(activeScene.name))
            SceneManager.LoadScene(activeScene.name);
    }

    // Every scene change also unfreezes time, in case we left from the pause menu.
    private static void Load(string sceneName)
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(sceneName);
    }

    // Closes the game, or stops Play Mode inside the editor.
    public void QuitGame()
    {
#if UNITY_EDITOR
        EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
