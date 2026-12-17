using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Runs the match: each player's lives, damage and respawn, and the end of the match.
///
/// - Every player has their own lives. Losing the last one ends the match and the OTHER player wins.
/// - A damaged player is locked for a short respawn delay, then returns to their last checkpoint.
/// - Winning on points is handled by UIManager, which tells this class through NotifyMatchWon.
/// </summary>
public class GameFlow : MonoBehaviour
{
    public static GameFlow Instance { get; private set; }

    [Header("References")]
    [SerializeField] private Player player;
    [SerializeField] private Transform spawnPoint2;
    [SerializeField] private UIManager uiManager;
    [Tooltip("Hearts of Player 1.")]
    [SerializeField] private HealthBarManager healthBarManager;
    [Tooltip("Hearts of Player 2.")]
    [SerializeField] private HealthBarManager healthBarManagerP2;

    [Header("Lives")]
    [Tooltip("Lives each player starts with. When one runs out, the other player wins.")]
    [SerializeField] private int startingLives = 3;

    [Header("Timing")]
    [SerializeField] private float respawnDelay = 0.35f;
    [SerializeField] private float damageFlashDuration = 0.12f;

    // Each player has their own lives and respawns on their own.
    private readonly int[] lives = new int[2];
    private int activeDamageRoutines;
    private bool goalReached;
    private bool gameEnded;
    private Player[] players = new Player[0];
    private readonly System.Collections.Generic.HashSet<Player> respawning = new System.Collections.Generic.HashSet<Player>();
    private BattlePauseMenuController pauseMenu;

    private bool transitionLocked => activeDamageRoutines > 0 || goalReached;

    /// <summary>Lives left for this player (0 when there is no player).</summary>
    public int LivesOf(Player p) => p != null ? lives[Mathf.Clamp(p.PlayerNumber - 1, 0, 1)] : 0;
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

        lives[0] = lives[1] = Mathf.Max(1, startingLives);

        if (uiManager != null)
            uiManager.Initialize(this);

        healthBarManager?.Initialize(lives[0]);
        healthBarManagerP2?.Initialize(lives[1]);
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

        Sfx.Play(Sound.Win);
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
        int slot = Mathf.Clamp(damaged.PlayerNumber - 1, 0, 1);
        lives[slot] = Mathf.Max(0, lives[slot] - 1);

        AudioManager.Instance?.PlayPlayerDamaged();
        uiManager?.PlayDamageFlash(damageFlashDuration);
        (slot == 1 ? healthBarManagerP2 : healthBarManager)?.SetLives(lives[slot]);

        damaged.SetControlEnabled(false);
        damaged.Knockback();

        yield return new WaitForSeconds(respawnDelay);

        activeDamageRoutines--;
        respawning.Remove(damaged);

        // The other player may have won while this one was respawning.
        if (gameEnded)
            yield break;

        if (lives[slot] <= 0)
        {
            // Out of lives: the other player wins.
            gameEnded = true;
            Time.timeScale = 0f;
            AudioManager.Instance?.PlayPlayerDeath();
            Sfx.Play(Sound.Dying);

            foreach (Player p in players)
                p.ResetState();

            if (uiManager != null)
                uiManager.PlayerOutOfLives(damaged);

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

        if (healthBarManager == null || healthBarManagerP2 == null)
        {
            foreach (HealthBarManager bar in FindObjectsByType<HealthBarManager>(FindObjectsSortMode.None))
            {
                if (healthBarManager == null && bar != healthBarManagerP2)
                    healthBarManager = bar;
                else if (healthBarManagerP2 == null && bar != healthBarManager)
                    healthBarManagerP2 = bar;
            }
        }
    }
}
