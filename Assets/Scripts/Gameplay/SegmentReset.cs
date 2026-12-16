using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Remembers how one level segment looked at the start and puts it back when Ted respawns inside it.
///
/// Why: Ted's bark destroys blocks and enemies get defeated; without a reset a death would leave the
/// puzzle broken and the segment unwinnable. Every checkpoint points at the SegmentReset of the
/// segment it starts, and PlayerRespawn calls <see cref="ResetSegment"/> after moving Ted.
/// Where to edit: put this on the segment root object in MainGame.unity (for example "S2 Combine") and
/// drag it into the Segment field of that segment's Checkpoint. Nothing else to configure.
/// What it restores: every child tagged "Block" or holding a Rigidbody2D (position, rotation, body type,
/// velocity, active state), plus every <see cref="IResettable"/> under it.
/// </summary>
public class SegmentReset : MonoBehaviour
{
    /// <summary>Saved starting state of one child object.</summary>
    private struct Snapshot
    {
        public Transform transform;
        public Rigidbody2D body;          // null when the object has no Rigidbody2D
        public Vector3 position;
        public Quaternion rotation;
        public RigidbodyType2D bodyType;
        public bool wasActive;
    }

    /// <summary>Tag whose objects are snapshotted (the barkable blocks). Matches the tag in TagManager.</summary>
    private const string BlockTag = "Block";

    private readonly List<Snapshot> snapshots = new List<Snapshot>();

    /// <summary>
    /// Takes the snapshot once, before anything can move or break. Runs at scene load, so objects that
    /// start inactive are recorded as inactive.
    /// </summary>
    private void Awake()
    {
        foreach (Transform child in GetComponentsInChildren<Transform>(true))
        {
            if (child == transform) continue;

            Rigidbody2D body = child.GetComponent<Rigidbody2D>();
            if (body == null && !child.CompareTag(BlockTag)) continue;

            snapshots.Add(new Snapshot
            {
                transform = child,
                body = body,
                position = child.position,
                rotation = child.rotation,
                bodyType = body != null ? body.bodyType : RigidbodyType2D.Static,
                wasActive = child.gameObject.activeSelf
            });
        }
    }

    /// <summary>
    /// Restores every snapshotted object and then asks every <see cref="IResettable"/> to reset itself.
    /// Called by PlayerRespawn after Ted is placed at the checkpoint.
    /// </summary>
    public void ResetSegment()
    {
        foreach (Snapshot s in snapshots)
        {
            if (s.transform == null) continue; // destroyed by something else; nothing to restore

            // Activate first so the Rigidbody2D accepts the new pose.
            s.transform.gameObject.SetActive(s.wasActive);
            s.transform.SetPositionAndRotation(s.position, s.rotation);

            if (s.body != null)
            {
                s.body.bodyType = s.bodyType;
                s.body.position = s.position;
                s.body.rotation = s.rotation.eulerAngles.z;
                s.body.linearVelocity = Vector2.zero;
                s.body.angularVelocity = 0f;
            }
        }

        foreach (IResettable resettable in GetComponentsInChildren<IResettable>(true))
            resettable.ResetState();
    }
}
