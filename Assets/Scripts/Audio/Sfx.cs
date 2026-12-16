using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Plays sounds from the SoundLibrary. From any script: Sfx.Play(Sound.DogBark);
///
/// Nothing has to be added to a scene. It creates its own AudioSource when first needed, and it
/// gives every UI button the click sound each time a scene loads (buttons that already play
/// their own sound are skipped, so a click is never doubled).
/// Volume = clip volume in the library x the player's SFX slider (GameSettings.SfxVolume).
/// </summary>
public static class Sfx
{
    private static SoundLibrary library;
    private static AudioSource source;

    /// <summary>Plays the library clip for a sound. An empty slot is silent.</summary>
    /// <param name="sound">Which sound to play.</param>
    public static void Play(Sound sound) => Play(sound, null);

    /// <summary>
    /// Plays the library clip for a sound; if its slot is empty, plays <paramref name="fallback"/>
    /// instead. Used by AudioManager so its old clip fields keep working until the library is filled.
    /// </summary>
    /// <param name="sound">Which sound to play.</param>
    /// <param name="fallback">Clip used when the library slot has no clip (may be null).</param>
    public static void Play(Sound sound, AudioClip fallback)
    {
        if (library == null)
            library = Resources.Load<SoundLibrary>("SoundLibrary");

        SoundLibrary.Entry entry = library != null ? library.Get(sound) : null;
        if (entry != null && entry.clip != null)
            PlayClip(entry.clip, entry.volume);
        else if (fallback != null)
            PlayClip(fallback, 1f);
    }

    /// <summary>
    /// Plays any clip through the shared source at the player's SFX volume.
    /// Why: lets scripts with their own clip field (not in the library) still obey the SFX slider.
    /// </summary>
    /// <param name="clip">The clip to play. Null does nothing.</param>
    /// <param name="volume">Loudness before the SFX slider is applied, 0..1.</param>
    public static void PlayClip(AudioClip clip, float volume = 1f)
    {
        if (clip == null)
            return;

        if (source == null)
        {
            // Kept between scenes, so a click is not cut off when the button changes scene.
            var player = new GameObject("Sfx Player");
            Object.DontDestroyOnLoad(player);
            source = player.AddComponent<AudioSource>();
            source.playOnAwake = false;
        }

        source.PlayOneShot(clip, volume * GameSettings.SfxVolume);
    }

    // Runs once when the game starts.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Init()
    {
        SceneManager.sceneLoaded -= AddButtonSounds;
        SceneManager.sceneLoaded += AddButtonSounds;
    }

    private static void AddButtonSounds(Scene scene, LoadSceneMode mode)
    {
        // "Include" also finds buttons in hidden panels, such as the pause menu.
        foreach (Button button in Object.FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (button.gameObject.scene == scene && !HasOwnSound(button))
                button.onClick.AddListener(PlayClick);
        }
    }

    // True if the button already has a saved (Inspector) listener whose method starts with "Play",
    // e.g. AudioManager.PlayButtonClick or PlayDogBark. Those buttons wire their own sound.
    private static bool HasOwnSound(Button button)
    {
        int count = button.onClick.GetPersistentEventCount();
        for (int i = 0; i < count; i++)
        {
            string method = button.onClick.GetPersistentMethodName(i);
            if (!string.IsNullOrEmpty(method) && method.StartsWith("Play"))
                return true;
        }
        return false;
    }

    private static void PlayClick() => Play(Sound.ButtonClick);
}
