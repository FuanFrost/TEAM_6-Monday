using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Plays sounds from the SoundLibrary. From any script: Sfx.Play(Sound.Jump);
///
/// Nothing has to be added to a scene. It creates its own AudioSource when first needed, and it
/// gives every UI button the click sound each time a scene loads.
/// </summary>
public static class Sfx
{
    private static SoundLibrary library;
    private static AudioSource source;

    public static void Play(Sound sound)
    {
        if (library == null)
            library = Resources.Load<SoundLibrary>("SoundLibrary");

        SoundLibrary.Entry entry = library != null ? library.Get(sound) : null;
        if (entry == null || entry.clip == null)
            return;

        if (source == null)
        {
            // Kept between scenes, so a click is not cut off when the button changes scene.
            var player = new GameObject("Sfx Player");
            Object.DontDestroyOnLoad(player);
            source = player.AddComponent<AudioSource>();
            source.playOnAwake = false;
        }

        source.PlayOneShot(entry.clip, entry.volume * GameSettings.SfxVolume);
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
            if (button.gameObject.scene == scene)
                button.onClick.AddListener(PlayClick);
        }
    }

    private static void PlayClick() => Play(Sound.ButtonClick);
}
