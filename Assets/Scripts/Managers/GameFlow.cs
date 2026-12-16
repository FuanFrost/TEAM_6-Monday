using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class GameFlow : MonoBehaviour
{
    public static GameFlow Instance { get; private set; }

    [Header("References")]
    [SerializeField] private Player player;
    [SerializeField] private Transform spawnPoint2;
    [SerializeField] private UIManager uiManager;
    [SerializeField] private HealthBarManager healthBarManager;

    [Header("Lives")]
    [SerializeField] private int startingLives = 3;

    [Header("Timing")]
    [SerializeField] private float respawnDelay = 0.35f;
    [SerializeField] private float damageFlashDuration = 0.12f;

    private int currentLives;
    private bool transitionLocked;
    private bool gameEnded;
    private Vector3 fallbackSpawnPoint;

    public int CurrentLives => currentLives;
    public int StartingLives => startingLives;
    public bool IsGameEnded => gameEnded;
    public bool IsTransitionLocked => transitionLocked;
    public bool CanPause => !gameEnded && !transitionLocked;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
    }

    private void Start()
    {
        AutoAssignReferences();

        if (player != null)
            fallbackSpawnPoint = player.transform.position;

        currentLives = Mathf.Max(1, startingLives);

        if (uiManager != null)
            uiManager.Initialize(this);

        if (healthBarManager != null)
            healthBarManager.Initialize(currentLives);
    }

    public void HandlePlayerDamaged(Player damagedPlayer)
    {
        if (gameEnded || transitionLocked || damagedPlayer == null || damagedPlayer != player)
            return;

        StartCoroutine(DamageRoutine());
    }

    public void HandlePlayerReachedGoal(Player goalPlayer)
    {
        if (gameEnded || goalPlayer == null || goalPlayer != player)
            return;

        gameEnded = true;
        transitionLocked = true;
        Time.timeScale = 0f;

        player.SetControlEnabled(false);
        player.ResetState();
        uiManager?.ShowWinPanel();
    }

    public void RestartLevel()
    {
        Time.timeScale = 1f;
        Scene currentScene = SceneManager.GetActiveScene();
        SceneManager.LoadScene(currentScene.buildIndex);
    }

    public void ReturnToMainMenu()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene("MainMenuScene");
    }

    public void ExitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private IEnumerator DamageRoutine()
    {
        transitionLocked = true;
        currentLives = Mathf.Max(0, currentLives - 1);

        AudioManager.Instance?.PlayPlayerDamaged();
        uiManager?.PlayDamageFlash(damageFlashDuration);
        healthBarManager?.SetLives(currentLives);

        player.SetControlEnabled(false);
        player.Knockback();

        yield return new WaitForSeconds(respawnDelay);

        if (currentLives <= 0)
        {
            gameEnded = true;
            Time.timeScale = 0f;
            AudioManager.Instance?.PlayPlayerDeath();
            player.ResetState();
            uiManager?.ShowGameOverPanel();
            yield break;
        }

        RespawnPlayer();
        AudioManager.Instance?.PlayPlayerRespawn();
        transitionLocked = false;
    }

    private void RespawnPlayer()
    {
        if (player == null)
            return;

        Vector3 respawnPosition = player.LastCheckpointPosition;
        if (!player.HasCheckpoint)
            respawnPosition = spawnPoint2 != null ? spawnPoint2.position : fallbackSpawnPoint;

        player.RespawnAt(respawnPosition);
        player.SetControlEnabled(true);
    }

    private void AutoAssignReferences()
    {
        if (player == null)
            player = FindFirstObjectByType<Player>();

        if (uiManager == null)
            uiManager = FindFirstObjectByType<UIManager>();

        if (healthBarManager == null)
            healthBarManager = FindFirstObjectByType<HealthBarManager>();
    }
}
