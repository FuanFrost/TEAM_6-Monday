using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Run statistics for one playthrough: which bells were collected, how many times Ted died, how long
/// the run took and which story nodes were already shown.
///
/// Why a static class: bells, deaths and story flags are needed by many unrelated scripts (the bell
/// counter HUD, the belfry gate, the respawn, the win panel, the story director) and nothing has to
/// be placed in a scene. Call Reset() when MainGame starts a new run (StoryDirector does this).
/// Where to edit: nothing to configure here; the number of bells needed to open the gate is in
/// Assets/Settings/Gameplay/LevelTuning.asset.
/// </summary>
public static class GameProgress
{
    private static readonly HashSet<string> pathBells = new HashSet<string>();
    private static readonly HashSet<string> bonusBells = new HashSet<string>();
    private static readonly HashSet<string> seenNodes = new HashSet<string>();
    private static float startTime;

    /// <summary>Raised whenever a bell is collected or the run is reset. The bell counter HUD listens to this.</summary>
    public static event Action BellsChanged;

    /// <summary>How many times Ted has died in this run. Shown on the win panel.</summary>
    public static int Deaths { get; private set; }

    /// <summary>Path bells collected (the ones needed to open the belfry gate).</summary>
    public static int PathBellCount => pathBells.Count;

    /// <summary>Bonus bells collected (optional bells off the main path).</summary>
    public static int BonusBellCount => bonusBells.Count;

    /// <summary>All bells collected, path and bonus.</summary>
    public static int TotalBellCount => pathBells.Count + bonusBells.Count;

    /// <summary>Real seconds since Reset(). Real time, so pauses and dialogue still count as playing time.</summary>
    public static float ElapsedSeconds => Mathf.Max(0f, Time.realtimeSinceStartup - startTime);

    /// <summary>
    /// Records a bell as collected. Collecting the same id twice does nothing, so a bell that is
    /// restored by a respawn cannot be counted twice.
    /// </summary>
    /// <param name="id">Unique id of the bell (the bell object's name).</param>
    /// <param name="isBonus">True for a bonus bell, false for a path bell.</param>
    /// <returns>True when the bell was new.</returns>
    public static bool CollectBell(string id, bool isBonus)
    {
        bool added = (isBonus ? bonusBells : pathBells).Add(id);
        if (added) BellsChanged?.Invoke();
        return added;
    }

    /// <summary>True if this bell id was already collected (path or bonus).</summary>
    /// <param name="id">Unique id of the bell.</param>
    public static bool HasBell(string id) => pathBells.Contains(id) || bonusBells.Contains(id);

    /// <summary>Adds one death to the counter. Called by PlayerRespawn.</summary>
    public static void AddDeath() => Deaths++;

    /// <summary>Marks a story node as shown so StoryDirector.PlayOnce does not repeat it.</summary>
    /// <param name="node">Yarn node name.</param>
    /// <returns>True when the node had not been seen before.</returns>
    public static bool MarkNodeSeen(string node) => seenNodes.Add(node);

    /// <summary>True if the story node was already shown in this run.</summary>
    /// <param name="node">Yarn node name.</param>
    public static bool HasSeenNode(string node) => seenNodes.Contains(node);

    /// <summary>Starts a fresh run: clears bells, deaths and seen story nodes and restarts the clock.</summary>
    public static void Reset()
    {
        pathBells.Clear();
        bonusBells.Clear();
        seenNodes.Clear();
        Deaths = 0;
        startTime = Time.realtimeSinceStartup;
        BellsChanged?.Invoke();
    }
}
