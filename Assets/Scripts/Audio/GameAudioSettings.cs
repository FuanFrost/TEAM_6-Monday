using System;
using Ami.BroAudio;
using UnityEngine;

namespace CookingGame
{
    /// <summary>
    /// The player's volume and screen options, saved in PlayerPrefs so they survive a restart.
    /// Idea ported from TimeBound's GameAudioSettings and the Tuesday project's GameSettings; the sound
    /// itself is applied through BroAudio buses (master, music, and one slider for every effect type).
    /// Static on purpose: any menu can read or change a value without a scene reference.
    /// </summary>
    public static class GameAudioSettings
    {
        private const string MasterKey = "HeartyHarvey.MasterVolume";
        private const string MusicKey = "HeartyHarvey.MusicVolume";
        private const string SfxKey = "HeartyHarvey.SfxVolume";
        private const string FullscreenKey = "HeartyHarvey.Fullscreen";
        private const string WidthKey = "HeartyHarvey.Width";
        private const string HeightKey = "HeartyHarvey.Height";

        /// <summary>Raised after any option changes.</summary>
        public static event Action Changed;

        public static float Master { get => PlayerPrefs.GetFloat(MasterKey, 1f); set { PlayerPrefs.SetFloat(MasterKey, Mathf.Clamp01(value)); ApplyAudio(); } }
        public static float Music { get => PlayerPrefs.GetFloat(MusicKey, 0.8f); set { PlayerPrefs.SetFloat(MusicKey, Mathf.Clamp01(value)); ApplyAudio(); } }
        public static float Sfx { get => PlayerPrefs.GetFloat(SfxKey, 1f); set { PlayerPrefs.SetFloat(SfxKey, Mathf.Clamp01(value)); ApplyAudio(); } }

        /// <summary>True for full screen (the default), false for a window.</summary>
        public static bool Fullscreen
        {
            get => PlayerPrefs.GetInt(FullscreenKey, 1) == 1;
            set { PlayerPrefs.SetInt(FullscreenKey, value ? 1 : 0); ApplyScreen(); }
        }

        /// <summary>Saved window size; zero means "keep the current one".</summary>
        public static Vector2Int Resolution
        {
            get => new Vector2Int(PlayerPrefs.GetInt(WidthKey, 0), PlayerPrefs.GetInt(HeightKey, 0));
            set { PlayerPrefs.SetInt(WidthKey, value.x); PlayerPrefs.SetInt(HeightKey, value.y); ApplyScreen(); }
        }

        /// <summary>Pushes the saved volumes into BroAudio.</summary>
        public static void ApplyAudio()
        {
            BroAudio.SetVolume(Master);
            BroAudio.SetVolume(BroAudioType.Music, Music);
            BroAudio.SetVolume(BroAudioType.SFX | BroAudioType.UI | BroAudioType.Ambience | BroAudioType.VoiceOver, Sfx);
            PlayerPrefs.Save();
            Changed?.Invoke();
        }

        /// <summary>Applies the saved screen mode and size. Only visible in a build, not in the editor Game view.</summary>
        public static void ApplyScreen()
        {
            Vector2Int size = Resolution;
            FullScreenMode mode = Fullscreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed;
            if (size.x > 0 && size.y > 0) Screen.SetResolution(size.x, size.y, mode);
            else Screen.fullScreenMode = mode;
            PlayerPrefs.Save();
            Changed?.Invoke();
        }

        // Apply what was saved last time as soon as the first scene is up (BroAudio is ready by then).
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void ApplySaved()
        {
            ApplyAudio();
            if (PlayerPrefs.HasKey(FullscreenKey) || PlayerPrefs.HasKey(WidthKey)) ApplyScreen();
        }
    }
}
