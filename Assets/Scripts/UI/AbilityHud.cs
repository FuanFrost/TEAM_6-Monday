using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Keeps the three ability buttons in sync with the player's real state, using visuals only:
/// Bat is greyed out with no float charge, Bark is greyed out and shows a radial cooldown fill,
/// and Duck is highlighted while ducked. Both Bat and Bark are also disabled while ducked.
/// Why: players should see why an ability is unavailable without reading any text.
/// Where to edit: add to the Inventory object and assign the references below. Every reference
/// is optional; missing ones are simply skipped.
/// </summary>
public class AbilityHud : MonoBehaviour
{
    [Header("Player")]
    [Tooltip("Player movement script (CanFloat). Drag the Player object.")]
    [SerializeField] private PlayerControls player;

    [Tooltip("Bark spawner (IsReady, CooldownProgress). Drag the Player object.")]
    [SerializeField] private BarkSpawner bark;

    [Tooltip("Duck toggle (IsDucked). Drag the Player object.")]
    [SerializeField] private DuckToggle duck;

    [Header("Buttons")]
    [Tooltip("Bat (float) button; interactable only when not ducked and a float charge is left.")]
    [SerializeField] private Button batButton;

    [Tooltip("Bark button; interactable only when not ducked and the cooldown is over.")]
    [SerializeField] private Button barkButton;

    [Header("Feedback")]
    [Tooltip("Image on the Bark button with Image Type = Filled (Radial 360). Its fill goes 0 to 1 during the cooldown and is hidden when ready.")]
    [SerializeField] private Image barkCooldownFill;

    [Tooltip("Object (an outline or glow image behind the Duck button) shown only while the player is ducked.")]
    [SerializeField] private GameObject duckHighlight;

    /// <summary>Finds the player components on first use if they were not assigned.</summary>
    private void Awake()
    {
        if (player == null) player = FindFirstObjectByType<PlayerControls>();
        if (bark == null && player != null) bark = player.GetComponent<BarkSpawner>();
        if (duck == null && player != null) duck = player.GetComponent<DuckToggle>();
    }

    /// <summary>Refreshes every indicator each frame (cheap: a few property reads).</summary>
    private void LateUpdate()
    {
        bool ducked = duck != null && duck.IsDucked;

        if (batButton != null && player != null)
            batButton.interactable = !ducked && player.CanFloat;

        bool ready = bark == null || bark.IsReady;
        if (barkButton != null && bark != null)
            barkButton.interactable = !ducked && ready;

        if (barkCooldownFill != null && bark != null)
        {
            // Hide the fill when ready so it does not tint the button.
            barkCooldownFill.enabled = !ready;
            barkCooldownFill.fillAmount = bark.CooldownProgress;
        }

        if (duckHighlight != null && duckHighlight.activeSelf != ducked)
            duckHighlight.SetActive(ducked);
    }
}
