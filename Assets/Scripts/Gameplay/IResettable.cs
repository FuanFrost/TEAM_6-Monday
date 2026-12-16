/// <summary>
/// Implemented by any scene object that must go back to its starting state when Ted respawns
/// (a sinking sink, an enemy, a battery...).
///
/// Why: when Ted dies the level segment he was in is restored, so the player never finds a
/// half-destroyed puzzle. SegmentReset calls <see cref="ResetState"/> on every implementer found under it.
/// Where to use: add the interface to a MonoBehaviour that lives under a segment root (the object with SegmentReset).
/// </summary>
public interface IResettable
{
    /// <summary>
    /// Puts this object back to the state it had when the level started (position, health, visibility, timers).
    /// Called by SegmentReset.ResetSegment() right after Ted respawns at a checkpoint.
    /// </summary>
    void ResetState();
}
