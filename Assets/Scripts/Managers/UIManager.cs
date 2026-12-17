
using System.Collections;
using TMPro;
using UnityEngine;

/// <summary>
/// Scores, the winner, and the win / game over panels. A player wins by reaching the winning
/// score, or when the other player runs out of lives (see PlayerOutOfLives).
/// </summary>
public class UIManager : MonoBehaviour
{
    public static UIManager Instance { get; private set; }

    [Header("Players")]
    [SerializeField] private Player player1;
    [SerializeField] private Player player2;

    [Header("Winning Conditions")]
    [SerializeField, Min(1)] private int winningScore = 15;
    [SerializeField] private TMP_Text winnerText;
    [Tooltip("Big title of the end screen: VICTORY when someone wins, GAME OVER when lives run out.")]
    [SerializeField] private TMP_Text panelTitleText;
    [SerializeField] private TMP_Text pointsNeededText;

    private bool hasWinner;
    public bool HasWinner => hasWinner;

    [Header("Player Icon")]
    [SerializeField] private SpriteRenderer playerIconRenderer;
    [SerializeField] private Sprite normalPlayerIcon;
    [SerializeField] private Sprite damagedPlayerIcon;

    [Header("Panels")]
    [SerializeField] private GameObject gameOverPanel;
    [SerializeField] private GameObject youWinPanel;
    [SerializeField] private float panelFadeDuration = 0.2f;

    private Coroutine damageFlashRoutine;
    private Coroutine panelRoutine;

    private GameFlow gameFlow;

    private CanvasGroup gameOverCanvasGroup;
    private CanvasGroup winCanvasGroup;

    private void Awake()
    {
        if (Instance == null || Instance == this)
            Instance = this;

        if (playerIconRenderer == null)
        {
            GameObject iconObject = GameObject.Find("Player Icon");

            if (iconObject != null)
                playerIconRenderer = iconObject.GetComponent<SpriteRenderer>();
        }

        if (playerIconRenderer != null && normalPlayerIcon == null)
            normalPlayerIcon = playerIconRenderer.sprite;

        CachePanelGroups();
        HideAllPanels();
        pointsNeededText.text = $"First to {winningScore} pts wins";
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    public void Initialize(GameFlow flow)
    {
        gameFlow = flow;

        CachePanelGroups();
        HideAllPanels();

        hasWinner = false;
    }

    // Checks whether either player has reached the winning score.
    public void CheckWinner()
    {
        if (hasWinner)
            return;

        if (player1 != null && player1.Score >= winningScore)
        {
            DeclareWinner(player1);
        }
        else if (player2 != null && player2.Score >= winningScore)
        {
            DeclareWinner(player2);
        }
    }

    private void DeclareWinner(Player winner)
    {
        if (hasWinner || winner == null)
            return;

        hasWinner = true;
        Sfx.Play(Sound.Win);

        if (winnerText != null)
        {
            winnerText.text = $"PLAYER {winner.PlayerNumber} WINS!";
        }

        if (panelTitleText != null)
            panelTitleText.text = "VICTORY!";

        Debug.Log($"PLAYER {winner.PlayerNumber} WINS!");

        // Disable both players.
        if (player1 != null)
            player1.SetControlEnabled(false);

        if (player2 != null)
            player2.SetControlEnabled(false);

        gameFlow?.NotifyMatchWon();
        ShowWinPanel();
    }

    /// <summary>A player ran out of lives, so the other one wins.</summary>
    public void PlayerOutOfLives(Player loser)
    {
        Player winner = loser == player1 ? player2 : player1;

        if (winner == null)
        {
            ShowGameOverPanel();
            return;
        }

        DeclareWinner(winner);
    }

    public void PlayDamageFlash(float duration)
    {
        if (playerIconRenderer == null || damagedPlayerIcon == null)
            return;

        if (damageFlashRoutine != null)
            StopCoroutine(damageFlashRoutine);

        damageFlashRoutine = StartCoroutine(DamageFlashRoutine(duration));
    }

    public void ShowGameOverPanel()
    {
        QuestionPickup.CloseActiveQuestion();
        AudioManager.Instance?.PlayPanelOpen();

        // The win and game over screens share one panel, so clear the "Player X wins" line.
        if (winnerText != null && !hasWinner)
            winnerText.text = "Out of lives";

        if (panelTitleText != null && !hasWinner)
            panelTitleText.text = "GAME OVER";

        // Same panel for both: hiding "the other one" would hide the game over screen right after showing it.
        CanvasGroup panelToHide = winCanvasGroup == gameOverCanvasGroup ? null : winCanvasGroup;
        TransitionToPanel(gameOverCanvasGroup, panelToHide);
    }

   
    public void ShowWinPanel()
    {
        QuestionPickup.CloseActiveQuestion();
        AudioManager.Instance?.PlayPanelOpen();

        if (youWinPanel == null)
        {
            Debug.LogError("You Win Panel is not assigned!");
            return;
        }

        youWinPanel.SetActive(true);

        CanvasGroup canvasGroup =
            youWinPanel.GetComponent<CanvasGroup>();

        if (canvasGroup == null)
            canvasGroup = youWinPanel.AddComponent<CanvasGroup>();

        canvasGroup.alpha = 1f;
        canvasGroup.interactable = true;
        canvasGroup.blocksRaycasts = true;

        SceneUIFlowManager sceneUI =
            FindFirstObjectByType<SceneUIFlowManager>();

        if (sceneUI != null)
            sceneUI.OpenWinPanel();

        Debug.Log("Win panel successfully displayed!");
    }

    public void RestartLevel()
    {
        if (gameFlow != null)
            gameFlow.RestartLevel();
        else
        {
            SceneUIFlowManager sceneUI =
                FindFirstObjectByType<SceneUIFlowManager>();

            sceneUI?.RestartLevel();
        }
    }

    public void ExitGame()
    {
        if (gameFlow != null)
            gameFlow.ReturnToMainMenu();
        else
        {
            SceneUIFlowManager sceneUI =
                FindFirstObjectByType<SceneUIFlowManager>();

            sceneUI?.LoadMainMenu();
        }
    }

    private IEnumerator DamageFlashRoutine(float duration)
    {
        playerIconRenderer.sprite = damagedPlayerIcon;

        yield return new WaitForSeconds(duration);

        playerIconRenderer.sprite = normalPlayerIcon;

        damageFlashRoutine = null;
    }

    private void HideAllPanels()
    {
        HidePanelImmediate(gameOverCanvasGroup);
        HidePanelImmediate(winCanvasGroup);
    }

    private void CachePanelGroups()
    {
        gameOverCanvasGroup = GetOrAddCanvasGroup(gameOverPanel);
        winCanvasGroup = GetOrAddCanvasGroup(youWinPanel);
    }

    private void TransitionToPanel(CanvasGroup showPanel, CanvasGroup hidePanel)
    {
        if (panelRoutine != null)
            StopCoroutine(panelRoutine);

        panelRoutine = StartCoroutine(
            TransitionRoutine(showPanel, hidePanel)
        );
    }

    private IEnumerator TransitionRoutine(
        CanvasGroup showPanel,
        CanvasGroup hidePanel)
    {
        if (showPanel != null)
        {
            showPanel.gameObject.SetActive(true);
            showPanel.interactable = false;
            showPanel.blocksRaycasts = false;
        }

        float elapsed = 0f;

        float showStart = showPanel != null ? showPanel.alpha : 0f;
        float hideStart = hidePanel != null ? hidePanel.alpha : 0f;

        while (elapsed < panelFadeDuration)
        {
            elapsed += Time.unscaledDeltaTime;

            float progress = panelFadeDuration <= 0f
                ? 1f
                : Mathf.Clamp01(elapsed / panelFadeDuration);

            if (showPanel != null)
                showPanel.alpha = Mathf.Lerp(showStart, 1f, progress);

            if (hidePanel != null)
                hidePanel.alpha = Mathf.Lerp(hideStart, 0f, progress);

            yield return null;
        }

        ShowPanelImmediate(showPanel);
        HidePanelImmediate(hidePanel);

        panelRoutine = null;
    }

    private CanvasGroup GetOrAddCanvasGroup(GameObject panel)
    {
        if (panel == null)
            return null;

        CanvasGroup canvasGroup = panel.GetComponent<CanvasGroup>();

        if (canvasGroup == null)
            canvasGroup = panel.AddComponent<CanvasGroup>();

        return canvasGroup;
    }

    private void ShowPanelImmediate(CanvasGroup panel)
    {
        if (panel == null)
            return;

        panel.gameObject.SetActive(true);
        panel.alpha = 1f;
        panel.interactable = true;
        panel.blocksRaycasts = true;
    }

    private void HidePanelImmediate(CanvasGroup panel)
    {
        if (panel == null)
            return;

        panel.alpha = 0f;
        panel.interactable = false;
        panel.blocksRaycasts = false;
        panel.gameObject.SetActive(false);
    }
}
