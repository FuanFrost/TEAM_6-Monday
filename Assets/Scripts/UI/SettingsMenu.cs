using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CookingGame
{
    /// <summary>
    /// The options panel: volume sliders, a full-screen toggle, a screen size picker and the keyboard mode.
    /// Everything is authored in the prefab (<see cref="SettingsTabs"/> owns the tab bar); this class only connects the
    /// controls to <see cref="GameAudioSettings"/> and <see cref="ControlSettings"/>. Based on the Tuesday project's SettingsMenu.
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

        [Header("Look")]
        [Tooltip("Minimum screen width, row icons and the locked look.")]
        public SettingsMenuSettings settings;
        [Tooltip("Optional: small percentage next to each volume bar.")]
        public TMP_Text masterValueText;
        public TMP_Text musicValueText;
        public TMP_Text sfxValueText;
        [Tooltip("Optional icons at the left of each row. Hidden when the settings asset has no sprite.")]
        public Image masterIcon;
        public Image musicIcon;
        public Image sfxIcon;
        public Image fullscreenIcon;
        public Image resolutionIcon;
        [Tooltip("Optional: dimmed and non-interactive while full screen is on (the size only matters in a window).")]
        public CanvasGroup resolutionGroup;

        [Header("Keyboard mode (Controls tab)")]
        [Tooltip("Names and icons of the two keyboard modes.")]
        public JoinSettings joinSettings;
        public Button previousMode;
        public Button nextMode;
        public TMP_Text modeLabel;
        public Image modeIcon;
        [Tooltip("Optional: dimmed and non-interactive while a match is running, because the mode only applies to the next match.")]
        public CanvasGroup modeGroup;
        [Tooltip("Optional lock icon shown while the mode is locked.")]
        public GameObject modeLockIcon;
        public Button resetKeysButton;

        private readonly List<Vector2Int> sizes = new List<Vector2Int>();
        private int sizeIndex;
        private bool modeLocked;

        private void Awake()
        {
            int minWidth = settings != null ? settings.minWindowWidth : 800;
            foreach (Resolution r in Screen.resolutions)
            {
                var size = new Vector2Int(r.width, r.height);
                if (r.width >= minWidth && !sizes.Contains(size)) sizes.Add(size);
            }
            if (sizes.Count == 0) sizes.Add(new Vector2Int(Screen.width, Screen.height));
            if (masterSlider != null) masterSlider.onValueChanged.AddListener(v => { GameAudioSettings.Master = v; ShowVolumes(); });
            if (musicSlider != null) musicSlider.onValueChanged.AddListener(v => { GameAudioSettings.Music = v; ShowVolumes(); });
            if (sfxSlider != null) sfxSlider.onValueChanged.AddListener(v => { GameAudioSettings.Sfx = v; ShowVolumes(); });
            if (fullscreenToggle != null) fullscreenToggle.onValueChanged.AddListener(v => { GameAudioSettings.Fullscreen = v; ShowScreenRows(); });
            if (previousResolution != null) previousResolution.onClick.AddListener(() => StepResolution(-1));
            if (nextResolution != null) nextResolution.onClick.AddListener(() => StepResolution(1));
            if (previousMode != null) previousMode.onClick.AddListener(ToggleMode);
            if (nextMode != null) nextMode.onClick.AddListener(ToggleMode);
            if (resetKeysButton != null) resetKeysButton.onClick.AddListener(Input.GameInput.ResetAllBindings);
        }

        private void OnEnable()
        {
            if (joinSettings != null) joinSettings.ApplyDefaults();
            ControlSettings.Changed += ShowMode;
            // SetValueWithoutNotify so opening the panel does not re-save the same values.
            if (masterSlider != null) masterSlider.SetValueWithoutNotify(GameAudioSettings.Master);
            if (musicSlider != null) musicSlider.SetValueWithoutNotify(GameAudioSettings.Music);
            if (sfxSlider != null) sfxSlider.SetValueWithoutNotify(GameAudioSettings.Sfx);
            if (fullscreenToggle != null) fullscreenToggle.SetIsOnWithoutNotify(GameAudioSettings.Fullscreen);
            Vector2Int saved = GameAudioSettings.Resolution;
            Vector2Int current = saved.x > 0 ? saved : new Vector2Int(Screen.width, Screen.height);
            sizeIndex = Mathf.Max(0, sizes.IndexOf(current));
            if (sizeIndex == 0 && !sizes.Contains(current)) sizeIndex = sizes.Count - 1;
            ApplyIcons();
            ShowVolumes();
            ShowResolution();
            ShowScreenRows();
            // A match in progress (the pause menu) keeps its keyboard mode until the next match.
            SetModeLocked(GameplayPause.IsFrozen);
            ShowMode();
        }

        private void OnDisable() => ControlSettings.Changed -= ShowMode;

        /// <summary>Locks or unlocks the keyboard mode row (greyed out, lock icon).</summary>
        public void SetModeLocked(bool locked)
        {
            modeLocked = locked;
            float alpha = locked && settings != null ? settings.lockedAlpha : 1f;
            if (modeGroup != null)
            {
                modeGroup.alpha = locked ? alpha : 1f;
                modeGroup.interactable = !locked;
            }
            if (previousMode != null) previousMode.interactable = !locked;
            if (nextMode != null) nextMode.interactable = !locked;
            if (modeLockIcon != null)
            {
                var lockImage = modeLockIcon.GetComponent<Image>();
                bool hasIcon = settings != null && settings.lockIcon != null;
                if (lockImage != null && hasIcon) lockImage.sprite = settings.lockIcon;
                modeLockIcon.SetActive(locked && (lockImage == null || hasIcon));
            }
        }

        private void ToggleMode()
        {
            if (modeLocked) return;
            ControlSettings.KeyboardMode = ControlSettings.KeyboardMode == KeyboardMode.Keyboard2
                ? KeyboardMode.DetectControllers : KeyboardMode.Keyboard2;
        }

        private void ShowMode()
        {
            if (joinSettings == null) return;
            var mode = ControlSettings.KeyboardMode;
            if (modeLabel != null) modeLabel.text = joinSettings.ModeName(mode);
            if (modeIcon != null)
            {
                modeIcon.sprite = joinSettings.ModeIcon(mode);
                modeIcon.enabled = modeIcon.sprite != null;
            }
        }

        private void ApplyIcons()
        {
            if (settings == null) return;
            SetIcon(masterIcon, settings.masterIcon);
            SetIcon(musicIcon, settings.musicIcon);
            SetIcon(sfxIcon, settings.effectsIcon);
            SetIcon(resolutionIcon, settings.resolutionIcon);
        }

        private static void SetIcon(Image image, Sprite sprite)
        {
            if (image == null) return;
            image.sprite = sprite;
            image.gameObject.SetActive(sprite != null);
        }

        private void ShowVolumes()
        {
            ShowPercent(masterValueText, GameAudioSettings.Master);
            ShowPercent(musicValueText, GameAudioSettings.Music);
            ShowPercent(sfxValueText, GameAudioSettings.Sfx);
            if (settings != null && masterIcon != null && settings.masterIcon != null)
            {
                bool muted = GameAudioSettings.Master <= settings.muteThreshold && settings.mutedIcon != null;
                masterIcon.sprite = muted ? settings.mutedIcon : settings.masterIcon;
            }
        }

        private static void ShowPercent(TMP_Text text, float value)
        {
            if (text != null) text.text = Mathf.RoundToInt(value * 100f).ToString();
        }

        private void ShowScreenRows()
        {
            bool fullscreen = GameAudioSettings.Fullscreen;
            if (fullscreenIcon != null && settings != null)
            {
                var sprite = fullscreen ? settings.fullscreenIcon : settings.windowedIcon;
                fullscreenIcon.sprite = sprite;
                fullscreenIcon.gameObject.SetActive(sprite != null);
            }
            if (resolutionGroup != null)
            {
                resolutionGroup.interactable = !fullscreen;
                resolutionGroup.alpha = fullscreen && settings != null ? settings.lockedAlpha : 1f;
            }
            if (previousResolution != null) previousResolution.interactable = !fullscreen;
            if (nextResolution != null) nextResolution.interactable = !fullscreen;
        }

        private void StepResolution(int step)
        {
            if (GameAudioSettings.Fullscreen) return;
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
