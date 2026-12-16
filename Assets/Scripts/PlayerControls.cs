using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Moves Ted and manages the timed bat float without changing his mass.
/// Tune movement on MainGame's Player and ability limits in Assets/Settings/Gameplay/AbilitySettings.asset.
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
public class PlayerControls : MonoBehaviour
{
    /// <summary>Legacy body reference retained for existing scene wiring.</summary>
    [Tooltip("Existing Rigidbody2D reference; movement caches the body on the Player.")]
    public Rigidbody2D rigidBody2D;
    // Movement speed multiplier for the character
    /// <summary>Maximum horizontal movement speed, in world units per second.</summary>
    [Tooltip("Maximum horizontal speed in world units per second.")]
    public float speed = 5f;
    [Tooltip("Legacy field kept so the scene wiring does not break. The float now uses the Bat float settings below.")]
    /// <summary>Legacy vertical speed retained for serialized compatibility; float settings replace it.</summary>
    public float vspeed = 2f;

    [Header("Input")]
    // Reference to the PlayerInput component handling input actions
    /// <summary>Input component that broadcasts the Player action messages.</summary>
    [Tooltip("PlayerInput component using the Player action map.")]
    public PlayerInput playerInput;

    [Header("Horizontal feel")]
    [Tooltip("Seconds to reach run speed while grounded.")]
    [SerializeField] private float accelerationTime = 0.08f;
    [Tooltip("Seconds to brake or reverse while grounded.")]
    [SerializeField] private float decelerationTime = 0.05f;
    [Tooltip("Multiplies the acceleration while in the air.")]
    [SerializeField, Range(0f, 1f)] private float airControl = 0.6f;
    [Tooltip("Maximum downward speed in world units per second.")]
    [SerializeField] private float maxFallSpeed = 30f;
    [Tooltip("Layers whose upward contact normals count as grounded.")]
    [SerializeField] private LayerMask groundLayers = 136;

    [Header("Body")]
    [Tooltip("Optional. If empty a zero-friction material is created so the player does not stick to walls.")]
    [SerializeField] private PhysicsMaterial2D bodyMaterial;
    [Tooltip("Interpolate the body between physics updates for smooth camera tracking.")]
    [SerializeField] private bool interpolate = true;

    [Header("Bat float")]
    [Tooltip("Duration of one bat float in game seconds.")]
    [SerializeField] private float floatDuration = 2f;
    [Tooltip("Upward speed reached during the bat float.")]
    [SerializeField] private float floatRiseSpeed = 9f;
    [Tooltip("Acceleration toward the float rise speed.")]
    [SerializeField] private float floatAccel = 60f;
    [Tooltip("Final part of the float spent easing the upward speed to zero.")]
    [SerializeField] private float floatRampOut = 0.3f;

    [Header("Abilities (optional)")]
    [Tooltip("Optional. Float charges and the sideways speed while floating. Empty = old behaviour (unlimited floats, full speed), but a float can never be restarted while one is running. Asset: Assets/Settings/Gameplay/AbilitySettings.asset")]
    [SerializeField] private AbilitySettings abilities;

    /// <summary>True while the body touches something that works as ground.</summary>
    public bool IsGrounded { get; private set; }

    /// <summary>True during the powered bat float; PlayerAppearance uses this to select the bat frames.</summary>
    public bool IsFloating => floatTimeLeft > 0f;

    /// <summary>
    /// True when a Bat float can start now: no float is running and a charge is left.
    /// Why: AbilityHud greys out the Bat button with this, and BatButtonPressed checks it.
    /// With no AbilitySettings assigned the charges are unlimited.
    /// </summary>
    public bool CanFloat => floatTimeLeft <= 0f && (abilities == null || charges > 0);

    // Float charges left (only used when abilities is assigned)
    private int charges;

    // Reference to the 2D physics body
    private Rigidbody2D rb;

    // Stores the horizontal movement value (-1 for left, 1 for right)
    private float horizontalInput;

    private float floatTimeLeft;
    private float baseGravityScale;
    private ContactFilter2D groundFilter;

    // Runs once when the script instance is being loaded
    void Awake()
    {
        // Cache the Rigidbody2D component for better performance
        rb = GetComponent<Rigidbody2D>();
        baseGravityScale = rb.gravityScale;

        if (bodyMaterial == null)
        {
            bodyMaterial = new PhysicsMaterial2D("PlayerNoFriction") { friction = 0f, bounciness = 0f };
        }
        rb.sharedMaterial = bodyMaterial;

        if (interpolate)
        {
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        }

        groundFilter = new ContactFilter2D();
        groundFilter.SetLayerMask(groundLayers);
        groundFilter.SetNormalAngle(45f, 135f);

        charges = abilities != null ? abilities.floatCharges : 1;
    }

    // Runs at a fixed time interval
    void FixedUpdate()
    {
        IsGrounded = rb.IsTouching(groundFilter);

        // One float per landing. Not while floating, or the press frame (still touching the floor)
        // would refill the charge it just spent.
        if (IsGrounded && floatTimeLeft <= 0f) RefillFloat();

        Vector2 velocity = rb.linearVelocity;

        // Move toward the wanted horizontal speed instead of snapping to it
        float targetX = horizontalInput * speed;
        if (floatTimeLeft > 0f && abilities != null) targetX *= abilities.floatMoveMultiplier;
        bool accelerating = Mathf.Abs(targetX) > 0.01f && velocity.x * targetX >= 0f;
        float rate = speed / Mathf.Max(accelerating ? accelerationTime : decelerationTime, 0.001f);
        if (!IsGrounded) rate *= airControl;
        velocity.x = Mathf.MoveTowards(velocity.x, targetX, rate * Time.fixedDeltaTime);

        if (floatTimeLeft > 0f)
        {
            floatTimeLeft -= Time.fixedDeltaTime;
            rb.gravityScale = 0f;
            float envelope = floatRampOut > 0f ? Mathf.Clamp01(floatTimeLeft / floatRampOut) : 1f;
            velocity.y = Mathf.MoveTowards(velocity.y, floatRiseSpeed * envelope, floatAccel * Time.fixedDeltaTime);
            if (floatTimeLeft <= 0f)
            {
                rb.gravityScale = baseGravityScale;
            }
        }

        velocity.y = Mathf.Max(velocity.y, -maxFallSpeed);
        rb.linearVelocity = velocity;
    }

    /// <summary>Receives PlayerInput's Move action and stores its horizontal direction for the physics step.</summary>
    public void OnMove(InputValue value)
    {
        // Read the 2D input vector and extract only the X axis
        horizontalInput = value.Get<Vector2>().x;
    }

    /// <summary>
    /// Starts the Bat float (wired to the Bat button and called by AbilityInput).
    /// Does nothing and plays the FloatDenied sound if a float is already running or no charge is left.
    /// Why: one float per landing keeps the float a puzzle tool instead of free flight.
    /// </summary>
    public void BatButtonPressed()
    {
        if (!CanFloat)
        {
            Sfx.Play(Sound.FloatDenied, null);
            return;
        }

        if (abilities != null) charges--;
        floatTimeLeft = floatDuration;
    }

    /// <summary>
    /// Gives the float charges back (landing, Bat Battery pickup). Does not touch a float already running.
    /// Charges come from AbilitySettings.floatCharges.
    /// </summary>
    public void RefillFloat()
    {
        charges = abilities != null ? abilities.floatCharges : 1;
    }

    /// <summary>
    /// Cancels any running float, restores gravity and refills the charges.
    /// Why: PlayerRespawn calls it so Ted comes back at a checkpoint in a clean state.
    /// </summary>
    public void ResetAbilities()
    {
        floatTimeLeft = 0f;
        if (rb != null) rb.gravityScale = baseGravityScale;
        RefillFloat();
    }

    private void OnDisable()
    {
        if (rb != null) rb.gravityScale = baseGravityScale;
    }
}
