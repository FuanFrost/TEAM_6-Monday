using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Fills the end (win) panel with the run statistics: one bell icon per bell (lit when collected),
/// the number of deaths and the time the run took.
///
/// Why: the player should see how well the run went at a glance, using icons first and numbers second.
/// Everything is read from GameProgress when the panel is enabled, so the panel only has to be
/// activated (the WinZone does that) and nothing needs to be called by hand.
/// Where to edit: the End Panel in MainGame.unity. Put this script on the End Panel, drag the bell
/// icons (Image) into Bell Icons in order, and the two TMP texts into Deaths Text and Time Text.
/// The number of bells comes from Assets/Settings/Gameplay/LevelTuning.asset (optional reference).
/// </summary>
public class WinStats : MonoBehaviour
{
    [Tooltip("One Image per bell, in order. The first icons light up for collected bells (path bells first, then bonus bells). Extra icons beyond the total stay unlit.")]
    [SerializeField] private Image[] bellIcons;

    [Tooltip("Optional. Provides the total number of bells. Empty = use Fallback Total.")]
    [SerializeField] private LevelTuning tuning;

    [Tooltip("Total number of bell icons shown when no Level Tuning is assigned.")]
    [SerializeField] private int fallbackTotal = 11;

    [Tooltip("Optional. Text that shows the death count, for example '3'. Empty = not shown.")]
    [SerializeField] private TMP_Text deathsText;

    [Tooltip("Optional. Text that shows the run time as mm:ss. Empty = not shown.")]
    [SerializeField] private TMP_Text timeText;

    [Tooltip("Tint of a bell icon that was collected.")]
    [SerializeField] private Color collectedColor = Color.white;

    [Tooltip("Tint of a bell icon that was missed (dark and see-through so it reads as empty).")]
    [SerializeField] private Color missedColor = new Color(0.15f, 0.15f, 0.15f, 0.5f);

    private void OnEnable()
    {
        Refresh();
    }

    /// <summary>
    /// Rewrites the bell icons, death count and time from GameProgress. Called automatically when
    /// the panel is enabled; public so it can also be called from a button or an event if needed.
    /// </summary>
    public void Refresh()
    {
        int total = tuning != null ? tuning.totalBells : fallbackTotal;
        int collected = GameProgress.TotalBellCount;

        if (bellIcons != null)
        {
            for (int i = 0; i < bellIcons.Length; i++)
            {
                Image icon = bellIcons[i];
                if (icon == null) continue;

                // Icons past the total (spare slots) stay unlit.
                bool lit = i < total && i < collected;
                icon.color = lit ? collectedColor : missedColor;
            }
        }

        if (deathsText != null)
            deathsText.text = GameProgress.Deaths.ToString();

        if (timeText != null)
        {
            int seconds = Mathf.FloorToInt(GameProgress.ElapsedSeconds);
            timeText.text = (seconds / 60).ToString("00") + ":" + (seconds % 60).ToString("00");
        }
    }
}
