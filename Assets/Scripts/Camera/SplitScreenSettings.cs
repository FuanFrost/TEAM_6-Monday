using UnityEngine;

/// <summary>
/// Tuning for the shared camera and the angled split screen. The camera zooms out as far as
/// it can while the players move apart; only then does the screen split, and each half then
/// zooms back in gradually. Shared by every scene that uses SplitScreenCameraController.
/// </summary>
[CreateAssetMenu(menuName = "Zero IQ/Split Screen Settings", fileName = "SplitScreenSettings")]
public class SplitScreenSettings : ScriptableObject
{
    [Header("Zoom before splitting")]
    [Tooltip("How far the shared camera can pull back, as a multiple of its normal distance. The screen splits once this is not enough.")]
    [Min(1f)] public float maxZoomOut = 2f;

    [Tooltip("Never let a player get further than this fraction of the half screen.")]
    [Range(0.3f, 0.95f)] public float maxScreenFraction = 0.8f;

    [Tooltip("Seconds the camera takes to follow while zooming out (smaller is faster).")]
    [Min(0.01f)] public float zoomOutSmoothTime = 0.25f;

    [Tooltip("Seconds the halves take to zoom back in after the split (bigger is slower).")]
    [Min(0.01f)] public float zoomInSmoothTime = 0.9f;

    [Tooltip("The screen merges again when the players are this much closer than the split distance.")]
    [Min(0f)] public float mergeHysteresis = 1.5f;

    [Header("Questions")]
    [Tooltip("While a question is open the screen splits, with the panel on the answering player's half.")]
    public bool splitOnQuestion = true;

    [Tooltip("Seconds the halves take to separate when a question opens (smaller is faster).")]
    [Min(0.01f)] public float questionSplitSmoothTime = 0.45f;

    [Tooltip("Seconds the halves take to come back together after the question (smaller is faster).")]
    [Min(0.01f)] public float questionMergeSmoothTime = 0.75f;

    [Header("Ledges (split screen only)")]
    [Tooltip("Zoom a half out as its player gets close to a ledge, so the drop is easier to see.")]
    public bool ledgeZoomEnabled = true;

    [Tooltip("Camera distance multiplier when the player is right at a ledge or in the air with nothing below.")]
    [Min(1f)] public float ledgeZoomOut = 1.5f;

    [Tooltip("How far from a ledge (world units) the zoom out starts.")]
    [Min(0.5f)] public float ledgeProbeDistance = 3f;

    [Tooltip("Ground further below the player than this counts as no ground.")]
    [Min(1f)] public float ledgeDropDepth = 4f;

    [Tooltip("Seconds the halves take to zoom out or back (smaller is faster).")]
    [Min(0.01f)] public float ledgeZoomSmoothTime = 0.35f;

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
