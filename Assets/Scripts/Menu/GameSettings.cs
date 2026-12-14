using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The player's options (volume, resolution, frame limit). They are saved with PlayerPrefs,
/// so they are still there the next time the game opens.
/// </summary>
public static class GameSettings
{
    /// <summary>Frame limits the slider can pick. 0 means no limit.</summary>
    public static readonly int[] FrameLimits = { 30, 60, 120, 144, 240, 0 };

    public static float MasterVolume
    {
        get => PlayerPrefs.GetFloat("masterVolume", 1f);
        set
        {
            PlayerPrefs.SetFloat("masterVolume", value);
            AudioListener.volume = value;   // Affects every sound in the game.
        }
    }

    public static float SfxVolume
    {
        get => PlayerPrefs.GetFloat("sfxVolume", 1f);
        set => PlayerPrefs.SetFloat("sfxVolume", value);
    }

    public static int FrameLimit
    {
        get => PlayerPrefs.GetInt("frameLimit", 60);
        set
        {
            PlayerPrefs.SetInt("frameLimit", value);
            QualitySettings.vSyncCount = 0;  // VSync would ignore the limit.
            Application.targetFrameRate = value > 0 ? value : -1;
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

    // Changing the size only has a visible effect in a build, not in the editor.
    public static void SetResolution(Vector2Int size)
    {
        PlayerPrefs.SetInt("width", size.x);
        PlayerPrefs.SetInt("height", size.y);
        Screen.SetResolution(size.x, size.y, Screen.fullScreenMode);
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
