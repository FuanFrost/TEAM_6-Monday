using UnityEngine;

/// <summary>
/// A box in the level that plays a story node the first time Ted walks into it.
/// Why: lets the level designer place hints and cutscene lines (Hint_Bark, Cop_Intro...) by dragging
/// a box, without code. StoryDirector.PlayOnce also remembers the node, so it never repeats after a respawn.
/// Where to edit: put it on an object with a Collider2D set to Is Trigger, and type the Yarn node name
/// from Assets/Dialogue/Tuesday.yarn into the field below.
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class StoryTrigger : MonoBehaviour
{
    [Tooltip("Name of the Yarn node to play, for example Hint_Bark. Must exist in Assets/Dialogue/Tuesday.yarn.")]
    [SerializeField] private string node;

    private bool used;

    /// <summary>Makes sure the collider is a trigger so Ted walks through it.</summary>
    private void Reset()
    {
        Collider2D box = GetComponent<Collider2D>();
        if (box != null) box.isTrigger = true;
    }

    /// <summary>Plays the node when the player enters, only once.</summary>
    /// <param name="other">The collider that entered the box.</param>
    private void OnTriggerEnter2D(Collider2D other)
    {
        if (used || other.GetComponentInParent<PlayerControls>() == null)
            return;

        used = true;
        StoryDirector.PlayOnce(node);
    }
}
