using System.Text;
using TMPro;
using UnityEngine;

namespace CookingGame
{
    /// <summary>
    /// Writes a <see cref="CreditsData"/> asset into one TextMeshPro text: a coloured header, each person's name with
    /// their role under it, then the third-party credits. Colours and sizes come from the asset. Rebuilds every time
    /// the panel opens so asset edits show up.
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
            if (!string.IsNullOrEmpty(data.header))
                sb.Append("<size=").Append(data.headerPercent).Append("%><color=#").Append(Hex(data.headingColor)).Append(">")
                  .Append(data.header).Append("</color></size>\n");

            foreach (var e in data.entries)
            {
                sb.Append("<size=").Append(data.namePercent).Append("%><color=#").Append(Hex(data.nameColor)).Append(">")
                  .Append(e.name).Append("</color></size>\n");
                if (!string.IsNullOrEmpty(e.role))
                    sb.Append("<size=").Append(data.rolePercent).Append("%><color=#").Append(Hex(data.roleColor)).Append(">")
                      .Append(e.role).Append("</color></size>\n");
                if (data.entrySpacingPercent > 0)
                    sb.Append("<size=").Append(data.entrySpacingPercent).Append("%>\n</size>");
            }

            if (data.assetCredits != null && data.assetCredits.Length > 0)
            {
                sb.Append("<size=100%>\n</size><size=").Append(data.namePercent).Append("%><color=#").Append(Hex(data.headingColor)).Append(">")
                  .Append(data.assetCreditsHeading).Append("</color></size>\n");
                foreach (string line in data.assetCredits)
                    sb.Append("<size=").Append(data.assetPercent).Append("%><color=#").Append(Hex(data.assetColor)).Append(">")
                      .Append(line).Append("</color></size>\n");
            }
            target.text = sb.ToString().TrimEnd('\n');
        }

        private static string Hex(Color color) => ColorUtility.ToHtmlStringRGB(color);
    }
}
