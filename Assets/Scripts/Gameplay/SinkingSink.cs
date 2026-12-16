using UnityEngine;

/// <summary>
/// A platform (a kitchen sink) that slowly drops once Ted stands on it and floats back up when he leaves.
///
/// Why: forces Ted to keep moving or use his float, so the sink rooms are about timing instead of waiting.
/// Where to edit: put this on the sink object (needs a Collider2D; a kinematic Rigidbody2D is added if missing)
/// and assign the shared LevelTuning asset (Assets/Settings/Gameplay/LevelTuning.asset) in the Tuning field.
/// Speeds, delay and depth all live in LevelTuning. Restored by SegmentReset through <see cref="IResettable"/>.
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
public class SinkingSink : MonoBehaviour, IResettable
{
    [Tooltip("Shared level tuning asset (sinkSpeed, sinkDelay, sinkDepth, sinkReturnSpeed).")]
    [SerializeField] private LevelTuning tuning;

    private Rigidbody2D body;
    private Vector2 startPosition;
    private int riders;              // how many contacts currently carry Ted on top of this sink
    private const int RiderGraceSteps = 4; // physics steps a contact still counts after the last report (the sink moves away from Ted every step, so contact flickers)
    private float standTimer;        // seconds Ted has been standing on it
    private bool sinking;            // true once the delay has passed
    private bool gurgled;            // so the sound plays once per sinking

    /// <summary>Caches the start position and makes the body kinematic so MovePosition carries Ted along.</summary>
    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        body.bodyType = RigidbodyType2D.Kinematic;
        body.interpolation = RigidbodyInterpolation2D.Interpolate;
        startPosition = body.position;
    }

    /// <summary>Counts a new contact if Ted lands on the top of the sink (contact normal pointing up).</summary>
    private void OnCollisionEnter2D(Collision2D collision) { UpdateRider(collision); }

    /// <summary>Keeps the "Ted is on top" state fresh while the contact lasts.</summary>
    private void OnCollisionStay2D(Collision2D collision) { UpdateRider(collision); }

    /// <summary>Clears the state when Ted jumps or walks off.</summary>
    private void OnCollisionExit2D(Collision2D collision)
    {
        if (collision.collider.GetComponentInParent<PlayerControls>() != null) riders = 0;
    }

    /// <summary>Sets <see cref="riders"/> when the collider belongs to Ted and he is above the sink.</summary>
    private void UpdateRider(Collision2D collision)
    {
        if (collision.collider.GetComponentInParent<PlayerControls>() == null) return;

        // Orientation-safe check: the contact must be mostly vertical and Ted's centre above the sink's centre.
        Collider2D mine = collision.otherCollider;
        bool above = collision.collider.bounds.center.y > mine.bounds.center.y;
        for (int i = 0; i < collision.contactCount; i++)
        {
            if (above && Mathf.Abs(collision.GetContact(i).normal.y) > 0.5f) { riders = RiderGraceSteps; return; }
        }
    }

    /// <summary>Drops or raises the sink each physics step.</summary>
    private void FixedUpdate()
    {
        if (tuning == null) return;

        if (riders > 0)
        {
            standTimer += Time.fixedDeltaTime;
            if (!sinking && standTimer >= tuning.sinkDelay)
            {
                sinking = true;
                if (!gurgled) { Sfx.Play(Sound.SinkGurgle); gurgled = true; }
            }
        }
        else
        {
            standTimer = 0f;
            sinking = false;
        }

        float minY = startPosition.y - tuning.sinkDepth;
        Vector2 pos = body.position;
        if (sinking)
        {
            pos.y = Mathf.Max(minY, pos.y - tuning.sinkSpeed * Time.fixedDeltaTime);
        }
        else
        {
            pos.y = Mathf.MoveTowards(pos.y, startPosition.y, tuning.sinkReturnSpeed * Time.fixedDeltaTime);
            if (Mathf.Approximately(pos.y, startPosition.y)) gurgled = false;
        }
        body.MovePosition(pos);

        // Contact flags are re-set by OnCollisionStay2D next step; clear so a missed Exit cannot stick.
        riders = Mathf.Max(0, riders - 1); // counts down, so one missed contact step does not stop the sinking
    }

    /// <summary>Puts the sink back at its start position with no timers running (called by SegmentReset).</summary>
    public void ResetState()
    {
        riders = 0;
        standTimer = 0f;
        sinking = false;
        gurgled = false;
        if (body == null) body = GetComponent<Rigidbody2D>();
        body.position = startPosition;
        transform.position = startPosition;
    }
}
