using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The player's options (volumes, resolution, frame limit). They are saved with PlayerPrefs,
/// so they are still there the next time the game opens.
/// Why static: any script can read a value (GameSettings.SfxVolume) without a scene reference.
/// Edit the defaults in the getters below; the sliders live in Assets/Prefabs/UI/SettingsMenu.prefab.
/// </summary>
public static class GameSettings
{
    /// <summary>Frame limits the slider can pick. 0 means no limit.</summary>
    public static readonly int[] FrameLimits = { 30, 60, 120, 144, 240, 0 };

    /// <summary>
    /// Raised by every setter below. Listeners (for example the AudioManager, which keeps the
    /// music volume in step with the slider) subscribe once instead of polling each frame.
    /// </summary>
    public static event Action Changed;

    /// <summary>Overall volume, 0..1 (default 1). Applied to the AudioListener, so it scales every sound.</summary>
    public static float MasterVolume
    {
        get => PlayerPrefs.GetFloat("masterVolume", 1f);
        set
        {
            PlayerPrefs.SetFloat("masterVolume", value);
            AudioListener.volume = value;   // Affects every sound in the game.
            Changed?.Invoke();
        }
    }

    /// <summary>Sound-effects volume, 0..1 (default 1). Read by Sfx and AudioManager when they play a clip.</summary>
    public static float SfxVolume
    {
        get => PlayerPrefs.GetFloat("sfxVolume", 1f);
        set
        {
            PlayerPrefs.SetFloat("sfxVolume", value);
            Changed?.Invoke();
        }
    }

    /// <summary>Music volume, 0..1 (default 0.7). AudioManager multiplies it with its base music level.</summary>
    public static float MusicVolume
    {
        get => PlayerPrefs.GetFloat("musicVolume", 0.7f);
        set
        {
            PlayerPrefs.SetFloat("musicVolume", value);
            Changed?.Invoke();
        }
    }

    /// <summary>Target frames per second (default 60); 0 means no limit. VSync is switched off so the limit works.</summary>
    public static int FrameLimit
    {
        get => PlayerPrefs.GetInt("frameLimit", 60);
        set
        {
            PlayerPrefs.SetInt("frameLimit", value);
            QualitySettings.vSyncCount = 0;  // VSync would ignore the limit.
            Application.targetFrameRate = value > 0 ? value : -1;
            Changed?.Invoke();
        }
    }

    /// <summary>Screen sizes this monitor supports, smallest first, without repeats.</summary>
    public static List<Vector2Int> Resolutions()
    {
        var sizes = new List<Vector2Int>();
        foreach (Resolution r in Screen.resolutions)
        {
            var size = new Vector2Int(r.width, r.height);
            if (!sizes.Contains(size))
                sizes.Add(size);
        }

        if (sizes.Count == 0)
            sizes.Add(new Vector2Int(Screen.width, Screen.height));

        return sizes;
    }

    /// <summary>Saves and applies a screen size. Only has a visible effect in a build, not in the editor.</summary>
    public static void SetResolution(Vector2Int size)
    {
        PlayerPrefs.SetInt("width", size.x);
        PlayerPrefs.SetInt("height", size.y);
        Screen.SetResolution(size.x, size.y, Screen.fullScreenMode);
        Changed?.Invoke();
    }

    // Apply what was saved last time, before the first scene appears.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Apply()
    {
        MasterVolume = MasterVolume;
        FrameLimit = FrameLimit;

        if (PlayerPrefs.HasKey("width"))
            Screen.SetResolution(PlayerPrefs.GetInt("width"), PlayerPrefs.GetInt("height"), Screen.fullScreenMode);
    }
}
