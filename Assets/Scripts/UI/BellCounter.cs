using TMPro;
using UnityEngine;

/// <summary>
/// HUD counter: a bell icon next to "n/11". Updates whenever Ted picks up a bell.
///
/// Why: progress towards the belfry gate must be visible at a glance (icon plus number, no text panels).
/// Where to edit: BellCounter HUD prefab, top right of the Canvas in MainGame.unity. The bell icon is a
/// normal Image child; this script only fills the number text.
/// </summary>
public class BellCounter : MonoBehaviour
{
    [Tooltip("The TextMeshPro text that shows the count, for example '3/11'.")]
    [SerializeField] private TMP_Text countText;

    [Tooltip("Optional. Provides the total number of bells. Empty = use Fallback Total.")]
    [SerializeField] private LevelTuning tuning;

    [Tooltip("Total used when no Level Tuning is assigned.")]
    [SerializeField] private int fallbackTotal = 11;

    private void OnEnable()
    {
        GameProgress.BellsChanged += Refresh;
        Refresh();
    }

    private void OnDisable()
    {
        GameProgress.BellsChanged -= Refresh;
    }

    /// <summary>Rewrites the text from GameProgress (path + bonus bells collected so far).</summary>
    private void Refresh()
    {
        if (countText == null) return;
        int total = tuning != null ? tuning.totalBells : fallbackTotal;
        countText.text = GameProgress.TotalBellCount + "/" + total;
    }
}
