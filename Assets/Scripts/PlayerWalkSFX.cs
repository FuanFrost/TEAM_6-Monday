using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class PlayerWalkSFX : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Player player;
    [SerializeField] private Rigidbody2D rb;
    [SerializeField] private AudioSource walkAudioSource;

    [Header("Walk Loop Settings")]
    [SerializeField] private AudioClip walkLoopClip;
    [SerializeField] private float minHorizontalSpeed = 0.15f;

    [Header("Ground Check (Matches Player)")]
    [SerializeField] private Transform groundCheckPoint;
    [SerializeField] private float groundCheckDistance = 0.2f;
    [SerializeField] private LayerMask whatIsGround;

    private void Awake()
    {
        if (player == null)
            player = GetComponent<Player>();

        if (rb == null)
            rb = GetComponent<Rigidbody2D>();

        if (walkAudioSource == null)
            walkAudioSource = GetComponent<AudioSource>();

        walkAudioSource.playOnAwake = false;
        walkAudioSource.loop = true;

        if (walkLoopClip != null)
            walkAudioSource.clip = walkLoopClip;
    }

    private void Update()
    {
        if (walkAudioSource.clip == null)
            return;

        bool isGrounded = IsGrounded();
        bool isMovingHorizontally = Mathf.Abs(rb.linearVelocity.x) > minHorizontalSpeed;
        bool shouldPlayWalkLoop = isGrounded && isMovingHorizontally;

        if (shouldPlayWalkLoop && !walkAudioSource.isPlaying)
        {
            walkAudioSource.Play();
        }
        else if (!shouldPlayWalkLoop && walkAudioSource.isPlaying)
        {
            walkAudioSource.Stop();
        }
    }

    /// <summary>
    /// Checks if the player's "ground" collider is touching a platform collider
    /// </summary>
    /// <returns>Whether the players it touching a platform or not.</returns>
    private bool IsGrounded()
    {
        if (groundCheckPoint == null)
            return false;

        return Physics2D.Raycast(groundCheckPoint.position, Vector2.down, groundCheckDistance, whatIsGround);
    }

    private void OnDisable()
    {
        if (walkAudioSource != null && walkAudioSource.isPlaying)
            walkAudioSource.Stop();
    }
    
    private void someFunc()
    {
        IsGrounded();
    }
}
