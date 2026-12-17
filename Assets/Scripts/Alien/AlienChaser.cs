using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// An alien that repeats the leading player's moves a few seconds late, like a shadow that
/// slowly catches up. When it touches a player it asks a question; the answer decides how many
/// points are lost. Then it leaves for a cooldown and comes back with a blinking warning.
/// The alien has no Player component and no collider, so traps and pickups ignore it.
/// </summary>
public class AlienChaser : MonoBehaviour
{
    private enum State
    {
        Dormant,
        Telegraph,
        Chasing,
        Questioning,
        Cooldown,
        Stopped
    }

    [SerializeField] private AlienSettings settings;
    [Tooltip("0: goes after whoever is winning. 1 or 2: only chases and questions that player.")]
    [SerializeField, Range(0, 2)] private int fixedTargetPlayer = 0;
    [Tooltip("Extra seconds before this alien first appears, so two aliens do not arrive together.")]
    [SerializeField, Min(0f)] private float extraStartDelay = 0f;
    [Tooltip("Pickup used to show the alien's questions. Must have Open On Touch, Collect After Answer and Apply Score To Player turned off.")]
    [SerializeField] private QuestionPickup questionSource;
    [SerializeField] private AlienTelepathyProjectile projectilePrefab;
    [Tooltip("Sprites that make up the alien. Found automatically when empty.")]
    [SerializeField] private SpriteRenderer[] bodyRenderers;

    private State state = State.Dormant;
    private float stateTimer;
    private float followDelay;
    private float telepathyTimer;
    private float telepathyWindupLeft;
    private bool windingUp;

    private Player[] players = new Player[0];
    private float playerRefreshTimer;
    private readonly Dictionary<Player, AlienPathBuffer> paths = new Dictionary<Player, AlienPathBuffer>();

    private Player target;
    private Player questionPlayer;
    private int lastQuestionIndex = -1;
    private Vector3 baseScale;
    private Vector3 shakeOrigin;

    /// <summary>True while the alien is on screen and can touch a player.</summary>
    public bool IsActive => state == State.Chasing;

    private void Awake()
    {
        baseScale = transform.localScale;

        if (bodyRenderers == null || bodyRenderers.Length == 0)
            bodyRenderers = GetComponentsInChildren<SpriteRenderer>(true);

        SetVisible(false);
    }

    private void OnEnable()
    {
        if (questionSource != null)
        {
            questionSource.AnswerSelected += OnAnswerSelected;
            questionSource.QuestionClosed += OnQuestionClosed;
        }
    }

    private void OnDisable()
    {
        if (questionSource != null)
        {
            questionSource.AnswerSelected -= OnAnswerSelected;
            questionSource.QuestionClosed -= OnQuestionClosed;
        }
    }

    private void Start()
    {
        if (settings == null)
        {
            Debug.LogWarning("AlienChaser has no settings assigned, so the alien stays away.", this);
            state = State.Stopped;
            return;
        }

        stateTimer = settings.startDelay + extraStartDelay;
    }

    private void Update()
    {
        if (settings == null || state == State.Stopped)
            return;

        RefreshPlayers();
        RecordPaths();

        if (UIManager.Instance != null && UIManager.Instance.HasWinner)
        {
            Stop();
            return;
        }

        switch (state)
        {
            case State.Dormant:
            case State.Cooldown:
                stateTimer -= Time.deltaTime;
                if (stateTimer <= 0f)
                    BeginAppear();
                break;

            case State.Telegraph:
                UpdateTelegraph();
                break;

            case State.Chasing:
                UpdateChasing();
                break;

            case State.Questioning:
                // The alien holds still while the panel is open.
                break;
        }
    }

    // ---------- Players and paths ----------

    private void RefreshPlayers()
    {
        playerRefreshTimer -= Time.deltaTime;
        if (playerRefreshTimer > 0f && players.Length > 0)
            return;

        playerRefreshTimer = 0.5f;
        players = FindObjectsByType<Player>(FindObjectsSortMode.None);
    }

    private void RecordPaths()
    {
        // Long enough to cover the time the alien waits while a question is open.
        float keep = settings.followDelay + 90f;

        foreach (Player player in players)
        {
            if (player == null)
                continue;

            if (!paths.TryGetValue(player, out AlienPathBuffer buffer))
            {
                buffer = new AlienPathBuffer(keep);
                paths[player] = buffer;
            }

            // The player turns around by rotating 180 degrees on Y (not by flipping the sprite),
            // so "facing left" means their right vector points to -X. The alien art faces right
            // and is mirrored when the recorded player faced left.
            buffer.Record(Time.time, player.transform.position, player.transform.right.x < 0f);
        }
    }

    private Player PickTarget()
    {
        // The alien goes after whoever is winning.
        Player best = null;

        foreach (Player player in players)
        {
            if (player == null || !IsMyPlayer(player))
                continue;

            if (best == null || player.Score > best.Score || (player.Score == best.Score && Random.value < 0.5f))
                best = player;
        }

        return best;
    }

    private bool ReplayPosition(out Vector2 position, out bool flip)
    {
        position = default;
        flip = false;

        return target != null
            && paths.TryGetValue(target, out AlienPathBuffer buffer)
            && buffer.TryGet(Time.time - followDelay, out position, out flip);
    }

    private void FollowReplay()
    {
        if (!ReplayPosition(out Vector2 position, out bool flip))
            return;

        transform.position = new Vector3(position.x, position.y, transform.position.z);
        SetFlip(flip);
    }

    // ---------- States ----------

    private void BeginAppear()
    {
        target = PickTarget();

        if (target == null)
        {
            // Nobody to chase yet; try again soon.
            stateTimer = 1f;
            return;
        }

        followDelay = settings.followDelay;
        telepathyTimer = settings.telepathyInterval;
        windingUp = false;
        stateTimer = 0f;
        state = State.Telegraph;
        FollowReplay();
        SetVisible(true);
    }

    private void UpdateTelegraph()
    {
        stateTimer += Time.deltaTime;
        float progress = Mathf.Clamp01(stateTimer / settings.reappearDuration);

        FollowReplay();

        // Blink faster as the alien becomes solid, and pop in from small.
        float blink = Mathf.Abs(Mathf.Sin(stateTimer * settings.blinkSpeed));
        float alpha = Mathf.Lerp(0.15f, 1f, progress) * Mathf.Lerp(0.35f, 1f, blink);
        float eased = 1f - Mathf.Pow(1f - progress, 3f);
        transform.localScale = baseScale * Mathf.Lerp(0.4f, 1f, eased);
        Tint(Color.Lerp(settings.warningColor, settings.bodyColor, progress), alpha);

        if (progress >= 1f)
        {
            transform.localScale = baseScale;
            Tint(settings.bodyColor, 1f);
            state = State.Chasing;
        }
    }

    private void UpdateChasing()
    {
        // The player it chases is answering a question: the alien stops where it is. The delay grows
        // by the time spent waiting, so it resumes from the same spot instead of jumping.
        if (target != null && QuestionPickup.IsOpenFor(target))
        {
            followDelay += Time.deltaTime;
            if (windingUp)
            {
                windingUp = false;
                transform.position = shakeOrigin;
                Tint(settings.bodyColor, 1f);
            }

            return;
        }

        followDelay = Mathf.Max(settings.minFollowDelay, followDelay - settings.catchUpPerSecond * Time.deltaTime);

        if (windingUp)
        {
            UpdateWindup();
        }
        else
        {
            FollowReplay();
            shakeOrigin = transform.position;
            UpdateTelepathyTimer();
        }

        foreach (Player player in players)
        {
            if (CanBeAsked(player) && Vector2.Distance(player.transform.position, transform.position) <= settings.contactRadius)
            {
                AskQuestion(player);
                return;
            }
        }
    }

    private bool IsMyPlayer(Player player)
    {
        return fixedTargetPlayer == 0 || player.PlayerNumber == fixedTargetPlayer;
    }

    private bool CanBeAsked(Player player)
    {
        if (player == null || !player.isActiveAndEnabled || !IsMyPlayer(player))
            return false;

        // One question at a time per player.
        if (QuestionPickup.IsOpenFor(player))
            return false;

        // Not while the player is hurt or waiting to respawn.
        return GameFlow.Instance == null || !GameFlow.Instance.IsRespawning(player);
    }

    // ---------- Questions ----------

    private void AskQuestion(Player player)
    {
        if (settings.questions == null || settings.questions.Count == 0 || questionSource == null)
            return;

        QuestionsManager question = NextQuestion();

        if (!questionSource.TryShowQuestion(player, question))
            return;

        questionPlayer = player;
        windingUp = false;
        transform.localScale = baseScale;
        Tint(settings.bodyColor, 1f);
        state = State.Questioning;
    }

    private QuestionsManager NextQuestion()
    {
        int count = settings.questions.Count;
        int index = Random.Range(0, count);

        // Do not ask the same question twice in a row.
        if (count > 1 && index == lastQuestionIndex)
            index = (index + 1) % count;

        lastQuestionIndex = index;
        return settings.questions[index];
    }

    private void OnAnswerSelected(Player player, int score)
    {
        if (state != State.Questioning || player == null)
            return;

        // A best answer scores 0 and costs nothing; worse answers cost more.
        player.RemoveScore(score * settings.pointsLostPerScoreUnit, settings.allowNegativeScore);
    }

    private void OnQuestionClosed(Player player, bool answered)
    {
        if (state != State.Questioning)
            return;

        questionPlayer = null;
        BeginCooldown();
    }

    private void BeginCooldown()
    {
        state = State.Cooldown;
        stateTimer = settings.cooldownAfterQuestion;
        windingUp = false;
        SetVisible(false);
    }

    // ---------- Telepathy ----------

    private void UpdateTelepathyTimer()
    {
        if (!settings.telepathyEnabled || projectilePrefab == null)
            return;

        telepathyTimer -= Time.deltaTime;

        if (telepathyTimer > 0f || (target != null && QuestionPickup.IsOpenFor(target)))
            return;

        // Only worth firing when the target is not already about to be touched.
        if (target == null || Vector2.Distance(target.transform.position, transform.position) < settings.contactRadius * 3f)
        {
            telepathyTimer = 1f;
            return;
        }

        windingUp = true;
        telepathyWindupLeft = settings.telepathyWindup;
    }

    private void UpdateWindup()
    {
        telepathyWindupLeft -= Time.deltaTime;

        // Warning: magenta pulse and a little shake.
        float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * settings.blinkSpeed);
        Tint(Color.Lerp(settings.bodyColor, settings.warningColor, pulse), 1f);
        transform.position = shakeOrigin + (Vector3)(Random.insideUnitCircle * 0.06f);

        if (telepathyWindupLeft > 0f)
            return;

        windingUp = false;
        Tint(settings.bodyColor, 1f);
        transform.position = shakeOrigin;
        telepathyTimer = settings.telepathyInterval;
        FireProjectile();
    }

    private void FireProjectile()
    {
        if (target == null || projectilePrefab == null)
            return;

        AlienTelepathyProjectile projectile = Instantiate(projectilePrefab, transform.position, Quaternion.identity);
        projectile.Launch(
            target.transform.position,
            settings.projectileSpeed,
            settings.projectileLifetime,
            settings.projectileHitRadius,
            players,
            OnProjectileHit);
    }

    private void OnProjectileHit(Player player)
    {
        if (state != State.Chasing || !CanBeAsked(player))
            return;

        AskQuestion(player);
    }

    // ---------- Look ----------

    private void Stop()
    {
        state = State.Stopped;
        windingUp = false;
        SetVisible(false);
    }

    private void SetVisible(bool visible)
    {
        foreach (SpriteRenderer body in bodyRenderers)
        {
            if (body != null)
                body.enabled = visible;
        }

        if (visible && settings != null)
            Tint(settings.bodyColor, 1f);
    }

    private void Tint(Color color, float alpha)
    {
        color.a = alpha;

        foreach (SpriteRenderer body in bodyRenderers)
        {
            if (body != null)
                body.color = color;
        }
    }

    private void SetFlip(bool flip)
    {
        foreach (SpriteRenderer body in bodyRenderers)
        {
            if (body != null)
                body.flipX = flip;
        }
    }
}
