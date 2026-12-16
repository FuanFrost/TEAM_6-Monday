using UnityEngine;

/// <summary>
/// A bat battery pickup: touching it refills Ted's float charge, then it hides and comes back after a few seconds.
///
/// Why: lets Ted chain floats across the long gaps without touching the ground.
/// Where to edit: put this on a trigger object (Collider2D with Is Trigger) with a sprite, and assign the
/// shared LevelTuning asset in Tuning (batteryRespawn seconds). Restored by SegmentReset through <see cref="IResettable"/>.
/// The object stays active while hidden (only renderers and collider are switched off) so its timer keeps running.
/// </summary>
public class BatBattery : MonoBehaviour, IResettable
{
    [Tooltip("Shared level tuning asset (batteryRespawn seconds).")]
    [SerializeField] private LevelTuning tuning;

    private Collider2D[] colliders;
    private Renderer[] renderers;
    private bool hidden;
    private float respawnAt;   // Time.unscaledTime when the battery comes back

    /// <summary>Caches the parts that get switched off while hidden.</summary>
    private void Awake()
    {
        colliders = GetComponentsInChildren<Collider2D>(true);
        renderers = GetComponentsInChildren<Renderer>(true);
    }

    /// <summary>Gives Ted a float refill and starts the respawn timer.</summary>
    private void OnTriggerEnter2D(Collider2D other)
    {
        if (hidden) return;
        PlayerControls player = other.GetComponentInParent<PlayerControls>();
        if (player == null) return;

        player.RefillFloat();
        Sfx.Play(Sound.BatteryPickup);
        float wait = tuning != null ? tuning.batteryRespawn : 2.5f;
        respawnAt = Time.unscaledTime + wait;
        SetHidden(true);
    }

    /// <summary>Brings the battery back once the respawn time has passed (real time, so pausing is safe).</summary>
    private void Update()
    {
        if (hidden && Time.unscaledTime >= respawnAt) SetHidden(false);
    }

    /// <summary>Shows or hides the battery by toggling renderers and colliders.</summary>
    private void SetHidden(bool value)
    {
        hidden = value;
        foreach (Renderer r in renderers) r.enabled = !value;
        foreach (Collider2D c in colliders) c.enabled = !value;
    }

    /// <summary>Makes the battery available again immediately (called by SegmentReset).</summary>
    public void ResetState()
    {
        if (colliders == null) Awake();
        SetHidden(false);
    }
}
