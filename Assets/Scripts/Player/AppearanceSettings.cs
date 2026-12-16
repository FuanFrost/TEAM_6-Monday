using UnityEngine;

/// <summary>
/// Holds Ted's state animations and the bark frames so the artwork can be changed without editing code.
/// Edit Assets/Settings/Gameplay/AppearanceSettings.asset; the frames share a canvas with feet at its bottom.
/// </summary>
[CreateAssetMenu(menuName = "Gameplay/Appearance Settings")]
public class AppearanceSettings : ScriptableObject
{
    [Tooltip("Standing Ted animation, in playback order.")]
    public Sprite[] idle;
    [Tooltip("Walking Ted animation, in playback order.")]
    public Sprite[] walk;
    [Tooltip("Ted holding the bat while his float is active.")]
    public Sprite[] bat;
    [Tooltip("Ducked Ted at rest. The empty upper half keeps the feet aligned with the standing frames.")]
    public Sprite[] duckIdle;
    [Tooltip("Ducked Ted while moving.")]
    public Sprite[] duckWalk;
    [Tooltip("Tree bark animation used by Assets/Prefabs/Bark.prefab.")]
    public Sprite[] bark;
    [Tooltip("Animation frames per game second; pausing also pauses the animation.")]
    [Min(1f)] public float framesPerSecond = 6f;
    [Tooltip("Horizontal speed required to select walking frames.")]
    [Min(0f)] public float walkThreshold = 0.1f;
}
