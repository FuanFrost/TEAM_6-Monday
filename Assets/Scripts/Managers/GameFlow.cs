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

    // Lives are shared by both players; each player respawns on their own.
    private int currentLives;
    private int activeDamageRoutines;
    private bool goalReached;
    private bool gameEnded;
    private Player[] players = new Player[0];
    private readonly System.Collections.Generic.HashSet<Player> respawning = new System.Collections.Generic.HashSet<Player>();
    private BattlePauseMenuController pauseMenu;

    private bool transitionLocked => activeDamageRoutines > 0 || goalReached;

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

        currentLives = Mathf.Max(1, startingLives);

        if (uiManager != null)
            uiManager.Initialize(this);

        if (healthBarManager != null)
            healthBarManager.Initialize(currentLives);
    }

    private void Update()
    {
        // The pause menu must not open over a respawn or the win and game over panels.
        if (pauseMenu != null)
            pauseMenu.CanPause = CanPause;
    }

    // True while this player is hurt or waiting to respawn (they must not open questions).
    public bool IsRespawning(Player player)
    {
        return player != null && respawning.Contains(player);
    }

    public void HandlePlayerDamaged(Player damagedPlayer)
    {
        if (gameEnded || damagedPlayer == null || !IsKnownPlayer(damagedPlayer) || respawning.Contains(damagedPlayer))
            return;

        // A dead player must not stay stuck in a question; the pickup stays collectable.
        QuestionPickup.CloseQuestionFor(damagedPlayer);

        StartCoroutine(DamageRoutine(damagedPlayer));
    }

    public void HandlePlayerReachedGoal(Player goalPlayer)
    {
        // The first player to reach the goal wins for both.
        if (gameEnded || goalPlayer == null || !IsKnownPlayer(goalPlayer))
            return;

        gameEnded = true;
        goalReached = true;
        Time.timeScale = 0f;

        foreach (Player p in players)
        {
            p.SetControlEnabled(false);
            p.ResetState();
        }

        uiManager?.ShowWinPanel();
    }

    // Called when someone wins on points, so respawns and the pause menu stop.
    public void NotifyMatchWon()
    {
        gameEnded = true;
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

    private IEnumerator DamageRoutine(Player damaged)
    {
        respawning.Add(damaged);
        activeDamageRoutines++;
        currentLives = Mathf.Max(0, currentLives - 1);

        AudioManager.Instance?.PlayPlayerDamaged();
        uiManager?.PlayDamageFlash(damageFlashDuration);
        healthBarManager?.SetLives(currentLives);

        damaged.SetControlEnabled(false);
        damaged.Knockback();

        yield return new WaitForSeconds(respawnDelay);

        activeDamageRoutines--;
        respawning.Remove(damaged);

        // The other player may have won while this one was respawning.
        if (gameEnded)
            yield break;

        if (currentLives <= 0)
        {
            gameEnded = true;
            Time.timeScale = 0f;
            AudioManager.Instance?.PlayPlayerDeath();

            foreach (Player p in players)
                p.ResetState();

            uiManager?.ShowGameOverPanel();
            yield break;
        }

        RespawnPlayer(damaged);
        AudioManager.Instance?.PlayPlayerRespawn();
    }

    private void RespawnPlayer(Player respawned)
    {
        if (respawned == null)
            return;

        Vector3 respawnPosition = respawned.LastCheckpointPosition;
        if (!respawned.HasCheckpoint)
        {
            // The inspector spawn point belongs to the main player; the other one returns to where they started.
            respawnPosition = respawned == player && spawnPoint2 != null
                ? spawnPoint2.position
                : respawned.InitialSpawnPosition;
        }

        respawned.RespawnAt(respawnPosition);
        respawned.SetControlEnabled(true);
    }

    private bool IsKnownPlayer(Player candidate)
    {
        return System.Array.IndexOf(players, candidate) >= 0;
    }

    private void AutoAssignReferences()
    {
        // Both players, ordered P1 then P2.
        players = FindObjectsByType<Player>(FindObjectsSortMode.None);
        System.Array.Sort(players, (a, b) => a.PlayerNumber.CompareTo(b.PlayerNumber));

        if (player == null && players.Length > 0)
            player = players[0];

        pauseMenu = FindFirstObjectByType<BattlePauseMenuController>(FindObjectsInactive.Include);

        if (uiManager == null)
            uiManager = FindFirstObjectByType<UIManager>();

        if (healthBarManager == null)
            healthBarManager = FindFirstObjectByType<HealthBarManager>();
    }
}
