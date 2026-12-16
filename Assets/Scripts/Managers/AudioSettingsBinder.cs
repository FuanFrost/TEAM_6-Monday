using UnityEngine;
using UnityEngine.UI;

public class AudioSettingsBinder : MonoBehaviour
{
    [SerializeField] private Slider masterSlider;
    [SerializeField] private Slider musicSlider;
    [SerializeField] private Slider sfxSlider;
    [SerializeField] private bool syncOnEnable = true;

    private void OnEnable()
    {
        if (syncOnEnable)
            BindSliders();
    }

    public void BindSliders()
    {
        if (AudioManager.Instance == null)
            return;

        BindMasterSlider();
        BindMusicSlider();
        BindSfxSlider();
    }

    public void BindMasterSlider()
    {
        if (masterSlider == null || AudioManager.Instance == null)
            return;

        masterSlider.onValueChanged.RemoveListener(HandleMasterSliderChanged);
        masterSlider.SetValueWithoutNotify(AudioManager.Instance.MasterVolume);
        masterSlider.onValueChanged.AddListener(HandleMasterSliderChanged);
    }

    public void BindMusicSlider()
    {
        if (musicSlider == null || AudioManager.Instance == null)
            return;

        musicSlider.onValueChanged.RemoveListener(HandleMusicSliderChanged);
        musicSlider.SetValueWithoutNotify(AudioManager.Instance.MusicVolume);
        musicSlider.onValueChanged.AddListener(HandleMusicSliderChanged);
    }

    public void BindSfxSlider()
    {
        if (sfxSlider == null || AudioManager.Instance == null)
            return;

        sfxSlider.onValueChanged.RemoveListener(HandleSfxSliderChanged);
        sfxSlider.SetValueWithoutNotify(AudioManager.Instance.SfxVolume);
        sfxSlider.onValueChanged.AddListener(HandleSfxSliderChanged);
    }

    private void HandleMasterSliderChanged(float value)
    {
        AudioManager.Instance?.SetMasterVolume(value);
    }

    private void HandleMusicSliderChanged(float value)
    {
        AudioManager.Instance?.SetMusicVolume(value);
    }

    private void HandleSfxSliderChanged(float value)
    {
        AudioManager.Instance?.SetSfxVolume(value);
    }
}
