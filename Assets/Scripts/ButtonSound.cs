using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class ButtonSound : MonoBehaviour
{
    public static ButtonSound Instance { get; private set; }

    [SerializeField] private AudioClip buttonSound;


    private AudioSource source;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        //DontDestroyOnLoad(gameObject);
        source = GetComponent<AudioSource>();
    }

    public void PlayButtonSound() => PlaySFX(buttonSound);

    private void PlaySFX(AudioClip clip)
    {
        if (clip != null) source.PlayOneShot(clip);
    }
}
