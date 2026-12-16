using UnityEngine;

/// <summary>Plays the existing scene button clip through its AudioSource. Edit Button Sound in the Inspector.</summary>
[RequireComponent(typeof(AudioSource))]
public class ButtonSound : MonoBehaviour
{
    /// <summary>The active scene button sound component.</summary>
    public static ButtonSound Instance { get; private set; }

    [Tooltip("Clip played by buttons wired to PlayButtonSound.")]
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

    /// <summary>Plays the assigned click clip when a wired UI button is pressed.</summary>
    public void PlayButtonSound() => PlaySFX(buttonSound);

    private void PlaySFX(AudioClip clip)
    {
        if (clip != null) source.PlayOneShot(clip);
    }
}
