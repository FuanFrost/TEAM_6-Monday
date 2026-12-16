using UnityEngine;

/// <summary>
/// Tuning for the angled split screen: when it starts, how fast the cameras follow
/// and how the divider looks. Shared by every scene that uses SplitScreenCameraController.
/// </summary>
[CreateAssetMenu(menuName = "Zero IQ/Split Screen Settings", fileName = "SplitScreenSettings")]
public class SplitScreenSettings : ScriptableObject
{
    [Header("When to split")]
    [Tooltip("Distance between the players (world units) at which the screen splits.")]
    [Min(1f)] public float splitDistance = 16f;

    [Tooltip("The screen merges again when the players are this much closer than the split distance.")]
    [Min(0f)] public float mergeHysteresis = 1.5f;

    [Tooltip("Never let a player get further than this fraction of the half screen before splitting.")]
    [Range(0.3f, 0.95f)] public float maxScreenFraction = 0.8f;

    [Header("Camera")]
    [Min(0f)] public float followSmoothTime = 0.15f;
    public float verticalOffset = 1f;

    [Header("Divider")]
    [Tooltip("Seconds the divider takes to fade in or out (real time).")]
    [Min(0f)] public float blendDuration = 0.25f;
    [Min(0f)] public float dividerWidthPixels = 6f;
    public Color dividerColor = Color.white;

    [Header("Quality")]
    [Tooltip("Scale of the Player 2 render texture. Lower it if the split costs too much.")]
    [Range(0.5f, 1f)] public float renderTextureScale = 1f;
}
