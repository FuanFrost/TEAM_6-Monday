using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody2D), typeof(BoxCollider2D))]
public class PlayerController2D : MonoBehaviour
{
    [SerializeField] private MovementSettings settings;
    [SerializeField] private LayerMask groundLayer;
    [Tooltip("Sprite child that is squashed when crouching.")]
    [SerializeField] private Transform body;

    [Header("Input")]
    [SerializeField] private InputAction move;
    [SerializeField] private InputAction jump;
    [SerializeField] private InputAction dash;
    [SerializeField] private InputAction crouch;

    private Rigidbody2D rb;
    private BoxCollider2D box;
    private PhysicsMaterial2D slideMaterial;
    private Vector2 standingSize;
    private float standingBodyHeight;
    private Vector3 spawn;
    private Vector2 moveInput;
    private Vector2 dashDirection;
    private float dashTimeLeft;
    private float nextDashTime;
    private bool crouchHeld;
    private bool jumpQueued;
    private int wallSide; // -1 left, 1 right, 0 none

    public bool IsGrounded { get; private set; }
    public bool IsCrouching { get; private set; }
    public bool IsDashing => dashTimeLeft > 0f;
    public bool IsWallSliding { get; private set; }
    public int Facing { get; private set; } = 1;

    // Lets cutscenes, tutorials and tests drive the player instead of the keyboard.
    public bool UseScriptedInput { get; set; }

    public void SetScriptedInput(Vector2 direction, bool holdCrouch)
    {
        moveInput = direction;
        crouchHeld = holdCrouch;
    }

    public void PressJump()
    {
        if (IsGrounded && !IsCrouching && !IsDashing)
            jumpQueued = true;
    }

    public void PressDash()
    {
        if (IsCrouching || IsDashing || Time.time < nextDashTime)
            return;

        dashDirection = moveInput.sqrMagnitude > 0.04f ? moveInput.normalized : new Vector2(Facing, 0f);
        // Classic TimeBound dashes a bit longer when you already carry momentum.
        float forward = Mathf.Max(0f, Vector2.Dot(rb.linearVelocity, dashDirection));
        float length = 1.08f
            + Mathf.Clamp01(forward / Mathf.Max(1f, settings.moveSpeed)) * 0.22f
            + Mathf.Clamp01(Mathf.Max(0f, rb.linearVelocity.y) / Mathf.Max(1f, settings.jumpVelocity)) * 0.12f
            + (IsGrounded ? 0f : 0.04f);
        dashTimeLeft = settings.dashDuration * Mathf.Clamp(length, 1.08f, 1.46f);
        nextDashTime = Time.time + settings.dashCooldown;
        jumpQueued = false;
    }

    public void Respawn()
    {
        transform.position = spawn;
        rb.position = spawn;
        rb.linearVelocity = Vector2.zero;
        dashTimeLeft = 0f;
    }

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        box = GetComponent<BoxCollider2D>();
        standingSize = box.size;
        if (body != null)
            standingBodyHeight = body.localScale.y;
        spawn = transform.position;
        slideMaterial = new PhysicsMaterial2D("Wall Slide") { friction = 0f, bounciness = 0f };
    }

    private void OnEnable()
    {
        move.Enable();
        jump.Enable();
        dash.Enable();
        crouch.Enable();
    }

    private void OnDisable()
    {
        move.Disable();
        jump.Disable();
        dash.Disable();
        crouch.Disable();
    }

    private void OnDestroy()
    {
        Destroy(slideMaterial);
    }

    private void Update()
    {
        if (Time.timeScale <= 0f || BattlePauseMenuController.InputBlocked)
            return;

        if (!UseScriptedInput)
        {
            moveInput = move.ReadValue<Vector2>();
            crouchHeld = crouch.IsPressed() || moveInput.y < -0.5f;
            if (jump.WasPressedThisFrame())
                PressJump();
            if (dash.WasPressedThisFrame())
                PressDash();
        }

        if (Mathf.Abs(moveInput.x) > 0.1f && !IsDashing)
            Facing = moveInput.x > 0f ? 1 : -1;
    }

    private void FixedUpdate()
    {
        if (transform.position.y < settings.killHeight)
        {
            Respawn();
            return;
        }

        IsGrounded = CheckGround();
        UpdateCrouch();

        if (IsDashing)
        {
            UpdateDash();
            return;
        }

        float speed = settings.moveSpeed * (IsCrouching ? settings.crouchSpeed : 1f);
        rb.linearVelocity = new Vector2(moveInput.x * speed, rb.linearVelocity.y);

        if (jumpQueued)
        {
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, settings.jumpVelocity);
            jumpQueued = false;
        }

        UpdateWallSlide();
    }

    private void UpdateDash()
    {
        IsWallSliding = false;
        box.sharedMaterial = null;
        rb.gravityScale = 0f;
        rb.linearVelocity = dashDirection * settings.dashSpeed;
        dashTimeLeft -= Time.fixedDeltaTime;
        if (dashTimeLeft > 0f)
            return;

        rb.gravityScale = settings.gravityScale;
        rb.linearVelocity = dashDirection * (settings.dashSpeed * settings.dashExitSpeed);
    }

    private bool CheckGround()
    {
        // Slightly narrower than the box so walls never count as ground.
        Vector2 size = new Vector2(box.size.x * 0.9f, 0.05f);
        return rb.linearVelocity.y <= 0.01f &&
               Physics2D.OverlapBox(rb.position + Vector2.down * 0.05f, size, 0f, groundLayer) != null;
    }

    private void UpdateCrouch()
    {
        bool wantsCrouch = crouchHeld && IsGrounded && !IsDashing;
        if (wantsCrouch == IsCrouching || (!wantsCrouch && !HasHeadroom()))
            return;

        IsCrouching = wantsCrouch;
        float ratio = IsCrouching ? settings.crouchHeight : 1f;
        box.size = new Vector2(standingSize.x, standingSize.y * ratio);
        box.offset = new Vector2(0f, box.size.y * 0.5f);
        if (body != null)
        {
            body.localScale = new Vector3(body.localScale.x, standingBodyHeight * ratio, 1f);
            body.localPosition = new Vector3(0f, box.size.y * 0.5f, 0f);
        }
    }

    private bool HasHeadroom()
    {
        float low = box.size.y;
        float high = standingSize.y;
        Vector2 center = rb.position + Vector2.up * ((low + high) * 0.5f);
        Vector2 size = new Vector2(standingSize.x * 0.9f, high - low - 0.05f);
        return size.y <= 0f || Physics2D.OverlapBox(center, size, 0f, groundLayer) == null;
    }

    private void UpdateWallSlide()
    {
        wallSide = 0;
        if (!IsGrounded && Mathf.Abs(moveInput.x) > 0.1f)
        {
            int side = moveInput.x > 0f ? 1 : -1;
            if (HasWall(side))
                wallSide = side;
        }

        IsWallSliding = wallSide != 0 && rb.linearVelocity.y <= 0.01f;
        box.sharedMaterial = IsWallSliding ? slideMaterial : null;
        rb.gravityScale = IsWallSliding ? 0f : settings.gravityScale;
        if (!IsWallSliding)
            return;

        float y = Mathf.MoveTowards(rb.linearVelocity.y, -settings.wallSlideSpeed,
            settings.wallSlideAcceleration * Time.fixedDeltaTime * 10f);
        rb.linearVelocity = new Vector2(0f, y);
    }

    private bool HasWall(int side)
    {
        Vector2 center = rb.position + box.offset;
        RaycastHit2D hit = Physics2D.Raycast(center, new Vector2(side, 0f), box.size.x * 0.5f + 0.12f, groundLayer);
        // Short ledges are not walls.
        return hit.collider != null && hit.collider.bounds.size.y >= box.size.y * 1.5f;
    }

    // Default bindings when the component is first added.
    private void Reset()
    {
        move = new InputAction("Move", InputActionType.Value, expectedControlType: "Vector2");
        move.AddCompositeBinding("2DVector")
            .With("Up", "<Keyboard>/w").With("Down", "<Keyboard>/s")
            .With("Left", "<Keyboard>/a").With("Right", "<Keyboard>/d");
        move.AddCompositeBinding("2DVector")
            .With("Up", "<Keyboard>/upArrow").With("Down", "<Keyboard>/downArrow")
            .With("Left", "<Keyboard>/leftArrow").With("Right", "<Keyboard>/rightArrow");
        move.AddBinding("<Gamepad>/leftStick");
        move.AddBinding("<Gamepad>/dpad");

        jump = Button("Jump", "<Keyboard>/space", "<Gamepad>/buttonSouth");
        dash = Button("Dash", "<Keyboard>/leftShift", "<Keyboard>/rightShift", "<Keyboard>/leftCtrl",
            "<Gamepad>/buttonWest", "<Gamepad>/rightShoulder");
        crouch = Button("Crouch", "<Keyboard>/c", "<Gamepad>/buttonEast");
    }

    private static InputAction Button(string actionName, params string[] paths)
    {
        InputAction action = new InputAction(actionName, InputActionType.Button);
        foreach (string path in paths)
            action.AddBinding(path);
        return action;
    }
}
