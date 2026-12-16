using System.Collections.Generic;
using TMPro;
using UnityEngine;

/// <summary>
/// One enemy (Copper Cop, Copper Copper or Which Witch). It patrols, warns Ted with a flash and a
/// sound, attacks with a projectile, rests, and repeats. A bark blast defeats it unless its
/// settings say it is bark-proof. Touching it hurts Ted.
///
/// States: Patrol, Telegraph, Attack, Cooldown, Defeated.
/// Why: every attack is telegraphed so a hit is always the player's fault, and the numbers live in
/// an EnemySettings asset so the team can tune difficulty without touching code.
/// Where to edit: put this on the enemy prefab (Assets/Prefabs/Enemies) with a kinematic Rigidbody2D,
/// a trigger Collider2D and a SpriteRenderer. Numbers: Assets/Settings/Enemies/*.asset. Patrol range
/// and the projectile prefab are set per instance in the scene.
/// A ducked Ted is not hit by cuffs because they fly at standing head height; touching the body
/// always hurts. Implements <see cref="IResettable"/> so a respawn brings defeated enemies back.
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
public class Enemy : MonoBehaviour, IResettable
{
    /// <summary>What the enemy is doing right now.</summary>
    public enum State { Patrol, Telegraph, Attack, Cooldown, Defeated }

    [Header("Settings")]
    [Tooltip("Speeds, timings, sounds and taunts of this enemy kind. Asset: Assets/Settings/Enemies/.")]
    [SerializeField] private EnemySettings settings;

    [Tooltip("Prefab thrown by this enemy (Cuffs or Hex). Needs the EnemyProjectile script.")]
    [SerializeField] private EnemyProjectile projectilePrefab;

    [Header("Patrol (world X)")]
    [Tooltip("Left end of the patrol, in world X. If both ends are equal the enemy stands still.")]
    [SerializeField] private float patrolMinX;

    [Tooltip("Right end of the patrol, in world X.")]
    [SerializeField] private float patrolMaxX;

    [Header("Visuals")]
    [Tooltip("The enemy sprite that is tinted for the warning and flipped to face Ted. Empty = found on this object or a child.")]
    [SerializeField] private SpriteRenderer sprite;

    [Tooltip("Optional world-space text above the head that shows taunts. Empty = no taunts shown.")]
    [SerializeField] private TMP_Text tauntText;

    private Rigidbody2D body;
    private Collider2D[] colliders;
    private PlayerRespawn player;

    private State state = State.Patrol;
    private float stateEnd;
    private float lastTauntTime = -100f;
    private float tauntHideAt;
    private float knockbackLeft;
    private float knockbackDir;
    private float patrolDir = 1f;
    private float bobTime;
    private Vector2 lockedTarget;

    private Vector3 startPosition;
    private Quaternion startRotation;
    private Color startColor = Color.white;
    private bool startFlipX;
    private float defeatedAt;

    private readonly List<EnemyProjectile> spawned = new List<EnemyProjectile>();

    /// <summary>Current state, mostly for tests and debugging.</summary>
    public State Current => state;

    /// <summary>True once a bark has defeated this enemy (until the segment resets).</summary>
    public bool IsDefeated => state == State.Defeated;

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        body.bodyType = RigidbodyType2D.Kinematic;
        colliders = GetComponentsInChildren<Collider2D>(true);
        if (sprite == null) sprite = GetComponentInChildren<SpriteRenderer>();

        startPosition = transform.position;
        startRotation = transform.rotation;
        if (sprite != null)
        {
            startColor = sprite.color;
            startFlipX = sprite.flipX;
        }
        if (tauntText != null) tauntText.gameObject.SetActive(false);
    }

    private void OnEnable() => BarkTimer.Detonated += OnBarkDetonated;
    private void OnDisable() => BarkTimer.Detonated -= OnBarkDetonated;

    private void Start()
    {
        player = FindFirstObjectByType<PlayerRespawn>();
    }

    private void Update()
    {
        if (settings == null) return;

        // Taunt text hides itself after its duration (unscaled so dialogue pauses do not freeze it forever).
        if (tauntText != null && tauntText.gameObject.activeSelf && Time.time >= tauntHideAt)
            tauntText.gameObject.SetActive(false);

        if (state == State.Defeated)
        {
            AnimateDefeat();
            return;
        }

        switch (state)
        {
            case State.Patrol: UpdatePatrol(); break;
            case State.Telegraph:
                if (Time.time >= stateEnd) Attack();
                break;
            case State.Attack:
                state = State.Cooldown;
                stateEnd = Time.time + settings.attackCooldown;
                break;
            case State.Cooldown:
                if (Time.time >= stateEnd) state = State.Patrol;
                break;
        }
    }

    private void FixedUpdate()
    {
        if (settings == null || state == State.Defeated) return;

        Vector2 position = body.position;

        // Walk only while patrolling; telegraph, attack and cooldown stand still so the warning is readable.
        if (state == State.Patrol && patrolMaxX > patrolMinX && settings.patrolSpeed > 0f)
        {
            position.x += patrolDir * settings.patrolSpeed * Time.fixedDeltaTime;
            if (position.x >= patrolMaxX) { position.x = patrolMaxX; patrolDir = -1f; }
            else if (position.x <= patrolMinX) { position.x = patrolMinX; patrolDir = 1f; }
        }

        if (knockbackLeft > 0f)
        {
            float step = Mathf.Min(knockbackLeft, 20f * Time.fixedDeltaTime);
            position.x += knockbackDir * step;
            knockbackLeft -= step;
        }

        // Floating enemies bob around their start height.
        if (settings.bobAmplitude > 0f)
        {
            bobTime += Time.fixedDeltaTime;
            position.y = startPosition.y + Mathf.Sin(bobTime * settings.bobFrequency * Mathf.PI * 2f) * settings.bobAmplitude;
        }

        body.MovePosition(position);
    }

    // Patrol: face the walking direction, and start the warning when Ted comes into range.
    private void UpdatePatrol()
    {
        if (player == null || player.IsDead) { FaceDirection(patrolDir); return; }

        Vector2 toPlayer = (Vector2)player.transform.position - body.position;
        bool inRangeX = Mathf.Abs(toPlayer.x) <= settings.detectRangeX;
        bool inRangeY = settings.detectRangeY <= 0f || Mathf.Abs(toPlayer.y) <= settings.detectRangeY;

        if (inRangeX && inRangeY)
        {
            FaceDirection(toPlayer.x);
            StartTelegraph();
        }
        else
        {
            FaceDirection(patrolDir);
        }
    }

    private void StartTelegraph()
    {
        state = State.Telegraph;
        stateEnd = Time.time + settings.telegraphTime;
        lockedTarget = player.transform.position; // witch hexes fly where Ted WAS: keep moving to dodge
        if (sprite != null) sprite.color = settings.telegraphColor;
        Sfx.Play(settings.talkSound, null);
        TryTaunt();
    }

    private void Attack()
    {
        state = State.Attack;
        if (sprite != null) sprite.color = startColor;
        Sfx.Play(settings.attackSound, null);
        if (projectilePrefab == null) return;

        // Spawn at the enemy's origin plus the settings height (cop: standing head height).
        Vector2 origin = new Vector2(transform.position.x, transform.position.y + settings.projectileHeight);
        Vector2 direction;
        if (settings.aimAtPlayer) direction = lockedTarget - origin;
        else direction = new Vector2(Mathf.Sign(lockedTarget.x - transform.position.x), 0f);
        if (direction.sqrMagnitude < 0.0001f) direction = Vector2.right;

        EnemyProjectile shot = Instantiate(projectilePrefab, origin, Quaternion.identity);
        shot.Launch(direction, settings.projectileSpeed, settings.projectileLifetime);
        spawned.Add(shot);
        FaceDirection(direction.x);
    }

    // Flips the sprite to look toward a horizontal direction. Does nothing for 0.
    private void FaceDirection(float dirX)
    {
        if (sprite == null || Mathf.Abs(dirX) < 0.01f) return;
        bool right = dirX > 0f;
        sprite.flipX = settings.spriteFacesLeft ? right : !right;
    }

    private void TryTaunt()
    {
        if (tauntText == null || settings.taunts == null || settings.taunts.Length == 0) return;
        if (Time.time - lastTauntTime < settings.tauntInterval) return;
        if (Random.value > settings.tauntChance) return;
        ShowText(settings.taunts[Random.Range(0, settings.taunts.Length)]);
    }

    private void ShowText(string line)
    {
        if (tauntText == null || string.IsNullOrEmpty(line)) return;
        tauntText.text = line;
        tauntText.gameObject.SetActive(true);
        lastTauntTime = Time.time;
        tauntHideAt = Time.time + settings.tauntDuration;
    }

    /// <summary>
    /// Called by BarkTimer when a blast goes off. Defeats this enemy if it is inside the radius,
    /// unless it is bark-proof (then it is only pushed away and says its line).
    /// </summary>
    private void OnBarkDetonated(Vector2 position, float radius)
    {
        if (settings == null || state == State.Defeated) return;
        if (Vector2.Distance(position, transform.position) > radius) return;

        if (settings.barkProof)
        {
            knockbackDir = Mathf.Sign(transform.position.x - position.x);
            if (knockbackDir == 0f) knockbackDir = 1f;
            knockbackLeft = settings.knockbackDistance;
            ShowText(settings.barkProofLine);
            return;
        }

        Defeat();
    }

    private void Defeat()
    {
        state = State.Defeated;
        defeatedAt = Time.time;
        if (sprite != null) sprite.color = startColor;
        foreach (Collider2D col in colliders) if (col != null) col.enabled = false;
        if (tauntText != null) tauntText.gameObject.SetActive(false);
        Sfx.Play(settings.hurtSound, null);
        Sfx.Play(settings.deathSound, null);
    }

    // Defeated: spin and fall off, then hide. The object stays in the scene so a respawn can restore it.
    private void AnimateDefeat()
    {
        float t = Time.time - defeatedAt;
        if (t >= settings.defeatedFallTime)
        {
            if (sprite != null) sprite.enabled = false;
            return;
        }
        transform.Rotate(0f, 0f, 540f * Time.deltaTime);
        transform.position += Vector3.down * (6f * t + 2f) * Time.deltaTime;
    }

    private void OnTriggerStay2D(Collider2D other) => HurtPlayer(other);
    private void OnTriggerEnter2D(Collider2D other) => HurtPlayer(other);

    // Touching a live enemy hurts Ted, ducked or not (only the cuffs pass over a ducked Ted).
    private void HurtPlayer(Collider2D other)
    {
        if (state == State.Defeated) return;
        PlayerRespawn hit = other.GetComponentInParent<PlayerRespawn>();
        if (hit != null) hit.Hit();
    }

    /// <summary>
    /// Restores the start pose, health and timers, and removes projectiles still flying.
    /// Called by SegmentReset when Ted respawns.
    /// </summary>
    public void ResetState()
    {
        foreach (EnemyProjectile shot in spawned) if (shot != null) Destroy(shot.gameObject);
        spawned.Clear();

        transform.SetPositionAndRotation(startPosition, startRotation);
        body.position = startPosition;
        body.rotation = startRotation.eulerAngles.z;
        foreach (Collider2D col in colliders) if (col != null) col.enabled = true;
        if (sprite != null)
        {
            sprite.enabled = true;
            sprite.color = startColor;
            sprite.flipX = startFlipX;
        }
        if (tauntText != null) tauntText.gameObject.SetActive(false);

        state = State.Patrol;
        patrolDir = 1f;
        bobTime = 0f;
        knockbackLeft = 0f;
        stateEnd = 0f;
    }
}
