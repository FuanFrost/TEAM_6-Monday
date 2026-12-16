using System.Text;
using TMPro;
using UnityEngine;

/// <summary>
/// Fills one TextMeshPro text with the credits from a <see cref="CreditsData"/> asset.
/// Why: replaces the hand-made credit rows on the title screen with a single text driven by data.
/// Where to edit: add this to the credits text object, assign the Credits asset and the text;
/// change names or roles in the asset, not here.
/// </summary>
public class CreditsList : MonoBehaviour
{
    [Tooltip("Credits asset to read (Assets/Settings/Credits.asset).")]
    [SerializeField] private CreditsData data;

    [Tooltip("Text that receives the credits. Rich text must be on (the default in TMP).")]
    [SerializeField] private TMP_Text target;

    /// <summary>Rebuilds the text every time the credits are shown, so asset edits appear.</summary>
    private void OnEnable() => Refresh();

    /// <summary>
    /// Writes the header, one "Name - Role" line per entry (name in bold), then the asset credits.
    /// Why: public so a button or menu can force a rebuild after the data changed.
    /// </summary>
    public void Refresh()
    {
        if (data == null || target == null)
            return;

        var sb = new StringBuilder();

        if (!string.IsNullOrEmpty(data.header))
            sb.Append("<b>").Append(data.header).Append("</b>\n");

        if (data.entries != null)
        {
            foreach (var e in data.entries)
                sb.Append("<b>").Append(e.name).Append("</b> - ").Append(e.role).Append('\n');
        }

        // Keep the original game's contributors visible when a new team extends the project.
        if (data.previousTeamEntries != null && data.previousTeamEntries.Length > 0)
        {
            sb.Append('\n');
            if (!string.IsNullOrEmpty(data.previousTeamHeader))
                sb.Append("<b>").Append(data.previousTeamHeader).Append("</b>\n");
            foreach (var e in data.previousTeamEntries)
                sb.Append("<b>").Append(e.name).Append("</b> - ").Append(e.role).Append('\n');
        }

        if (data.assetCredits != null && data.assetCredits.Length > 0)
        {
            sb.Append('\n');
            foreach (var line in data.assetCredits)
                sb.Append(line).Append('\n');
        }

        target.text = sb.ToString().TrimEnd('\n');
    }
}
