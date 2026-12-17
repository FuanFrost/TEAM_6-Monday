using System;
using UnityEngine;

namespace CookingGame
{
    /// <summary>
    /// Everything shown on the credits panel: a header, the team with roles, and third-party credits
    /// (sounds, fonts). Edit names and roles in the Credits asset, not in the scene. Ported from the Tuesday project.
    /// </summary>
    [CreateAssetMenu(fileName = "Credits", menuName = "CookingGame/Credits")]
    public sealed class CreditsData : ScriptableObject
    {
        /// <summary>One credit line: who did it and what they did.</summary>
        [Serializable]
        public struct Entry
        {
            [Tooltip("Display name, shown in bold.")] public string name;
            [Tooltip("What this person did.")] public string role;
        }

        [Tooltip("Title shown above the list.")] public string header = "Team 6";
        [Tooltip("Team members, top to bottom.")] public Entry[] entries = Array.Empty<Entry>();
        [Tooltip("Third-party credits, one per line (the licences require these).")] public string[] assetCredits = Array.Empty<string>();
    }
}
