using UnityEngine;

namespace CookingGame
{
    /// <summary>
    /// Tuning and art for the Settings panel. The player's own choices (volumes, screen, keyboard mode) are stored by
    /// <see cref="GameAudioSettings"/> and <see cref="ControlSettings"/>; this asset only holds defaults, limits and icons.
    /// Every icon is optional: an empty icon slot is simply hidden and the text label stays.
    /// </summary>
    [CreateAssetMenu(menuName = "Cooking Game/Settings Menu Settings", fileName = "SettingsMenuSettings")]
    public sealed class SettingsMenuSettings : ScriptableObject
    {
        [Header("Screen")]
        [Tooltip("Screen sizes narrower than this are not offered.")]
        [Min(320)] public int minWindowWidth = 800;

        [Header("Sliders")]
        [Tooltip("Below this value a volume counts as muted (the mute icon is shown when one is assigned).")]
        [Range(0f, 0.1f)] public float muteThreshold = 0.001f;

        [Header("Tab look")]
        public Color selectedTabColor = Color.white;
        public Color dimTabColor = new Color(0.6f, 0.6f, 0.6f, 1f);
        [Range(0f, 1f)] public float lockedAlpha = 0.5f;

        [Header("Tab icons (optional)")]
        public Sprite soundTabIcon;
        public Sprite screenTabIcon;
        public Sprite controlsTabIcon;

        [Header("Row icons (optional)")]
        public Sprite masterIcon;
        public Sprite mutedIcon;
        public Sprite musicIcon;
        public Sprite effectsIcon;
        public Sprite fullscreenIcon;
        public Sprite windowedIcon;
        public Sprite resolutionIcon;
        public Sprite keyboardModeIcon;
        public Sprite lockIcon;
    }
}
