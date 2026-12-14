using System.Collections;
using Fungus;
using UnityEngine;
using Yarn.Unity;

/// <summary>
/// Lets a .yarn file run a Fungus block:   &lt;&lt;fungus BlockName&gt;&gt;
/// The conversation waits until the block finishes. Good for camera moves, sounds or animations
/// that are easier to set up in a Flowchart.
/// </summary>
public static class YarnFungusCommands
{
    [YarnCommand("fungus")]
    public static IEnumerator RunBlock(string blockName)
    {
        // Looks for the block in every Flowchart of the loaded scenes.
        foreach (Flowchart flowchart in Object.FindObjectsByType<Flowchart>(FindObjectsSortMode.None))
        {
            Block block = flowchart.FindBlock(blockName);
            if (block == null)
                continue;

            flowchart.ExecuteBlock(block);
            while (block != null && block.IsExecuting())
                yield return null;
            yield break;
        }

        Debug.LogWarning($"<<fungus {blockName}>>: no Flowchart in the scene has a block with that name.");
    }
}
