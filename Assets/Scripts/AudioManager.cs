using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    [SerializeField] private AudioClip batSqueak;
    [SerializeField] private AudioClip batWings;
    [SerializeField] private AudioClip dogBark;
    [SerializeField] private AudioClip duckQuack;
    [SerializeField] private AudioClip buttonClick;

    [Header("New SFX (leave empty until the clips exist)")]
    [SerializeField] private AudioClip playerDeath;
    [SerializeField] private AudioClip batSwing;
    [SerializeField] private AudioClip barkExplode;
    [SerializeField] private AudioClip win;

    [Header("SFX output")]
    [Tooltip("Optional. If empty a second AudioSource is added so the music volume does not affect the sound effects.")]
    [SerializeField] private AudioSource sfxSource;
    [SerializeField, Range(0f, 1f)] private float sfxVolume = 0.8f;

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
    }

    public void PlayBatSqueak() => PlaySFX(batSqueak);
    public void PlayBatWings() => PlaySFX(batWings);
    public void PlayDogBark() => PlaySFX(dogBark);
    public void PlayDuckQuack() => PlaySFX(duckQuack);

    public void PlayButtonClick() => PlaySFX(buttonClick);

    public void PlayPlayerDeath() => PlaySFX(playerDeath);
    public void PlayBatSwing() => PlaySFX(batSwing);
    public void PlayBarkExplode() => PlaySFX(barkExplode);
    public void PlayWin() => PlaySFX(win);

    private void PlaySFX(AudioClip clip)
    {
        if (clip == null) return;
        AudioManager owner = Instance != null ? Instance : this;
        if (owner.sfxSource == null) return;
        owner.sfxSource.PlayOneShot(clip, owner.sfxVolume);
    }
}
