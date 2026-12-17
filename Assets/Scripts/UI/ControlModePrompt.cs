using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CookingGame
{
    /// <summary>
    /// The "Choose controls" screen shown when the title screen first opens in a run of the game. The player must pick
    /// "Keyboard 2" or "Detect controllers" before anything else on the title screen works, because the two-player join
    /// screen depends on it. Nothing closes it except picking an option. The choice is saved and can be changed later in
    /// Settings (Keys tab) or on the join screen. Once chosen it does not come back until the game is restarted.
    /// Put this on the prompt panel itself; the panel stays active in the scene and hides itself when it is not needed.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ControlModePrompt : MonoBehaviour
    {
        [Tooltip("Names and icons of the two modes.")]
        public JoinSettings joinSettings;
        [Tooltip("Hidden while the prompt is open (the title menu board).")]
        public GameObject hideWhileOpen;
        [Tooltip("Button selected when the prompt closes (normally the Start button of the title menu).")]
        public Selectable selectAfter;
        [Tooltip("One option button per mode, in the order of the KeyboardMode enum: Keyboard 2, then Detect controllers.")]
        public Button[] options = new Button[2];
        [Tooltip("Optional: icon image of each option, filled from the Join Settings asset.")]
        public Image[] optionIcons = new Image[2];
        [Tooltip("Optional: name text of each option, filled from the Join Settings asset.")]
        public TMP_Text[] optionNames = new TMP_Text[2];

        private void Awake()
        {
            // Already chosen in this run (for example coming back from a match): stay out of the way.
            if (ControlSettings.ChosenThisRun) gameObject.SetActive(false);
        }

        private void OnEnable()
        {
            if (joinSettings != null) joinSettings.ApplyDefaults();
            for (int i = 0; i < options.Length; i++)
            {
                if (options[i] == null) continue;
                int mode = i;
                options[i].onClick.RemoveAllListeners();
                options[i].onClick.AddListener(() => Choose(mode));
                var kind = (KeyboardMode)i;
                if (joinSettings == null) continue;
                if (i < optionNames.Length && optionNames[i] != null) optionNames[i].text = joinSettings.ModeName(kind);
                if (i < optionIcons.Length && optionIcons[i] != null)
                {
                    optionIcons[i].sprite = joinSettings.ModeIcon(kind);
                    optionIcons[i].enabled = optionIcons[i].sprite != null;
                }
            }
            if (hideWhileOpen != null) hideWhileOpen.SetActive(false);

            // Start on the mode the player used last time, so Enter / A keeps it.
            int saved = (int)ControlSettings.KeyboardMode;
            var first = saved >= 0 && saved < options.Length && options[saved] != null ? options[saved] : (options.Length > 0 ? options[0] : null);
            if (first != null && EventSystem.current != null) EventSystem.current.SetSelectedGameObject(first.gameObject);
        }

        /// <summary>Saves the picked mode (0 = Keyboard 2, 1 = Detect controllers) and shows the title menu.</summary>
        public void Choose(int mode)
        {
            if (!System.Enum.IsDefined(typeof(KeyboardMode), mode)) return;
            ControlSettings.ConfirmChoice((KeyboardMode)mode);
            if (hideWhileOpen != null) hideWhileOpen.SetActive(true);
            gameObject.SetActive(false);
            if (selectAfter != null && EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(selectAfter.gameObject);
        }
    }
}
