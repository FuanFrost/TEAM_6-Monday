using UnityEngine;

/// <summary>
/// A collectible bell. Path bells are needed to open the belfry gate; bonus bells are optional extras.
///
/// Why: bells give the level a goal and reward exploration; GameProgress remembers them by id so a bell
/// is never counted twice, even if Ted respawns and walks over the same spot again.
/// Where to edit: Bell.prefab and BonusBell.prefab (tick Is Bonus on the bonus one). The collider must be
/// a trigger. The id is the object's name, so give every bell in MainGame.unity a unique name.
/// Sound slot: SoundLibrary.asset > BellCollect.
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class BellPickup : MonoBehaviour
{
    [Tooltip("Bonus bells are optional and do not count towards opening the gate. Path bells do.")]
    [SerializeField] private bool isBonus;

    [Tooltip("Optional. The visual that spins and bobs (usually the sprite child). Empty = this object.")]
    [SerializeField] private Transform visual;

    [Tooltip("Degrees per second the bell turns around the vertical axis.")]
    [SerializeField] private float spinSpeed = 120f;

    [Tooltip("How far (units) the bell floats up and down.")]
    [SerializeField] private float bobHeight = 0.15f;

    [Tooltip("How many full bob cycles per second.")]
    [SerializeField] private float bobFrequency = 0.6f;

    private Vector3 visualStart;
    private float phase;

    /// <summary>Unique id used by GameProgress: the name of this object.</summary>
    public string Id => gameObject.name;

    /// <summary>True for optional bells that do not count for the gate.</summary>
    public bool IsBonus => isBonus;

    private void Reset()
    {
        Collider2D col = GetComponent<Collider2D>();
        if (col != null) col.isTrigger = true;
    }

    private void Awake()
    {
        if (visual == null) visual = transform;
        visualStart = visual.localPosition;
        phase = Random.value * Mathf.PI * 2f; // so neighbouring bells do not bob in sync
    }

    private void Update()
    {
        visual.Rotate(0f, spinSpeed * Time.deltaTime, 0f, Space.Self);
        Vector3 p = visualStart;
        p.y += Mathf.Sin(Time.time * bobFrequency * Mathf.PI * 2f + phase) * bobHeight;
        visual.localPosition = p;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.GetComponentInParent<PlayerControls>() == null) return;

        GameProgress.CollectBell(Id, isBonus);
        Sfx.Play(Sound.BellCollect, null);
        gameObject.SetActive(false);
    }
}
