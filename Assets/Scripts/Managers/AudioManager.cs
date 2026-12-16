using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    private const string MasterVolumeKey = "Audio.MasterVolume";
    private const string MusicVolumeKey = "Audio.MusicVolume";
    private const string SfxVolumeKey = "Audio.SfxVolume";

    [Header("Persistence")]
    [SerializeField] private bool persistBetweenScenes = true;

    [Header("Mix")]
    [SerializeField, Range(0f, 1f)] private float masterVolume = 1f;
    [SerializeField, Range(0f, 1f)] private float musicVolume = 0.85f;
    [SerializeField, Range(0f, 1f)] private float sfxVolume = 0.9f;
    [SerializeField] private float musicFadeDuration = 0.35f;

    [Header("Music Clips")]
    [SerializeField] private AudioClip mainMenuMusic;
    [SerializeField] private AudioClip gameplayMusic;

    [Header("Player SFX")]
    [SerializeField] private AudioClip jumpClip;
    [SerializeField] private AudioClip damageClip;
    [SerializeField] private AudioClip deathClip;
    [SerializeField] private AudioClip respawnClip;

    [Header("UI SFX")]
    [SerializeField] private AudioClip buttonClickClip;
    [SerializeField] private AudioClip buttonHoverClip;
    [SerializeField] private AudioClip panelOpenClip;
    [SerializeField] private AudioClip panelCloseClip;

    [Header("Optional UI Sliders")]
    [SerializeField] private Slider masterSlider;
    [SerializeField] private Slider musicSlider;
    [SerializeField] private Slider sfxSlider;

    private AudioSource primaryMusicSource;
    private AudioSource secondaryMusicSource;
    private AudioSource sfxSource;
    private AudioSource uiSource;
    private AudioSource activeMusicSource;
    private Coroutine musicFadeRoutine;

    public float MasterVolume => masterVolume;
    public float MusicVolume => musicVolume;
    public float SfxVolume => sfxVolume;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        // DontDestroyOnLoad only works on root objects; this one sits under a manager group in the scene.
        if (persistBetweenScenes)
        {
            transform.SetParent(null, true);
            DontDestroyOnLoad(gameObject);
        }

        CreateSources();
        LoadSavedVolumes();
        ApplyVolumes();
    }

    private void Start()
    {
        BindAssignedSliders();
    }

    public void PlayMainMenuMusic()
    {
        PlayMusic(mainMenuMusic);
    }

    public void PlayGameplayMusic()
    {
        PlayMusic(gameplayMusic);
    }

    public void StopMusic()
    {
        if (musicFadeRoutine != null)
            StopCoroutine(musicFadeRoutine);

        if (primaryMusicSource != null)
            primaryMusicSource.Stop();

        if (secondaryMusicSource != null)
            secondaryMusicSource.Stop();
    }

    public void SetMasterVolume(float value)
    {
        masterVolume = Mathf.Clamp01(value);
        PlayerPrefs.SetFloat(MasterVolumeKey, masterVolume);
        PlayerPrefs.Save();
        ApplyVolumes();
    }

    public void SetMusicVolume(float value)
    {
        musicVolume = Mathf.Clamp01(value);
        PlayerPrefs.SetFloat(MusicVolumeKey, musicVolume);
        PlayerPrefs.Save();
        ApplyVolumes();
    }

    public void SetSfxVolume(float value)
    {
        sfxVolume = Mathf.Clamp01(value);
        PlayerPrefs.SetFloat(SfxVolumeKey, sfxVolume);
        PlayerPrefs.Save();
        ApplyVolumes();
    }

    public void SetMasterVolumeFromSlider(float value) => SetMasterVolume(value);
    public void SetMusicVolumeFromSlider(float value) => SetMusicVolume(value);
    public void SetSfxVolumeFromSlider(float value) => SetSfxVolume(value);

    public void BindAssignedSliders()
    {
        BindMasterSlider();
        BindMusicSlider();
        BindSfxSlider();
    }

    public void BindMasterSlider()
    {
        if (masterSlider == null)
            return;

        masterSlider.onValueChanged.RemoveListener(SetMasterVolumeFromSlider);
        masterSlider.SetValueWithoutNotify(MasterVolume);
        masterSlider.onValueChanged.AddListener(SetMasterVolumeFromSlider);
    }

    public void BindMusicSlider()
    {
        if (musicSlider == null)
            return;

        musicSlider.onValueChanged.RemoveListener(SetMusicVolumeFromSlider);
        musicSlider.SetValueWithoutNotify(MusicVolume);
        musicSlider.onValueChanged.AddListener(SetMusicVolumeFromSlider);
    }

    public void BindSfxSlider()
    {
        if (sfxSlider == null)
            return;

        sfxSlider.onValueChanged.RemoveListener(SetSfxVolumeFromSlider);
        sfxSlider.SetValueWithoutNotify(SfxVolume);
        sfxSlider.onValueChanged.AddListener(SetSfxVolumeFromSlider);
    }

    public void PlayPlayerJump() => PlaySfx(jumpClip);
    public void PlayPlayerDamaged() => PlaySfx(damageClip);
    public void PlayPlayerDeath() => PlaySfx(deathClip);
    public void PlayPlayerRespawn() => PlaySfx(respawnClip);
    public void PlayButtonClick() => PlaySfx(buttonClickClip, true, 0.95f);
    public void PlayButtonHover() => PlaySfx(buttonHoverClip, true, 0.8f);
    public void PlayPanelOpen() => PlaySfx(panelOpenClip, true, 0.9f);
    public void PlayPanelClose() => PlaySfx(panelCloseClip, true, 0.85f);

    private void CreateSources()
    {
        primaryMusicSource = CreateChildSource("Music A", true, false);
        secondaryMusicSource = CreateChildSource("Music B", true, false);
        sfxSource = CreateChildSource("Gameplay SFX", false, false);
        uiSource = CreateChildSource("UI SFX", false, false);
        activeMusicSource = primaryMusicSource;
    }

    private AudioSource CreateChildSource(string sourceName, bool loop, bool playOnAwake)
    {
        GameObject child = new GameObject(sourceName);
        child.transform.SetParent(transform, false);

        AudioSource source = child.AddComponent<AudioSource>();
        source.loop = loop;
        source.playOnAwake = playOnAwake;
        source.ignoreListenerPause = true;
        return source;
    }

    private void LoadSavedVolumes()
    {
        masterVolume = PlayerPrefs.GetFloat(MasterVolumeKey, masterVolume);
        musicVolume = PlayerPrefs.GetFloat(MusicVolumeKey, musicVolume);
        sfxVolume = PlayerPrefs.GetFloat(SfxVolumeKey, sfxVolume);
    }

    private void PlayMusic(AudioClip clip)
    {
        if (clip == null)
            return;

        if (activeMusicSource != null && activeMusicSource.isPlaying && activeMusicSource.clip == clip)
            return;

        if (activeMusicSource == null || !activeMusicSource.isPlaying)
        {
            activeMusicSource = primaryMusicSource;
            activeMusicSource.clip = clip;
            activeMusicSource.volume = GetMusicOutputVolume();
            activeMusicSource.Play();
            return;
        }

        if (musicFadeRoutine != null)
            StopCoroutine(musicFadeRoutine);

        musicFadeRoutine = StartCoroutine(CrossfadeMusic(clip));
    }

    private void PlaySfx(AudioClip clip, bool useUiSource = false, float volumeScale = 1f)
    {
        if (clip == null)
            return;

        AudioSource source = useUiSource ? uiSource : sfxSource;

        if (source == null)
            return;

        source.PlayOneShot(clip, Mathf.Clamp01(volumeScale));
    }

    private IEnumerator CrossfadeMusic(AudioClip nextClip)
    {
        AudioSource fromSource = activeMusicSource;
        AudioSource toSource = activeMusicSource == primaryMusicSource ? secondaryMusicSource : primaryMusicSource;

        toSource.clip = nextClip;
        toSource.volume = 0f;
        toSource.Play();

        float elapsed = 0f;
        float fromStartVolume = fromSource != null ? fromSource.volume : 0f;

        while (elapsed < musicFadeDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float progress = musicFadeDuration <= 0f ? 1f : Mathf.Clamp01(elapsed / musicFadeDuration);
            float targetVolume = GetMusicOutputVolume();

            if (fromSource != null)
                fromSource.volume = Mathf.Lerp(fromStartVolume, 0f, progress);

            toSource.volume = Mathf.Lerp(0f, targetVolume, progress);
            yield return null;
        }

        if (fromSource != null)
        {
            fromSource.Stop();
            fromSource.clip = null;
            fromSource.volume = 0f;
        }

        toSource.volume = GetMusicOutputVolume();
        activeMusicSource = toSource;
        musicFadeRoutine = null;
    }

    private void ApplyVolumes()
    {
        float musicOutput = GetMusicOutputVolume();
        float sfxOutput = GetSfxOutputVolume();

        if (musicFadeRoutine == null && activeMusicSource != null)
            activeMusicSource.volume = musicOutput;

        if (sfxSource != null)
            sfxSource.volume = sfxOutput;

        if (uiSource != null)
            uiSource.volume = sfxOutput;
    }

    private float GetMusicOutputVolume() => masterVolume * musicVolume;
    private float GetSfxOutputVolume() => masterVolume * sfxVolume;
}
