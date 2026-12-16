using UnityEngine;

/// <summary>
/// The gate to the belfry: opens (disappears) when Ted carries enough path bells, otherwise plays a hint line.
///
/// Why: gives the bells a purpose and a clear gate to the end of the level.
/// Where to edit: put this on the gate object (solid Collider2D, or a trigger in front of it) and assign the
/// shared LevelTuning asset in Tuning (bellsToOpen). The "Belfry_Locked" story node holds the hint text.
/// </summary>
public class BelfryGate : MonoBehaviour
{
    [Tooltip("Shared level tuning asset (bellsToOpen).")]
    [SerializeField] private LevelTuning tuning;

    [Tooltip("Story node played when Ted touches the gate without enough bells.")]
    [SerializeField] private string lockedNode = "Belfry_Locked";

    /// <summary>Handles a solid gate: Ted bumps into it.</summary>
    private void OnCollisionEnter2D(Collision2D collision) { Touch(collision.collider); }

    /// <summary>Handles a trigger gate: Ted walks into it.</summary>
    private void OnTriggerEnter2D(Collider2D other) { Touch(other); }

    /// <summary>Opens the gate if Ted has enough path bells, otherwise shows the locked hint once.</summary>
    private void Touch(Collider2D other)
    {
        if (other.GetComponentInParent<PlayerControls>() == null) return;

        int needed = tuning != null ? tuning.bellsToOpen : 5;
        if (GameProgress.PathBellCount >= needed)
        {
            Sfx.Play(Sound.GateOpen);
            gameObject.SetActive(false);
        }
        else
        {
            StoryDirector.PlayOnce(lockedNode);
        }
    }
}
