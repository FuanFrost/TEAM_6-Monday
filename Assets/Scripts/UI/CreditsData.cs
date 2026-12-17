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
        [Tooltip("Heading shown above the third-party credits.")] public string assetCreditsHeading = "Sounds and fonts";

        [Header("Look")]
        [Tooltip("Colour of the header and of the third-party heading (the accent green of the menus).")]
        public Color headingColor = new Color(0f, 1f, 0.698f, 1f);
        [Tooltip("Colour of each person's name.")]
        public Color nameColor = Color.white;
        [Tooltip("Colour of the role under each name.")]
        public Color roleColor = new Color(0.85f, 0.78f, 0.66f, 1f);
        [Tooltip("Colour of the third-party lines.")]
        public Color assetColor = new Color(0.8f, 0.8f, 0.8f, 1f);
        [Tooltip("Size of the header, as a percentage of the text size.")]
        [Range(100, 250)] public int headerPercent = 150;
        [Tooltip("Size of each name, as a percentage of the text size.")]
        [Range(80, 200)] public int namePercent = 120;
        [Tooltip("Size of each role, as a percentage of the text size.")]
        [Range(50, 120)] public int rolePercent = 85;
        [Tooltip("Size of the third-party lines, as a percentage of the text size.")]
        [Range(40, 120)] public int assetPercent = 70;
        [Tooltip("Extra space after each person, as a percentage of the text size.")]
        [Range(0, 100)] public int entrySpacingPercent = 30;

        [Header("Scrolling")]
        [Tooltip("How fast the list scrolls, in pixels per second.")]
        [Min(0f)] public float scrollSpeed = 45f;
        [Tooltip("Seconds to wait at the top before scrolling starts.")]
        [Min(0f)] public float scrollStartWait = 2f;
        [Tooltip("Seconds to wait at the bottom before going back to the top.")]
        [Min(0f)] public float scrollEndWait = 3f;
        [Tooltip("Seconds the scrolling pauses after the mouse wheel is used.")]
        [Min(0f)] public float scrollUserWait = 3f;
    }
}
