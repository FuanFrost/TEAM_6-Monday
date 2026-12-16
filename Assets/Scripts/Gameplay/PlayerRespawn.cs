using System.Collections;
using UnityEngine;

/// <summary>
/// Handles Ted getting hit: he vanishes, waits a moment, comes back at the last checkpoint with his
/// abilities restored, the checkpoint's segment reset and a short invulnerable blink.
///
/// Why: the old KillArea ended the run on the first fall. A short, fair respawn keeps the hard
/// level playable ("die, learn, retry in under a second").
/// Where to edit: put this on the Player object (next to PlayerControls). Hit points, respawn delay
/// and invulnerability time live in Assets/Settings/Gameplay/AbilitySettings.asset.
/// Called by KillArea (pits) and by enemies / projectiles via Hit().
/// </summary>
public class PlayerRespawn : MonoBehaviour
{
    [Tooltip("Hit points, respawn delay and invulnerability time. Asset: Assets/Settings/Gameplay/AbilitySettings.asset. Empty = 1 hit point, 0.6 s delay, 1 s invulnerability.")]
    [SerializeField] private AbilitySettings abilities;

    [Tooltip("Optional. The duck component, so Ted stands up when he respawns. Empty = found on the scene automatically.")]
    [SerializeField] private DuckToggle duck;

    [Tooltip("Seconds between blink flips while Ted is invulnerable.")]
    [SerializeField, Min(0.02f)] private float blinkInterval = 0.08f;

    // Fallback values used when no AbilitySettings asset is assigned.
    private const int DefaultHitPoints = 1;
    private const float DefaultDelay = 0.6f;
    private const float DefaultInvulnerability = 1f;

    private PlayerControls controls;
    private Rigidbody2D body;
    private SpriteRenderer[] sprites;
    private Vector2 startPosition;
    private Checkpoint checkpoint;
    private int hitPointsLeft;
    private float invulnerableUntil;
    private bool dead;

    /// <summary>True while Ted is hidden between dying and reappearing. Enemies should not target him then.</summary>
    public bool IsDead => dead;

    /// <summary>True while Ted cannot be hurt (just respawned or just hit with hit points left).</summary>
    public bool IsInvulnerable => Time.time < invulnerableUntil;

    private void Awake()
    {
        controls = GetComponent<PlayerControls>();
        body = GetComponent<Rigidbody2D>();
        sprites = GetComponentsInChildren<SpriteRenderer>(true);
        startPosition = transform.position; // default respawn point until a checkpoint is touched
        hitPointsLeft = HitPoints;
        if (duck == null) duck = FindFirstObjectByType<DuckToggle>();
    }

    private int HitPoints => abilities != null ? Mathf.Max(1, abilities.hitPoints) : DefaultHitPoints;
    private float RespawnDelay => abilities != null ? abilities.respawnDelay : DefaultDelay;
    private float InvulnerabilityTime => abilities != null ? abilities.respawnInvulnerability : DefaultInvulnerability;

    /// <summary>
    /// Makes this checkpoint the place Ted comes back to. Called by Checkpoint when Ted touches it.
    /// </summary>
    /// <param name="newCheckpoint">The checkpoint that was reached.</param>
    public void SetCheckpoint(Checkpoint newCheckpoint)
    {
        if (newCheckpoint != null) checkpoint = newCheckpoint;
    }

    /// <summary>
    /// Ted takes a hit. Ignored while invulnerable or already dead. With more than one hit point the
    /// hit only costs a point and starts a short invulnerable blink; at zero Ted respawns.
    /// </summary>
    /// <param name="lethal">True for pits: ignores invulnerability and hit points, always respawns.</param>
    public void Hit(bool lethal = false)
    {
        if (dead) return;
        if (!lethal && IsInvulnerable) return;

        Sfx.Play(Sound.PlayerHurt);

        if (!lethal && --hitPointsLeft > 0)
        {
            invulnerableUntil = Time.time + Mathf.Max(InvulnerabilityTime, 0.1f);
            StartCoroutine(Blink(InvulnerabilityTime));
            return;
        }

        StartCoroutine(RespawnRoutine());
    }

    private IEnumerator RespawnRoutine()
    {
        dead = true;
        GameProgress.AddDeath();

        // Vanish and stop: no input, no physics, so nothing can hit or push the hidden player.
        if (controls != null) controls.enabled = false;
        if (body != null)
        {
            body.linearVelocity = Vector2.zero;
            body.simulated = false;
        }
        SetSpritesVisible(false);

        // Real time: the delay must also run if the game is slowed or paused by a story beat.
        yield return new WaitForSecondsRealtime(RespawnDelay);

        if (duck != null) duck.ForceStand();
        if (controls != null)
        {
            controls.ResetAbilities();
            controls.enabled = true;
        }

        Vector2 point = checkpoint != null ? checkpoint.RespawnPoint : startPosition;
        if (body != null)
        {
            body.position = point;
            body.linearVelocity = Vector2.zero;
            body.simulated = true;
        }
        transform.position = point;

        if (checkpoint != null && checkpoint.Segment != null) checkpoint.Segment.ResetSegment();

        hitPointsLeft = HitPoints;
        dead = false;
        Sfx.Play(Sound.Respawn);

        float invulnerable = Mathf.Max(InvulnerabilityTime, 0f);
        invulnerableUntil = Time.time + invulnerable;
        if (invulnerable > 0f) StartCoroutine(Blink(invulnerable));
        else SetSpritesVisible(true);
    }

    // Flips the sprites on and off for the given real seconds, then leaves them visible.
    private IEnumerator Blink(float seconds)
    {
        float end = Time.unscaledTime + seconds;
        bool visible = true;
        while (Time.unscaledTime < end && !dead)
        {
            visible = !visible;
            SetSpritesVisible(visible);
            yield return new WaitForSecondsRealtime(blinkInterval);
        }
        if (!dead) SetSpritesVisible(true);
    }

    private void SetSpritesVisible(bool visible)
    {
        foreach (SpriteRenderer sprite in sprites)
        {
            if (sprite != null) sprite.enabled = visible;
        }
    }
}
