using UnityEngine;

/// <summary>
/// Selects Ted, bat or duck artwork from the real ability state, independently of the physics collider.
/// Assign the Visual child, DuckToggle and AppearanceSettings on MainGame's Player.
/// The full sprite canvas keeps its standing height while ducking, because the duck art already occupies half of it.
/// </summary>
[RequireComponent(typeof(PlayerControls), typeof(Rigidbody2D), typeof(CapsuleCollider2D))]
public class PlayerAppearance : MonoBehaviour
{
    [Tooltip("Shared frame lists and animation speed in Assets/Settings/Gameplay/AppearanceSettings.asset.")]
    [SerializeField] private AppearanceSettings settings;
    [Tooltip("Sprite renderer on the Player's Visual child; never scales the physics root.")]
    [SerializeField] private SpriteRenderer visual;
    [Tooltip("Existing DuckToggle on the Duck HUD button.")]
    [SerializeField] private DuckToggle duck;

    private PlayerControls controls;
    private Rigidbody2D body;
    private CapsuleCollider2D capsule;
    private float standingHeight;
    private Sprite[] currentFrames;
    private float animationTime;

    private void Awake()
    {
        controls = GetComponent<PlayerControls>();
        body = GetComponent<Rigidbody2D>();
        capsule = GetComponent<CapsuleCollider2D>();
        standingHeight = capsule.bounds.size.y;
    }

    private void LateUpdate()
    {
        if (settings == null || visual == null) return;

        bool moving = Mathf.Abs(body.linearVelocity.x) > settings.walkThreshold;
        Sprite[] frames = duck != null && duck.IsDucked
            ? (moving ? settings.duckWalk : settings.duckIdle)
            : controls.IsFloating ? settings.bat : moving ? settings.walk : settings.idle;

        // Each state starts on its first frame; zero scaled delta freezes the current pose in menus.
        if (frames != currentFrames) { currentFrames = frames; animationTime = 0f; }
        else animationTime += Time.deltaTime;
        if (frames == null || frames.Length == 0) return;

        Sprite frame = frames[Mathf.FloorToInt(animationTime * settings.framesPerSecond) % frames.Length];
        if (frame == null) return;
        visual.sprite = frame;

        // Cancel the root's duck scaling for the artwork only. Its painted duck is already shorter.
        Vector3 parentScale = visual.transform.parent.lossyScale;
        float scale = standingHeight / Mathf.Max(frame.bounds.size.y, 0.001f);
        visual.transform.localScale = new Vector3(scale / parentScale.x, scale / parentScale.y, 1f);
        Vector3 position = transform.position;
        position.y = capsule.bounds.min.y - frame.bounds.min.y * scale;
        visual.transform.position = position;
    }
}
