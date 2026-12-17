using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CookingGame
{
    /// <summary>
    /// The options panel: master, music and effects volume sliders, a full-screen toggle and a screen
    /// size picker (previous / next buttons). Everything is authored in the prefab; this class only
    /// connects the controls to <see cref="GameAudioSettings"/>. Based on the Tuesday project's SettingsMenu.
    /// </summary>
    public sealed class SettingsMenu : MonoBehaviour
    {
        public Slider masterSlider;
        public Slider musicSlider;
        public Slider sfxSlider;
        public Toggle fullscreenToggle;
        [Tooltip("Shows the chosen screen size, for example 1920 x 1080.")]
        public TMP_Text resolutionLabel;
        public Button previousResolution;
        public Button nextResolution;

        private readonly List<Vector2Int> sizes = new List<Vector2Int>();
        private int sizeIndex;

        private void Awake()
        {
            foreach (Resolution r in Screen.resolutions)
            {
                var size = new Vector2Int(r.width, r.height);
                if (r.width >= 800 && !sizes.Contains(size)) sizes.Add(size);
            }
            if (sizes.Count == 0) sizes.Add(new Vector2Int(Screen.width, Screen.height));
            if (masterSlider != null) masterSlider.onValueChanged.AddListener(v => GameAudioSettings.Master = v);
            if (musicSlider != null) musicSlider.onValueChanged.AddListener(v => GameAudioSettings.Music = v);
            if (sfxSlider != null) sfxSlider.onValueChanged.AddListener(v => GameAudioSettings.Sfx = v);
            if (fullscreenToggle != null) fullscreenToggle.onValueChanged.AddListener(v => GameAudioSettings.Fullscreen = v);
            if (previousResolution != null) previousResolution.onClick.AddListener(() => StepResolution(-1));
            if (nextResolution != null) nextResolution.onClick.AddListener(() => StepResolution(1));
        }

        private void OnEnable()
        {
            // SetValueWithoutNotify so opening the panel does not re-save the same values.
            if (masterSlider != null) masterSlider.SetValueWithoutNotify(GameAudioSettings.Master);
            if (musicSlider != null) musicSlider.SetValueWithoutNotify(GameAudioSettings.Music);
            if (sfxSlider != null) sfxSlider.SetValueWithoutNotify(GameAudioSettings.Sfx);
            if (fullscreenToggle != null) fullscreenToggle.SetIsOnWithoutNotify(GameAudioSettings.Fullscreen);
            Vector2Int saved = GameAudioSettings.Resolution;
            Vector2Int current = saved.x > 0 ? saved : new Vector2Int(Screen.width, Screen.height);
            sizeIndex = Mathf.Max(0, sizes.IndexOf(current));
            if (sizeIndex == 0 && !sizes.Contains(current)) sizeIndex = sizes.Count - 1;
            ShowResolution();
        }

        private void StepResolution(int step)
        {
            sizeIndex = (sizeIndex + step + sizes.Count) % sizes.Count;
            GameAudioSettings.Resolution = sizes[sizeIndex];
            ShowResolution();
        }

        private void ShowResolution()
        {
            if (resolutionLabel != null) resolutionLabel.text = sizes[sizeIndex].x + " x " + sizes[sizeIndex].y;
        }
    }
}
