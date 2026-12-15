using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody2D))]
public class PlayerControls : MonoBehaviour
{
    public Rigidbody2D rigidBody2D;
    // Movement speed multiplier for the character
    public float speed = 5f;
    [Tooltip("Legacy field kept so the scene wiring does not break. The float now uses the Bat float settings below.")]
    public float vspeed = 2f;

    [Header("Input")]
    // Reference to the PlayerInput component handling input actions
    public PlayerInput playerInput;

    [Header("Horizontal feel")]
    [SerializeField] private float accelerationTime = 0.08f;
    [SerializeField] private float decelerationTime = 0.05f;
    [Tooltip("Multiplies the acceleration while in the air.")]
    [SerializeField, Range(0f, 1f)] private float airControl = 0.6f;
    [SerializeField] private float maxFallSpeed = 30f;
    [SerializeField] private LayerMask groundLayers = 136;

    [Header("Body")]
    [Tooltip("Optional. If empty a zero-friction material is created so the player does not stick to walls.")]
    [SerializeField] private PhysicsMaterial2D bodyMaterial;
    [SerializeField] private bool interpolate = true;

    [Header("Bat float")]
    [SerializeField] private float floatDuration = 2f;
    [SerializeField] private float floatRiseSpeed = 9f;
    [SerializeField] private float floatAccel = 60f;
    [SerializeField] private float floatRampOut = 0.3f;

    // True while the body touches something that works as ground
    public bool IsGrounded { get; private set; }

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
    }

    // Runs at a fixed time interval
    void FixedUpdate()
    {
        IsGrounded = rb.IsTouching(groundFilter);

        Vector2 velocity = rb.linearVelocity;

        // Move toward the wanted horizontal speed instead of snapping to it
        float targetX = horizontalInput * speed;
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

    public void OnMove(InputValue value)
    {
        // Read the 2D input vector and extract only the X axis
        horizontalInput = value.Get<Vector2>().x;
    }

    public void BatButtonPressed()
    {
        // Pressing again refreshes the timer, it never shortens the float
        floatTimeLeft = floatDuration;
    }

    private void OnDisable()
    {
        if (rb != null) rb.gravityScale = baseGravityScale;
    }
}
