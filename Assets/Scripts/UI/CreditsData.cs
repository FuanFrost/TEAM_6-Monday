using System;
using UnityEngine;

/// <summary>
/// ScriptableObject that holds everything shown on the title screen credits: a header, the team
/// members with their roles, and optional third-party asset credits.
/// Why: so teammates can fix a name or role in the Inspector without touching scenes or code.
/// Where to edit: select the Credits asset (Assets/Settings/Credits.asset) and change the lists.
/// Default content: header "Team 6"; Yunus - Audio; Michelle - Audio; Fuan - Coding &amp; Project
/// Management; Matt - Narrative &amp; Design; Matthew - Art; El - Art.
/// </summary>
[CreateAssetMenu(fileName = "Credits", menuName = "Settings/Credits")]
public class CreditsData : ScriptableObject
{
    /// <summary>
    /// One credit line: who did it and what they did.
    /// Why: a small serializable pair keeps the list editable as plain rows in the Inspector.
    /// </summary>
    [Serializable]
    public struct Entry
    {
        [Tooltip("Person's display name, shown in bold (for example Fuan).")]
        public string name;

        [Tooltip("What this person did (for example Coding & Project Management).")]
        public string role;
    }

    /// <summary>Title line shown above the credits list.</summary>
    [Tooltip("Title shown above the credits list. Default: Team 6.")]
    public string header = "Team 6";

    /// <summary>Team members and roles, shown top to bottom in this order.</summary>
    [Tooltip("Team members, shown top to bottom. Default: Yunus - Audio; Michelle - Audio; " +
             "Fuan - Coding & Project Management; Matt - Narrative & Design; Matthew - Art; El - Art.")]
    public Entry[] entries =
    {
        new Entry { name = "Yunus", role = "Audio" },
        new Entry { name = "Michelle", role = "Audio" },
        new Entry { name = "Fuan", role = "Coding & Project Management" },
        new Entry { name = "Matt", role = "Narrative & Design" },
        new Entry { name = "Matthew", role = "Art" },
        new Entry { name = "El", role = "Art" },
    };

    /// <summary>Optional heading for contributors from the earlier version; empty keeps the original single-team layout.</summary>
    [Tooltip("Heading shown above the preserved contributors from an earlier version.")]
    public string previousTeamHeader = "";

    /// <summary>Earlier contributors retained alongside the current team. Edit names and roles in Credits.asset.</summary>
    [Tooltip("Contributors from the earlier version, preserved when the current team is added.")]
    public Entry[] previousTeamEntries = Array.Empty<Entry>();

    /// <summary>Free-text third-party credits (sprites, sounds, fonts), one per line.</summary>
    [Tooltip("Third-party asset credits (sprites, sounds, fonts), one per line, shown under the team. " +
             "Leave empty if there are none.")]
    public string[] assetCredits = Array.Empty<string>();
}
