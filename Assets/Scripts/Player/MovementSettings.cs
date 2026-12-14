using UnityEngine;

/// <summary>
/// All the numbers for player movement, in one asset the team can edit without touching code.
///
/// The asset in use is Assets/Settings/Gameplay/ClassicMovement. CHANGE VALUES THERE.
/// The numbers written below are only the defaults for NEW assets; editing them
/// does not change an asset that already exists.
/// </summary>
[CreateAssetMenu(menuName = "Platformer/Movement Settings")]
public class MovementSettings : ScriptableObject
{
    [Header("Run and jump")]
    [Tooltip("Horizontal speed, in units per second.")]
    public float moveSpeed = 6f;

    [Tooltip("Upward speed given by a jump. Higher = higher jump.")]
    public float jumpVelocity = 12f;

    [Tooltip("How strong gravity pulls the player. Higher = shorter, faster jumps.")]
    public float gravityScale = 3f;

    [Header("Dash")]
    [Tooltip("Speed during the dash.")]
    public float dashSpeed = 15f;

    [Tooltip("Base length of the dash in seconds.")]
    public float dashDuration = 0.21f;

    [Tooltip("Seconds you must wait between two dashes.")]
    public float dashCooldown = 0.75f;

    [Tooltip("Share of dash speed kept on the frame the dash ends.")]
    [Range(0f, 1f)] public float dashExitSpeed = 0.35f;

    [Header("Wall slide")]
    [Tooltip("Constant falling speed while sliding down a wall. Lower = slower slide.")]
    public float wallSlideSpeed = 2.5f;

    [Tooltip("How quickly you reach the slide speed.")]
    public float wallSlideAcceleration = 50f;

    [Tooltip("Blocks shorter than this are not walls you can slide on.")]
    public float minWallHeight = 1f;

    [Header("Wall jump")]
    [Tooltip("Upward speed of a jump from a wall.")]
    public float wallJumpVelocity = 12f;

    [Tooltip("Speed that pushes you away from the wall.")]
    public float wallJumpPush = 6f;

    [Tooltip("Seconds after a wall jump during which left/right is ignored.")]
    public float wallJumpLockTime = 0.18f;

    [Tooltip("Seconds you can still wall jump after letting go of the wall.")]
    public float wallJumpGraceTime = 0.12f;

    [Header("Crouch")]
    [Tooltip("Height while crouched, as a share of the standing height.")]
    [Range(0.2f, 1f)] public float crouchHeight = 0.5f;

    [Tooltip("Speed while crouched, as a share of the normal speed.")]
    [Range(0f, 1f)] public float crouchSpeed = 0.5f;

    [Header("Respawn")]
    [Tooltip("Falling below this height sends the player back to where they started.")]
    public float killHeight = -10f;
}
