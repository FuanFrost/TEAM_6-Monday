using UnityEngine;

/// <summary>
/// Level-wide tuning knobs for the new world pieces: sinking sinks, bat batteries, bells and the belfry gate.
///
/// Why a ScriptableObject: designers can make the level harder or easier in the Inspector without
/// touching prefabs or code.
/// Where to edit: Assets/Settings/Gameplay/LevelTuning.asset (Create > Gameplay > Level Tuning).
/// Read by SinkingSink, BatBattery, BelfryGate and BellCounter.
/// </summary>
[CreateAssetMenu(fileName = "LevelTuning", menuName = "Gameplay/Level Tuning")]
public class LevelTuning : ScriptableObject
{
    [Header("Sinking sinks")]
    [Tooltip("Units per second a sink drops while Ted stands on it.")]
    [Min(0f)] public float sinkSpeed = 3.5f;

    [Tooltip("Seconds between Ted landing on a sink and it starting to drop (a small grace so a quick hop is safe).")]
    [Min(0f)] public float sinkDelay = 0.15f;

    [Tooltip("How far (units) a sink can drop below its start position before it stops.")]
    [Min(0f)] public float sinkDepth = 10f;

    [Tooltip("Units per second a sink rises back to its start position once nobody stands on it.")]
    [Min(0f)] public float sinkReturnSpeed = 2f;

    [Header("Bat batteries")]
    [Tooltip("Seconds a bat battery stays hidden after Ted grabs it before it comes back.")]
    [Min(0f)] public float batteryRespawn = 2.5f;

    [Header("Bells")]
    [Tooltip("Path bells Ted must have to open the belfry gate.")]
    [Min(0)] public int bellsToOpen = 5;

    [Tooltip("Total bells in the level (path + bonus). Shown as the denominator in the HUD counter and the win panel.")]
    [Min(1)] public int totalBells = 11;
}
