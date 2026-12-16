using UnityEngine;

/// <summary>
/// Plays the background music and the sound effects the buttons and gameplay ask for.
/// Why: one persistent object owns the audio so music does not restart between scenes.
/// Each effect is looked up in the SoundLibrary first (Assets/Settings/Resources/SoundLibrary);
/// the clip fields below are only the fallback when the library slot is empty.
/// Music loudness = Music Base Volume x the player's Music slider (GameSettings.MusicVolume).
/// Edit it on the AudioManager object in the scene.
/// </summary>
[RequireComponent(typeof(AudioSource))]
public class AudioManager : MonoBehaviour
{
    /// <summary>The surviving manager. Other scripts call AudioManager.Instance.PlayXxx().</summary>
    public static AudioManager Instance { get; private set; }

    [Tooltip("Fallback clip for the bat button sound.")]
    [SerializeField] private AudioClip batSqueak;
    [Tooltip("Fallback clip for the bat wings.")]
    [SerializeField] private AudioClip batWings;
    [Tooltip("Fallback clip for the dog bark.")]
    [SerializeField] private AudioClip dogBark;
    [Tooltip("Fallback clip for the duck quack.")]
    [SerializeField] private AudioClip duckQuack;
    [Tooltip("Fallback clip for button clicks.")]
    [SerializeField] private AudioClip buttonClick;

    [Header("New SFX (leave empty until the clips exist)")]
    [Tooltip("Fallback clip for Ted's defeat.")]
    [SerializeField] private AudioClip playerDeath;
    [Tooltip("Fallback clip for the bat swing.")]
    [SerializeField] private AudioClip batSwing;
    [Tooltip("Fallback clip for the bark blast.")]
    [SerializeField] private AudioClip barkExplode;
    [Tooltip("Fallback clip for winning.")]
    [SerializeField] private AudioClip win;

    [Header("SFX output")]
    [Tooltip("Optional. If empty a second AudioSource is added so the music volume does not affect the sound effects.")]
    [SerializeField] private AudioSource sfxSource;
    [Tooltip("Kept for old scenes. Effects now play through Sfx at the player's SFX volume.")]
    [SerializeField, Range(0f, 1f)] private float sfxVolume = 0.8f;

    [Header("Music")]
    [Tooltip("Music loudness when the player's Music slider is at 100%. The real volume is this x the slider.")]
    [SerializeField, Range(0f, 1f)] private float musicBaseVolume = 0.35f;

    private AudioSource source;

    private void Awake()
    {
        source = GetComponent<AudioSource>();

        if (Instance != null && Instance != this)
        {
            // A manager from the first run is still alive. Keep this object so the buttons of the
            // new scene still have a target, but silence its music and route its sounds to the original.
            source.enabled = false;
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        if (sfxSource == null)
        {
            sfxSource = gameObject.AddComponent<AudioSource>();
            sfxSource.playOnAwake = false;
        }

        ApplyMusicVolume();
        GameSettings.Changed += ApplyMusicVolume;
    }

    private void OnDestroy()
    {
        if (Instance == this)
            GameSettings.Changed -= ApplyMusicVolume;
    }

    // Music volume = base level x the player's slider. Runs at start and whenever a setting changes.
    private void ApplyMusicVolume()
    {
        if (source != null)
            source.volume = musicBaseVolume * GameSettings.MusicVolume;
    }

    /// <summary>Bat button sound.</summary>
    public void PlayBatSqueak() => PlaySFX(Sound.BatSqueak, batSqueak);
    /// <summary>Bat wings sound.</summary>
    public void PlayBatWings() => PlaySFX(Sound.BatWings, batWings);
    /// <summary>Dog bark sound.</summary>
    public void PlayDogBark() => PlaySFX(Sound.DogBark, dogBark);
    /// <summary>Duck quack sound (plays the duck-down slot).</summary>
    public void PlayDuckQuack() => PlaySFX(Sound.DuckDown, duckQuack);

    /// <summary>Menu button click.</summary>
    public void PlayButtonClick() => PlaySFX(Sound.ButtonClick, buttonClick);

    /// <summary>Ted is defeated.</summary>
    public void PlayPlayerDeath() => PlaySFX(Sound.PlayerDeath, playerDeath);
    /// <summary>Bat swing.</summary>
    public void PlayBatSwing() => PlaySFX(Sound.BatSwing, batSwing);
    /// <summary>Bark blast.</summary>
    public void PlayBarkExplode() => PlaySFX(Sound.BarkExplode, barkExplode);
    /// <summary>Level won.</summary>
    public void PlayWin() => PlaySFX(Sound.Win, win);

    // Library slot first, the legacy clip field as the fallback. Sfx applies the SFX slider.
    private static void PlaySFX(Sound sound, AudioClip legacyClip) => Sfx.Play(sound, legacyClip);
}
