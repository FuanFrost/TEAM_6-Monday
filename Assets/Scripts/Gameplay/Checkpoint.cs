using UnityEngine;

/// <summary>
/// A paper flag that saves Ted's progress: touching it makes it the place he comes back to after a hit.
///
/// Why: the level is five segments and every death must be cheap; the checkpoint also names which
/// segment gets restored (blocks, enemies) on respawn.
/// Where to edit: Checkpoint.prefab; place one at the start of each segment in MainGame.unity and assign
/// the segment's SegmentReset. The collider must be a trigger. Sound slot: SoundLibrary.asset > Checkpoint.
/// It only triggers once per level run (a new scene load creates fresh flags).
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class Checkpoint : MonoBehaviour
{
    [Tooltip("Where Ted reappears. Leave empty to use this object's position (put the flag's feet where Ted should stand).")]
    [SerializeField] private Transform respawnAnchor;

    [Tooltip("Optional. The SegmentReset of the segment that starts here; it is restored every time Ted respawns at this flag.")]
    [SerializeField] private SegmentReset segment;

    [Tooltip("Optional. Flag sprite shown before the checkpoint is reached (down).")]
    [SerializeField] private SpriteRenderer flagRenderer;

    [Tooltip("Sprite used for the flag before it is reached (flag down). Ignored if Flag Renderer is empty.")]
    [SerializeField] private Sprite flagDownSprite;

    [Tooltip("Sprite used after Ted touches the flag (flag up). Ignored if Flag Renderer is empty.")]
    [SerializeField] private Sprite flagUpSprite;

    [Tooltip("Optional. Object moved/raised instead of swapping sprites (for example a flag child). Activated when reached.")]
    [SerializeField] private GameObject reachedVisual;

    private bool reached;

    /// <summary>World position where Ted reappears after a hit.</summary>
    public Vector2 RespawnPoint => respawnAnchor != null ? (Vector2)respawnAnchor.position : (Vector2)transform.position;

    /// <summary>The segment restored when Ted respawns here, or null when this checkpoint resets nothing.</summary>
    public SegmentReset Segment => segment;

    /// <summary>True once Ted has touched this flag.</summary>
    public bool Reached => reached;

    private void Reset()
    {
        // Make sure a freshly added component works: checkpoints are triggers.
        Collider2D col = GetComponent<Collider2D>();
        if (col != null) col.isTrigger = true;
    }

    private void Awake()
    {
        ApplyVisual(false);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (reached) return;

        PlayerRespawn player = other.GetComponentInParent<PlayerRespawn>();
        if (player == null) return; // only Ted raises flags

        reached = true;
        ApplyVisual(true);
        Sfx.Play(Sound.Checkpoint, null);
        player.SetCheckpoint(this);
    }

    /// <summary>Switches the flag between its down and up look.</summary>
    private void ApplyVisual(bool up)
    {
        if (flagRenderer != null)
        {
            Sprite sprite = up ? flagUpSprite : flagDownSprite;
            if (sprite != null) flagRenderer.sprite = sprite;
        }
        if (reachedVisual != null) reachedVisual.SetActive(up);
    }
}
