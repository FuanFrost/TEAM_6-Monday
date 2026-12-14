using UnityEngine;

/// <summary>
/// Simple animation made with code, using one picture: turns to face the way you go, breathes
/// when still, waddles when running, stretches in the air and leans into a dash.
/// Lives on the astronaut sprite, a child of the Player's Body.
/// </summary>
[RequireComponent(typeof(SpriteRenderer))]
public class PlayerAnimator : MonoBehaviour
{
    [SerializeField] private float waddleAngle = 6f;
    [SerializeField] private float waddleSpeed = 14f;
    [SerializeField] private float breathe = 0.02f;
    [SerializeField] private float airStretch = 0.08f;
    [SerializeField] private float dashLean = 20f;

    private PlayerController2D player;
    private Rigidbody2D body;
    private SpriteRenderer sprite;
    private Vector3 baseScale;

    private void Awake()
    {
        player = GetComponentInParent<PlayerController2D>();
        body = GetComponentInParent<Rigidbody2D>();
        sprite = GetComponent<SpriteRenderer>();
        baseScale = transform.localScale;
    }

    private void LateUpdate()
    {
        // The picture looks to the right.
        sprite.flipX = player.Facing < 0;

        float angle = 0f;
        float stretch = 0f;

        if (player.IsDashing)
            angle = -dashLean * player.Facing;
        else if (player.IsWallSliding)
            angle = 8f * player.Facing;
        else if (!player.IsGrounded)
            stretch = airStretch;
        else if (Mathf.Abs(body.linearVelocity.x) > 0.5f)
            angle = Mathf.Sin(Time.time * waddleSpeed) * waddleAngle;
        else
            stretch = Mathf.Sin(Time.time * 3f) * breathe;

        transform.localRotation = Quaternion.Euler(0f, 0f, angle);
        transform.localScale = new Vector3(baseScale.x * (1f - stretch), baseScale.y * (1f + stretch), 1f);
    }
}
