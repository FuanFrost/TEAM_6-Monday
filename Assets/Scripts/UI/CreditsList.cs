using System.Text;
using TMPro;
using UnityEngine;

namespace CookingGame
{
    /// <summary>
    /// Writes a <see cref="CreditsData"/> asset into one TextMeshPro text (header, "Name - Role" lines,
    /// then third-party credits). Rebuilds every time the panel opens so asset edits show up.
    /// </summary>
    public sealed class CreditsList : MonoBehaviour
    {
        public CreditsData data;
        public TMP_Text target;

        private void OnEnable() => Refresh();

        /// <summary>Rebuilds the credits text.</summary>
        public void Refresh()
        {
            if (data == null || target == null) return;
            var sb = new StringBuilder();
            if (!string.IsNullOrEmpty(data.header)) sb.Append("<b>").Append(data.header).Append("</b>\n");
            foreach (var e in data.entries) sb.Append("<b>").Append(e.name).Append("</b> - ").Append(e.role).Append('\n');
            if (data.assetCredits != null && data.assetCredits.Length > 0)
            {
                sb.Append("\n<b>Sounds and fonts</b>\n");
                foreach (string line in data.assetCredits) sb.Append(line).Append('\n');
            }
            target.text = sb.ToString().TrimEnd('\n');
        }
    }
}
