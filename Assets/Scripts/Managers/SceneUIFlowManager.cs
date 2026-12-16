
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class SceneUIFlowManager : MonoBehaviour
{
    private enum MusicOnStart
    {
        None,
        MainMenu,
        Gameplay
    }

    [Header("Scene Names")]
    [SerializeField] private string mainMenuSceneName = "MainMenu";
    [SerializeField] private string gameplaySceneName = "Gameplay";

    [Header("Scene References")]
    [SerializeField] private GameFlow gameFlow;

    [Header("Panels")]
    [SerializeField] private GameObject mainPanel;
    [SerializeField] private GameObject settingsPanel;
    [SerializeField] private GameObject pausePanel;
    [SerializeField] private GameObject pauseSettingsPanel;
    [SerializeField] private GameObject gameOverPanel;
    [SerializeField] private GameObject winPanel;

    [Header("Behavior")]
    [SerializeField] private bool listenForPauseInput;
    [SerializeField] private MusicOnStart musicOnStart = MusicOnStart.None;

    private bool gameFinished;

    private void Start()
    {
        AutoAssignReferences();

        PlayConfiguredMusic();

        InitializePanelStates();

        gameFinished = false;
    }

    private void Update()
    {
        // Don't allow pausing after winning or losing.
        if (gameFinished)
            return;

        // Don't allow pausing while a question is open.
        if (QuestionPickup.ActivePickup != null)
            return;

        if (!listenForPauseInput)
            return;

        if (Keyboard.current == null ||
            !Keyboard.current.escapeKey.wasPressedThisFrame)
            return;

        TogglePause();
    }

    public void LoadMainMenu()
    {
        ResumeGameplayState();

        SceneManager.LoadScene(mainMenuSceneName);
    }

    public void LoadMainMenuScene()
    {
        LoadMainMenu();
    }

    public void LoadGameplay()
    {
        ResumeGameplayState();

        SceneManager.LoadScene(gameplaySceneName);
    }

    public void LoadGameplayScene()
    {
        LoadGameplay();
    }

    public void RestartLevel()
    {
        ResumeGameplayState();

        Scene currentScene = SceneManager.GetActiveScene();

        SceneManager.LoadScene(currentScene.name);
    }

    public void RestartActiveScene()
    {
        RestartLevel();
    }

    public void QuitGame()
    {
        ResumeGameplayState();

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    public void TogglePause()
    {
        if (!CanPause() || gameFinished)
            return;

        // Prevent pausing while answering a question.
        if (QuestionPickup.ActivePickup != null)
            return;

        if (pauseSettingsPanel != null &&
            pauseSettingsPanel.activeSelf)
        {
            ClosePauseSettingsPanel();
            return;
        }

        if (pausePanel != null && pausePanel.activeSelf)
            ResumeGameplay();
        else
            OpenPausePanel();
    }

    public void OpenPausePanel()
    {
        if (!CanPause() || gameFinished)
            return;

        if (QuestionPickup.ActivePickup != null)
            return;

        SetGameplayPaused(true);

        HidePanel(pauseSettingsPanel);

        ShowPanel(pausePanel);

        AudioManager.Instance?.PlayPanelOpen();
    }

    public void PauseGameplay()
    {
        OpenPausePanel();
    }

    public void ResumeGameplay()
    {
        if (gameFinished)
            return;

        HidePanel(pausePanel);
        HidePanel(pauseSettingsPanel);

        ResumeGameplayState();

        AudioManager.Instance?.PlayPanelClose();
    }

    public void OpenMainMenuSettingsPanel()
    {
        HidePanel(mainPanel);

        ShowPanel(settingsPanel);

        AudioManager.Instance?.PlayPanelOpen();
    }

    public void CloseMainMenuSettingsPanel()
    {
        HidePanel(settingsPanel);

        ShowPanel(mainPanel);

        AudioManager.Instance?.PlayPanelClose();
    }

    public void OpenPauseSettingsPanel()
    {
        if (gameFinished)
            return;

        SetGameplayPaused(true);

        HidePanel(pausePanel);

        ShowPanel(pauseSettingsPanel);

        AudioManager.Instance?.PlayPanelOpen();
    }

    public void ClosePauseSettingsPanel()
    {
        HidePanel(pauseSettingsPanel);

        ShowPanel(pausePanel);

        AudioManager.Instance?.PlayPanelClose();
    }

    public void OpenSettingsPanel()
    {
        if (pausePanel != null || pauseSettingsPanel != null)
            OpenPauseSettingsPanel();
        else
            OpenMainMenuSettingsPanel();
    }

    public void CloseSettingsPanel()
    {
        if (pauseSettingsPanel != null &&
            pauseSettingsPanel.activeSelf)
        {
            ClosePauseSettingsPanel();
        }
        else
        {
            CloseMainMenuSettingsPanel();
        }
    }

    public void OpenGameOverPanel()
    {
        gameFinished = true;

        SetGameplayPaused(true);

        HidePanel(pausePanel);
        HidePanel(pauseSettingsPanel);

        ShowPanel(gameOverPanel);

        AudioManager.Instance?.PlayPanelOpen();
    }

    public void OpenWinPanel()
    {
        if (gameFinished)
            return;

        gameFinished = true;

        SetGameplayPaused(true);

        HidePanel(pausePanel);
        HidePanel(pauseSettingsPanel);
        HidePanel(gameOverPanel);

        ShowPanel(winPanel);

        AudioManager.Instance?.PlayPanelOpen();
    }

    private void InitializePanelStates()
    {
        HidePanel(settingsPanel);
        HidePanel(pausePanel);
        HidePanel(pauseSettingsPanel);
        HidePanel(gameOverPanel);
        HidePanel(winPanel);

        if (mainPanel != null)
            ShowPanel(mainPanel);
    }

    private void PlayConfiguredMusic()
    {
        if (AudioManager.Instance == null)
            return;

        switch (musicOnStart)
        {
            case MusicOnStart.MainMenu:
                AudioManager.Instance.PlayMainMenuMusic();
                break;

            case MusicOnStart.Gameplay:
                AudioManager.Instance.PlayGameplayMusic();
                break;
        }
    }

    private void AutoAssignReferences()
    {
        if (gameFlow == null)
            gameFlow = FindFirstObjectByType<GameFlow>();
    }

    private bool CanPause()
    {
        return gameFlow == null || gameFlow.CanPause;
    }

    private void SetGameplayPaused(bool paused)
    {
        Time.timeScale = paused ? 0f : 1f;

        SetAllPlayerControlsEnabled(!paused);
    }

    private void ResumeGameplayState()
    {
        Time.timeScale = 1f;

        SetAllPlayerControlsEnabled(true);
    }

    private void SetAllPlayerControlsEnabled(bool enabled)
    {
        Player[] players =
            FindObjectsByType<Player>(FindObjectsSortMode.None);

        foreach (Player currentPlayer in players)
        {
            // Never enable movement while a question is open.
            if (QuestionPickup.ActivePickup != null)
            {
                if (QuestionPickup.ActivePickup.IsPlayerAnswering(currentPlayer))
                    currentPlayer.SetControlEnabled(false);

                continue;
            }

            currentPlayer.SetControlEnabled(enabled);
        }
    }

    private void ShowPanel(GameObject panel)
    {
        if (panel != null)
            panel.SetActive(true);
    }

    private void HidePanel(GameObject panel)
    {
        if (panel != null)
            panel.SetActive(false);
    }
}