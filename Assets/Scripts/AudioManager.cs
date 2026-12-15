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

    private AudioSource source;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
        source = GetComponent<AudioSource>();
    }

    public void PlayBatSqueak()
    {
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlaySFX(batSqueak);
        }
    }
        
    public void PlayBatWings() => PlaySFX(batWings);
    public void PlayDogBark() => PlaySFX(dogBark);
    public void PlayDuckQuack() => PlaySFX(duckQuack);

    public void PlayButtonClick() => PlaySFX(buttonClick);

    private void PlaySFX(AudioClip clip)
    {
        if (clip != null) source.PlayOneShot(clip);
    }
}
