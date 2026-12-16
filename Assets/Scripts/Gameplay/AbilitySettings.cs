using UnityEngine;

/// <summary>
/// Tuning knobs for Ted's three abilities (Bat float, Bark, Duck) and for how he comes back after a hit.
///
/// Why a ScriptableObject: the team can balance difficulty in the Inspector without touching code or
/// prefabs, and an "easy mode" is just another asset (for example hitPoints 3).
/// Where to edit: Assets/Settings/Gameplay/AbilitySettings.asset (Create > Gameplay > Ability Settings).
/// Read by PlayerControls (float), BarkSpawner (bark) and PlayerRespawn (hit points and respawn).
/// </summary>
[CreateAssetMenu(fileName = "AbilitySettings", menuName = "Gameplay/Ability Settings")]
public class AbilitySettings : ScriptableObject
{
    [Header("Bat float")]
    [Tooltip("How many floats Ted can start before he must touch the ground (or a Bat Battery) again. 1 = one float per landing.")]
    [Min(0)] public int floatCharges = 1;

    [Tooltip("Horizontal speed multiplier while floating. 1 = full speed, lower = heavier, harder to cross gaps sideways.")]
    [Range(0.1f, 1.5f)] public float floatMoveMultiplier = 0.6f;

    [Header("Bark")]
    [Tooltip("Seconds before Ted can bark again after a bark. Drives the radial fill on the Bark button.")]
    [Min(0f)] public float barkCooldown = 1.2f;

    [Header("Health and respawn")]
    [Tooltip("Hits Ted can take before respawning at the checkpoint. 1 = every hit sends him back; use 3 for an easy mode.")]
    [Min(1)] public int hitPoints = 1;

    [Tooltip("Seconds Ted stays hidden after dying before he reappears at the checkpoint (real time).")]
    [Min(0f)] public float respawnDelay = 0.6f;

    [Tooltip("Seconds Ted cannot be hurt after reappearing, so he is never hit again before he can move.")]
    [Min(0f)] public float respawnInvulnerability = 1f;
}
