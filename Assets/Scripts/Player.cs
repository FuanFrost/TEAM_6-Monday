
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using TMPro;

public class Player : MonoBehaviour
{
    private Rigidbody2D rb;
    private Animator anim;
    private bool controlsEnabled = true;

    [Header("Movement")]
    [SerializeField, Range(1, 2)] private int playerNumber = 1;
    [SerializeField] private float moveSpeed;
    [SerializeField] private float jumpForce;
    [SerializeField] private float doubleJumpForce;
    private bool canDoubleJump;

    [Header("Buffer & Coyote jump")]
    [SerializeField] private float bufferJumpWindow = .25f;
    private float bufferJumpActivated = -1;

    [SerializeField] private float coyoteJumpWindow = .5f;
    private float coyoteJumpActivated = -1;

    [Header("Wall interactions")]
    [SerializeField] private float wallJumpDuration = .6f;
    [SerializeField] private Vector2 wallJumpForce;
    private bool isWallJumping;
    private Coroutine wallJumpRoutine;

    [Header("Knockback")]
    [SerializeField] private float knockbackDuration = 1;
    [SerializeField] private Vector2 knockbackPower;
    private bool isKnocked;

    [Header("Collision")]
    [SerializeField] private float groundCheckDistnace;
    [SerializeField] private float wallCheckDistance;
    [SerializeField] private LayerMask whatIsGround;

    private bool isGrounded;
    private bool isAirborne;
    private bool isWallDetected;

    private float xInput;
    private float yInput;

    private bool facingRight = true;
    private int facingDir = 1;

    [SerializeField] private Transform groundCheckPoint;

    [Header("Score")]
    [SerializeField] private int score;
    [SerializeField] private TMP_Text scoreText;

    public int Score => score;

    private Vector3 initialSpawnPosition;
    private Vector3 lastCheckpointPosition;
    private bool hasCheckpoint;

    public int PlayerNumber => playerNumber;
    public bool HasCheckpoint => hasCheckpoint;

    public Vector3 InitialSpawnPosition => initialSpawnPosition;

    public Vector3 LastCheckpointPosition =>
        hasCheckpoint ? lastCheckpointPosition : initialSpawnPosition;

    private void Awake()
    {
        playerNumber = Mathf.Clamp(playerNumber, 1, 2);

        rb = GetComponent<Rigidbody2D>();
        anim = GetComponent<Animator>();

        initialSpawnPosition = transform.position;
        lastCheckpointPosition = initialSpawnPosition;

        UpdateScoreDisplay();
    }

    private void Update()
    {
        UpdateAirbornStatus();

        // Question menu input.
        if (!controlsEnabled)
        {
            HandleQuestionInput();
            HandleCollision();
            UpdateAnimations();
            return;
        }

        if (isKnocked)
            return;

        HandleInput();
        HandleWallSlide();
        HandleMovement();
        HandleFlip();
        HandleCollision();
        UpdateAnimations();
    }

    private void UpdateAnimations()
    {
        anim.SetFloat("xVelocity", Mathf.Abs(rb.linearVelocity.x));
        anim.SetFloat("yVelocity", rb.linearVelocity.y);
        anim.SetBool("isGrounded", isGrounded);

        if (isGrounded && Mathf.Abs(rb.linearVelocity.x) < 0.1f)
        {
            if (Random.Range(0f, 1f) < 0.001f)
            {
                anim.SetTrigger("IdleSpecialTrigger");
            }
        }
    }

    public void Knockback()
    {
        if (isKnocked)
            return;

        StartCoroutine(KnockbackRoutine());

        rb.linearVelocity = new Vector2(
            knockbackPower.x * -facingDir,
            knockbackPower.y
        );
    }

    public void SetControlEnabled(bool enabled)
    {
        controlsEnabled = enabled;

        if (!enabled)
        {
            xInput = 0f;
            yInput = 0f;
            rb.linearVelocity = Vector2.zero;
        }
    }

    public void RespawnAt(Vector3 position)
    {
        transform.position = position;
        ResetState();
    }

    public void SetCheckpoint(Vector3 position)
    {
        lastCheckpointPosition = position;
        hasCheckpoint = true;
    }

    public void RespawnAtLastCheckpoint()
    {
        RespawnAt(LastCheckpointPosition);
    }

    public void ResetState()
    {
        StopAllCoroutines();

        isKnocked = false;
        isWallJumping = false;
        isAirborne = false;
        canDoubleJump = true;

        bufferJumpActivated = -1f;
        coyoteJumpActivated = -1f;

        rb.linearVelocity = Vector2.zero;

        HandleCollision();
        UpdateAnimations();
    }

    private IEnumerator KnockbackRoutine()
    {
        isKnocked = true;

        yield return new WaitForSeconds(knockbackDuration);

        isKnocked = false;
    }

    private void UpdateAirbornStatus()
    {
        if (isGrounded && isAirborne)
            HandleLanding();

        if (!isGrounded && !isAirborne)
            BecomeAirborne();
    }

    private void BecomeAirborne()
    {
        isAirborne = true;

        if (rb.linearVelocity.y < 0)
            ActivateCoyoteJump();
    }

    private void HandleLanding()
    {
        isAirborne = false;
        canDoubleJump = true;

        AttemptBufferJump();
    }

    private void HandleInput()
    {
        xInput = 0f;
        yInput = 0f;

        bool jumpPressed = false;

        Keyboard keyboard = Keyboard.current;

        if (keyboard != null && PlayerJoin.UsesKeyboard(playerNumber))
        {
            if (PlayerJoin.Ready)
            {
                // Only one player has the keyboard, so WASD, the arrows and Space all work.
                xInput = ReadAxis(
                    keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed,
                    keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed
                );

                yInput = ReadAxis(
                    keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed,
                    keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed
                );

                jumpPressed =
                    keyboard.spaceKey.wasPressedThisFrame ||
                    keyboard.wKey.wasPressedThisFrame ||
                    keyboard.upArrowKey.wasPressedThisFrame ||
                    keyboard.rightCtrlKey.wasPressedThisFrame ||
                    keyboard.numpad0Key.wasPressedThisFrame;
            }
            else if (playerNumber == 1)
            {
                xInput = ReadAxis(
                    keyboard.dKey.isPressed,
                    keyboard.aKey.isPressed
                );

                yInput = ReadAxis(
                    keyboard.wKey.isPressed,
                    keyboard.sKey.isPressed
                );

                jumpPressed =
                    keyboard.spaceKey.wasPressedThisFrame ||
                    keyboard.wKey.wasPressedThisFrame;
            }
            else
            {
                xInput = ReadAxis(
                    keyboard.rightArrowKey.isPressed,
                    keyboard.leftArrowKey.isPressed
                );

                yInput = ReadAxis(
                    keyboard.upArrowKey.isPressed,
                    keyboard.downArrowKey.isPressed
                );

                jumpPressed =
                    keyboard.upArrowKey.wasPressedThisFrame ||
                    keyboard.rightCtrlKey.wasPressedThisFrame ||
                    keyboard.numpad0Key.wasPressedThisFrame;
            }
        }

        Gamepad gamepad = PlayerJoin.GamepadFor(playerNumber);

        if (gamepad != null)
        {
            Vector2 stick = gamepad.leftStick.ReadValue();
            Vector2 dpad = gamepad.dpad.ReadValue();

            Vector2 padMove =
                stick.sqrMagnitude > dpad.sqrMagnitude ? stick : dpad;

            if (Mathf.Abs(padMove.x) > Mathf.Abs(xInput))
                xInput = padMove.x;

            if (Mathf.Abs(padMove.y) > Mathf.Abs(yInput))
                yInput = padMove.y;

            jumpPressed |= gamepad.buttonSouth.wasPressedThisFrame;
        }

        xInput = Mathf.Clamp(xInput, -1f, 1f);
        yInput = Mathf.Clamp(yInput, -1f, 1f);

        if (jumpPressed)
        {
            JumpButton();
            RequestBufferJump();
        }
    }

    private static float ReadAxis(bool positive, bool negative)
    {
        return (positive ? 1f : 0f) - (negative ? 1f : 0f);
    }

    #region Coyote & Buffer Jump

    private void RequestBufferJump()
    {
        if (isAirborne)
            bufferJumpActivated = Time.time;
    }

    private void AttemptBufferJump()
    {
        if (Time.time < bufferJumpActivated + bufferJumpWindow)
        {
            bufferJumpActivated = Time.time - 1;
            Jump();
        }
    }

    private void ActivateCoyoteJump()
    {
        coyoteJumpActivated = Time.time;
    }

    private void CancelCoyoteJump()
    {
        coyoteJumpActivated = Time.time - 1;
    }

    #endregion

    private void JumpButton()
    {
        bool coyoteJumpAvailable =
            Time.time < coyoteJumpActivated + coyoteJumpWindow;

        if (isGrounded || coyoteJumpAvailable)
        {
            Jump();
        }
        else if (isWallDetected && !isGrounded)
        {
            WallJump();
        }
        else if (canDoubleJump)
        {
            DoubleJump();
        }

        CancelCoyoteJump();
    }

    private void Jump()
    {
        rb.linearVelocity = new Vector2(
            rb.linearVelocity.x,
            jumpForce
        );

        AudioManager.Instance?.PlayPlayerJump();
    }

    private void DoubleJump()
    {
        if (isWallJumping)
        {
            if (wallJumpRoutine != null)
                StopCoroutine(wallJumpRoutine);

            isWallJumping = false;
        }

        canDoubleJump = false;

        rb.linearVelocity = new Vector2(
            rb.linearVelocity.x,
            doubleJumpForce
        );

        AudioManager.Instance?.PlayPlayerJump();
    }

    private void WallJump()
    {
        canDoubleJump = true;

        rb.linearVelocity = new Vector2(
            wallJumpForce.x * -facingDir,
            wallJumpForce.y
        );

        AudioManager.Instance?.PlayPlayerJump();

        Flip();

        wallJumpRoutine = StartCoroutine(WallJumpRoutine());
    }

    private IEnumerator WallJumpRoutine()
    {
        isWallJumping = true;

        yield return new WaitForSeconds(wallJumpDuration);

        isWallJumping = false;
    }

    private void HandleWallSlide()
    {
        bool canWallSlide =
            isWallDetected && rb.linearVelocity.y < 0;

        float yModifier = yInput < 0 ? 1 : .05f;

        if (!canWallSlide)
            return;

        rb.linearVelocity = new Vector2(
            rb.linearVelocity.x,
            rb.linearVelocity.y * yModifier
        );
    }

    private void HandleCollision()
    {
        isGrounded = Physics2D.Raycast(
            groundCheckPoint.position,
            Vector2.down,
            groundCheckDistnace,
            whatIsGround
        );

        isWallDetected = Physics2D.Raycast(
            transform.position,
            Vector2.right * facingDir,
            wallCheckDistance,
            whatIsGround
        );
    }

    private void HandleMovement()
    {
        if (isWallDetected)
            return;

        if (isWallJumping)
            return;

        rb.linearVelocity = new Vector2(
            xInput * moveSpeed,
            rb.linearVelocity.y
        );
    }

    private void HandleFlip()
    {
        if (xInput < 0 && facingRight ||
            xInput > 0 && !facingRight)
        {
            Flip();
        }
    }

    private void Flip()
    {
        facingDir *= -1;

        transform.Rotate(0, 180, 0);

        facingRight = !facingRight;
    }

    private void OnDrawGizmos()
    {
        if (groundCheckPoint != null)
        {
            Gizmos.DrawLine(
                groundCheckPoint.position,
                groundCheckPoint.position +
                Vector3.down * groundCheckDistnace
            );
        }

        Gizmos.DrawLine(
            transform.position,
            new Vector2(
                transform.position.x +
                (wallCheckDistance * facingDir),
                transform.position.y
            )
        );
    }

    #region Question Input

    private void HandleQuestionInput()
    {
        // Only the player who triggered a question can answer it.
        QuestionPickup pickup = QuestionPickup.ActiveFor(this);

        if (pickup == null)
            return;

        Keyboard keyboard = Keyboard.current;

        if (keyboard != null && PlayerJoin.UsesKeyboard(playerNumber))
        {
            if (keyboard.wKey.wasPressedThisFrame ||
                keyboard.upArrowKey.wasPressedThisFrame)
            {
                pickup.NavigateAnswers(-1);
            }

            if (keyboard.sKey.wasPressedThisFrame ||
                keyboard.downArrowKey.wasPressedThisFrame)
            {
                pickup.NavigateAnswers(1);
            }

            if (keyboard.spaceKey.wasPressedThisFrame ||
                keyboard.enterKey.wasPressedThisFrame ||
                keyboard.numpadEnterKey.wasPressedThisFrame)
            {
                pickup.SelectAnswer();
            }
        }

        Gamepad gamepad = PlayerJoin.GamepadFor(playerNumber);

        if (gamepad != null)
        {
            if (gamepad.dpad.up.wasPressedThisFrame ||
                gamepad.leftStick.up.wasPressedThisFrame)
            {
                pickup.NavigateAnswers(-1);
            }

            if (gamepad.dpad.down.wasPressedThisFrame ||
                gamepad.leftStick.down.wasPressedThisFrame)
            {
                pickup.NavigateAnswers(1);
            }

            if (gamepad.buttonSouth.wasPressedThisFrame)
            {
                pickup.SelectAnswer();
            }
        }
    }

    #endregion

    #region Score

    private void UpdateScoreDisplay()
    {
        if (scoreText != null)
        {
            scoreText.text =
                $"Player {playerNumber} Score: {score}";
        }
    }

    public void AddScore(int amount)
    {
        if (UIManager.Instance != null &&
            UIManager.Instance.HasWinner)
        {
            return;
        }

        score += amount;

        UpdateScoreDisplay();

        Debug.Log($"Player {playerNumber} Score: {score}");

        UIManager.Instance?.CheckWinner();
    }

    /// <summary>Takes points away (the alien's penalty). Does not check for a winner.</summary>
    public void RemoveScore(int amount, bool allowNegative = false)
    {
        if (amount <= 0)
            return;

        if (UIManager.Instance != null &&
            UIManager.Instance.HasWinner)
        {
            return;
        }

        score -= amount;

        if (!allowNegative && score < 0)
            score = 0;

        UpdateScoreDisplay();

        Debug.Log($"Player {playerNumber} lost {amount} points. Score: {score}");
    }

    #endregion
}
