using UnityEngine;

/// <summary>
/// Animates the tree bark without rotating its artwork with the sideways physics capsule.
/// Set the Visual child and AppearanceSettings on Assets/Prefabs/Bark.prefab; BarkTimer retains its fuse tint.
/// </summary>
public class BarkAppearance : MonoBehaviour
{
    [Tooltip("Shared bark frames and animation speed.")]
    [SerializeField] private AppearanceSettings settings;
    [Tooltip("Renderer on the prefab's Visual child. The physics root keeps its original rotation.")]
    [SerializeField] private SpriteRenderer visual;
    private float elapsed;

    private void LateUpdate()
    {
        if (settings == null || visual == null || settings.bark == null || settings.bark.Length == 0) return;
        elapsed += Time.deltaTime;
        Sprite frame = settings.bark[Mathf.FloorToInt(elapsed * settings.framesPerSecond) % settings.bark.Length];
        if (frame != null) visual.sprite = frame;
        visual.transform.rotation = Quaternion.identity;
    }
}
