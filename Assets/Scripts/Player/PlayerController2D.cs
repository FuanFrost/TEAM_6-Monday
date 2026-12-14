using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// The player's movement: run, jump, dash, wall slide, wall jump and crouch.
/// and the jump always has the same height.
///
/// HOW IT IS BUILT
/// - Update() reads the input every frame, so no button press is missed.
/// - FixedUpdate() moves the Rigidbody2D, because physics runs on a fixed step.
/// - All numbers live in a MovementSettings asset (Assets/Settings/Gameplay), not in this script.
/// - All buttons live in the Input System asset (Assets/Settings/InputSystem_Actions), "Player" map.
///
/// IMPORTANT: the pivot of the Player object is at its FEET. That way crouching only makes the
/// box shorter from the top and the player never leaves the floor.
/// </summary>
[RequireComponent(typeof(Rigidbody2D), typeof(BoxCollider2D))]
public class PlayerController2D : MonoBehaviour
{
    [Header("Setup")]
    [Tooltip("Speeds, jump, dash, wall slide and crouch values.")]
    [SerializeField] private MovementSettings settings;

    [Tooltip("Layers the player can stand on and slide on. Level blocks must use one of these.")]
    [SerializeField] private LayerMask groundLayer;

    [Tooltip("The child with the sprite. It is squashed when crouching.")]
    [SerializeField] private Transform body;

    [Tooltip("Input actions to use. Leave empty to use the project-wide actions.")]
    [SerializeField] private InputActionAsset inputActions;

    // ---- Components ----
    private Rigidbody2D rb;
    private BoxCollider2D box;

    // A material with no friction. Used in the air so the player cannot hang on the side of a block.
    private PhysicsMaterial2D slipperyMaterial;

    // ---- Input actions, taken from the "Player" map ----
    private InputActionMap playerMap;
    private InputAction moveAction;
    private InputAction jumpAction;
    private InputAction dashAction;
    private InputAction crouchAction;

    // ---- Values remembered from the start ----
    private Vector2 standingSize;      // Collider size when standing.
    private float standingBodyHeight;  // Sprite scale on Y when standing.
    private Vector3 spawn;             // Where the player goes back to after falling.

    // ---- What the player is asking for right now ----
    private Vector2 moveInput;         // x: left/right, y: up/down, from -1 to 1.
    private bool crouchHeld;
    private bool jumpQueued;           // Jump pressed; it happens on the next physics step.

    // ---- Dash ----
    private Vector2 dashDirection;
    private float dashTimeLeft;        // Greater than 0 while dashing.
    private float nextDashTime;        // Time.time when the next dash is allowed.

    // ---- Wall jump ----
    private int wallSide;              // Side of the last wall we held: -1 left, 1 right.
    private float wallJumpUntil;       // Until this Time.time a wall jump is allowed.
    private bool wallJumpQueued;       // Wall jump pressed; it happens on the next physics step.
    private float wallJumpLockUntil;   // Until this Time.time the stick cannot steer left/right.
    private int wallJumpedFrom;        // Side of the wall we just jumped from.

    private float airTime;             // Seconds since we left the floor, used for the landing sound.

    // ---- State other scripts can read (for animation, sound, UI...) ----
    public bool IsGrounded { get; private set; }
    public bool IsCrouching { get; private set; }
    public bool IsDashing => dashTimeLeft > 0f;
    public bool IsWallSliding { get; private set; }

    /// <summary>1 when looking right, -1 when looking left.</summary>
    public int Facing { get; private set; } = 1;

    // =====================================================================================
    // SCRIPTED CONTROL (cutscenes, tutorials, tests)
    // =====================================================================================

    /// <summary>Set to true to ignore the keyboard/gamepad and drive the player from another script.</summary>
    public bool UseScriptedInput { get; set; }

    /// <summary>Same as holding the stick in a direction. Only used when UseScriptedInput is true.</summary>
    public void SetScriptedInput(Vector2 direction, bool holdCrouch)
    {
        moveInput = direction;
        crouchHeld = holdCrouch;
    }

    // =====================================================================================
    // ACTIONS
    // =====================================================================================

    /// <summary>Jump from the ground, or kick off a wall you are holding.</summary>
    public void PressJump()
    {
        if (IsCrouching || IsDashing)
            return;

        if (IsGrounded)
            jumpQueued = true;
        else if (Time.time <= wallJumpUntil)
            wallJumpQueued = true;
    }

    /// <summary>Dash in the direction being held, or straight ahead if nothing is held.</summary>
    public void PressDash()
    {
        // No dash while crouched, while already dashing, or before the cooldown ends.
        if (IsCrouching || IsDashing || Time.time < nextDashTime)
            return;

        dashDirection = moveInput.sqrMagnitude > 0.04f ? moveInput.normalized : new Vector2(Facing, 0f);

        // The dash lasts a bit longer when you already have momentum (8% to 46% longer).
        float forward = Mathf.Max(0f, Vector2.Dot(rb.linearVelocity, dashDirection));
        float length = 1.08f
            + Mathf.Clamp01(forward / Mathf.Max(1f, settings.moveSpeed)) * 0.22f                     // running into it
            + Mathf.Clamp01(Mathf.Max(0f, rb.linearVelocity.y) / Mathf.Max(1f, settings.jumpVelocity)) * 0.12f // rising
            + (IsGrounded ? 0f : 0.04f);                                                             // in the air

        dashTimeLeft = settings.dashDuration * Mathf.Clamp(length, 1.08f, 1.46f);
        Sfx.Play(Sound.Dash);
        nextDashTime = Time.time + settings.dashCooldown;
        jumpQueued = false;
        wallJumpQueued = false;
        wallJumpLockUntil = 0f;
    }

    /// <summary>Go back to the start position. Also call this from spikes or other hazards.</summary>
    public void Respawn()
    {
        transform.position = spawn;
        rb.position = spawn;
        rb.linearVelocity = Vector2.zero;
        dashTimeLeft = 0f;
        airTime = 0f;
        wallJumpUntil = 0f;
        wallJumpLockUntil = 0f;
        wallJumpQueued = false;
    }

    // =====================================================================================
    // UNITY EVENTS
    // =====================================================================================

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        box = GetComponent<BoxCollider2D>();

        // Remember the standing shape so we can restore it after crouching.
        standingSize = box.size;
        if (body != null)
            standingBodyHeight = body.localScale.y;
        spawn = transform.position;

        slipperyMaterial = new PhysicsMaterial2D("Player Air (no friction)") { friction = 0f, bounciness = 0f };

        // Look up the actions by name. To change a button, edit the Input Actions asset, not this code.
        InputActionAsset asset = inputActions != null ? inputActions : InputSystem.actions;
        playerMap = asset.FindActionMap("Player", true);
        moveAction = playerMap.FindAction("Move", true);
        jumpAction = playerMap.FindAction("Jump", true);
        dashAction = playerMap.FindAction("Dash", true);
        crouchAction = playerMap.FindAction("Crouch", true);
    }

    // Actions only report input while their map is enabled.
    private void OnEnable() => playerMap.Enable();

    private void OnDisable() => playerMap.Disable();

    // The material was created by code, so we destroy it ourselves.
    private void OnDestroy() => Destroy(slipperyMaterial);
    
    private void Update()
    {
        // Do nothing while the game is paused (or just closed the pause menu).
        if (Time.timeScale <= 0f || BattlePauseMenuController.InputBlocked)
            return;

        if (!UseScriptedInput)
        {
            moveInput = moveAction.ReadValue<Vector2>();

            // Crouch with its own button, or by pushing the stick / pressing down.
            crouchHeld = crouchAction.IsPressed() || moveInput.y < -0.5f;

            if (jumpAction.WasPressedThisFrame())
                PressJump();
            if (dashAction.WasPressedThisFrame())
                PressDash();
        }

        if (Mathf.Abs(moveInput.x) > 0.1f && !IsDashing && Time.time >= wallJumpLockUntil)
            Facing = moveInput.x > 0f ? 1 : -1;
    }

    // Runs on every physics step: this is where the player actually moves.
    private void FixedUpdate()
    {
        // 1. Fell out of the level?
        if (transform.position.y < settings.killHeight)
        {
            Sfx.Play(Sound.FallOut);
            Respawn();
            return;
        }

        // 2. Look at the world.
        IsGrounded = CheckGround();
        UpdateCrouch();

        // Landing sound, only after really being in the air (not for tiny bumps).
        if (IsGrounded)
        {
            if (airTime > 0.1f)
                Sfx.Play(Sound.Land);
            airTime = 0f;
        }
        else
        {
            airTime += Time.fixedDeltaTime;
        }

        // No friction in the air, normal friction on the floor.
        SetMaterial(IsGrounded ? null : slipperyMaterial);

        // 3. A dash takes over all movement until it ends.
        if (IsDashing)
        {
            UpdateDash();
            return;
        }

        // Touching the floor ends anything left over from a wall jump.
        if (IsGrounded)
        {
            wallJumpUntil = 0f;
            wallJumpLockUntil = 0f;
        }

        // 4. Run: set the horizontal speed directly and keep the vertical one.
        // Right after a wall jump we skip this, so the kick away from the wall is not cancelled.
        float speed = settings.moveSpeed * (IsCrouching ? settings.crouchSpeed : 1f);
        if (Time.time >= wallJumpLockUntil)
            rb.linearVelocity = new Vector2(moveInput.x * speed, rb.linearVelocity.y);

        // 5. Jump: replace the vertical speed.
        if (jumpQueued)
        {
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, settings.jumpVelocity);
            jumpQueued = false;
            Sfx.Play(Sound.Jump);
        }

        // Wall jump: go up and away from the wall.
        if (wallJumpQueued)
        {
            rb.linearVelocity = new Vector2(-wallSide * settings.wallJumpPush, settings.wallJumpVelocity);
            wallJumpLockUntil = Time.time + settings.wallJumpLockTime;
            wallJumpedFrom = wallSide;
            wallJumpUntil = 0f;
            wallJumpQueued = false;
            Facing = -wallSide;
            Sfx.Play(Sound.WallJump);
        }

        // 6. Wall slide can override what we just set.
        UpdateWallSlide();
    }

    // =====================================================================================
    // HELPERS
    // =====================================================================================

    // While dashing: no gravity, constant speed in the dash direction.
    private void UpdateDash()
    {
        IsWallSliding = false;
        rb.gravityScale = 0f;
        rb.linearVelocity = dashDirection * settings.dashSpeed;

        dashTimeLeft -= Time.fixedDeltaTime;
        if (dashTimeLeft > 0f)
            return;

        // Dash finished: gravity comes back and only part of the speed is kept.
        rb.gravityScale = settings.gravityScale;
        rb.linearVelocity = dashDirection * (settings.dashSpeed * settings.dashExitSpeed);
    }

    // Is there floor under the feet?
    private bool CheckGround()
    {
        // A thin box under the feet, a bit narrower than the player so walls never count as floor.
        Vector2 size = new Vector2(box.size.x * 0.9f, 0.05f);
        return rb.linearVelocity.y <= 0.01f && // Moving up means we just jumped.
               Physics2D.OverlapBox(rb.position + Vector2.down * 0.05f, size, 0f, groundLayer) != null;
    }

    // Shrink or restore the player.
    private void UpdateCrouch()
    {
        bool wantsCrouch = crouchHeld && IsGrounded && !IsDashing;

        // Nothing to change, or we want to stand up but there is a roof above.
        if (wantsCrouch == IsCrouching || (!wantsCrouch && !HasHeadroom()))
            return;

        IsCrouching = wantsCrouch;
        float ratio = IsCrouching ? settings.crouchHeight : 1f;

        // Offset is half the height because the pivot is at the feet.
        box.size = new Vector2(standingSize.x, standingSize.y * ratio);
        box.offset = new Vector2(0f, box.size.y * 0.5f);

        if (body != null)
        {
            body.localScale = new Vector3(body.localScale.x, standingBodyHeight * ratio, 1f);
            body.localPosition = new Vector3(0f, box.size.y * 0.5f, 0f);
        }
    }

    // Is the space above the crouched player free?
    private bool HasHeadroom()
    {
        float low = box.size.y;        // Current (crouched) height.
        float high = standingSize.y;   // Height we want to go back to.
        Vector2 center = rb.position + Vector2.up * ((low + high) * 0.5f);
        Vector2 size = new Vector2(standingSize.x * 0.9f, high - low - 0.05f);
        return size.y <= 0f || Physics2D.OverlapBox(center, size, 0f, groundLayer) == null;
    }

    // Wall slide: in the air, falling, and HOLDING the direction of a wall.
    private void UpdateWallSlide()
    {
        bool pushingWall = false;
        if (!IsGrounded && Mathf.Abs(moveInput.x) > 0.1f)
            pushingWall = HasWall(moveInput.x > 0f ? 1 : -1);

        // Remember this wall so jump can kick off it. The short grace time forgives a player who
        // lets go of the direction just before pressing jump.
        int side = moveInput.x > 0f ? 1 : -1;
        bool justLeftIt = Time.time < wallJumpLockUntil && side == wallJumpedFrom;
        if (pushingWall && !justLeftIt)
        {
            wallSide = side;
            wallJumpUntil = Time.time + settings.wallJumpGraceTime;
        }

        // Only while falling (or still). Going up past a wall is a normal jump.
        IsWallSliding = pushingWall && rb.linearVelocity.y <= 0.01f;

        // Gravity is off during the slide; we control the falling speed ourselves.
        rb.gravityScale = IsWallSliding ? 0f : settings.gravityScale;
        if (!IsWallSliding)
            return;

        // Move the falling speed towards the slide speed. The x10 keeps the Classic feel.
        float y = Mathf.MoveTowards(rb.linearVelocity.y, -settings.wallSlideSpeed,
            settings.wallSlideAcceleration * Time.fixedDeltaTime * 10f);
        rb.linearVelocity = new Vector2(0f, y);
    }

    // Is there a wall touching the given side? (-1 left, 1 right)
    private bool HasWall(int side)
    {
        // A thin box right next to the player, covering most of its height.
        Vector2 center = rb.position + box.offset + new Vector2(side * (box.size.x * 0.5f + 0.06f), 0f);
        Vector2 size = new Vector2(0.1f, box.size.y * 0.9f);

        foreach (Collider2D hit in Physics2D.OverlapBoxAll(center, size, 0f, groundLayer))
        {
            // Thin platforms are not walls.
            if (hit.bounds.size.y >= settings.minWallHeight)
                return true;
        }

        return false;
    }

    // Only assign the material when it changes.
    private void SetMaterial(PhysicsMaterial2D material)
    {
        if (box.sharedMaterial != material)
            box.sharedMaterial = material;
    }
}
