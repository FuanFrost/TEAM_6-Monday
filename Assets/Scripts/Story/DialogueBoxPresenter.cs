using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Yarn.Unity;

/// <summary>
/// Shows Yarn Spinner lines in our paper-style dialogue box: a portrait on the speaker's side, a colored
/// name tag and the text typed out letter by letter, with short pauses after punctuation and a soft
/// blip while it types.
///
/// Controls: Space, Enter, gamepad A or a click finishes the line, and pressing again moves on.
/// Holding Esc or Start for a moment (a ring fills up) asks to skip the whole conversation; a tap does nothing.
/// Why: the box must work while Time.timeScale is 0, so everything here runs on unscaled time.
/// Where to edit: the look is in the prefab Assets/Prefabs/UI/DialogueBox.prefab, the speakers (portrait,
/// side, tag color, voice) in the Speakers list below, the words in Assets/Dialogue/Tuesday.yarn.
/// </summary>
public class DialogueBoxPresenter : DialoguePresenterBase
{
    /// <summary>Which side of the box a speaker's portrait appears on.</summary>
    public enum PortraitSide
    {
        /// <summary>Left slot, used for Ted.</summary>
        Left,
        /// <summary>Right slot (mirrored in the prefab), used for the enemies.</summary>
        Right
    }

    /// <summary>
    /// Which picture, side, tag color and voice go with which name in the .yarn file.
    /// Edit the list on the DialogueBox prefab to add a speaker.
    /// </summary>
    [Serializable]
    private class Speaker
    {
        [Tooltip("The name written before the colon in the .yarn file (Ted, Witch, Cop, Copper).")]
        public string name;

        [Tooltip("Picture shown in the portrait frame. Leave empty to hide the frame for this speaker.")]
        public Sprite portrait;

        [Tooltip("Which portrait frame this speaker uses.")]
        public PortraitSide side = PortraitSide.Left;

        [Tooltip("Color of the sticky-note name tag behind the name.")]
        public Color tagColor = Color.white;

        [Tooltip("When on, the Voice sound plays once at the start of each of this speaker's lines.")]
        public bool hasVoice;

        [Tooltip("Sound played at the start of a line when Has Voice is on (for example CopTalk or WitchGrumble).")]
        public Sound voice = Sound.CopTalk;
    }

    [Header("Box")]
    [Tooltip("Root of the whole dialogue box. Hidden until a conversation starts.")]
    [SerializeField] private GameObject box;

    [Tooltip("Optional CanvasGroup on the box, used for the fade in and out.")]
    [SerializeField] private CanvasGroup group;

    [Tooltip("Optional rect of the panel that slides up when the box appears.")]
    [SerializeField] private RectTransform boxRect;

    [Header("Speaker")]
    [Tooltip("Left portrait picture (Ted).")]
    [SerializeField] private Image portrait;

    [Tooltip("Right portrait picture (enemies).")]
    [SerializeField] private Image rightPortrait;

    [Tooltip("Optional parent of the left portrait (the taped-photo frame). Hidden when the speaker is on the right.")]
    [SerializeField] private RectTransform leftFrame;

    [Tooltip("Optional parent of the right portrait. Hidden when the speaker is on the left.")]
    [SerializeField] private RectTransform rightFrame;

    [Tooltip("Optional background image of the name tag; it is tinted with the speaker's tag color.")]
    [SerializeField] private Image nameTag;

    [Tooltip("Text that shows the speaker's name.")]
    [SerializeField] private TMP_Text nameText;

    [Tooltip("The speaker list (portrait, side, tag color, voice).")]
    [SerializeField] private Speaker[] speakers;

    [Header("Text")]
    [Tooltip("Text that shows the line being typed.")]
    [SerializeField] private TMP_Text lineText;

    [Tooltip("Typing speed in letters per second.")]
    [SerializeField] private float lettersPerSecond = 45f;

    [Tooltip("Extra wait in seconds after a period, exclamation or question mark.")]
    [SerializeField] private float sentencePause = 0.12f;

    [Tooltip("Extra wait in seconds after a comma.")]
    [SerializeField] private float commaPause = 0.05f;

    [Tooltip("A DialogueBlip sound plays every this many letters while typing.")]
    [SerializeField] private int lettersPerBlip = 2;

    [Header("Continue")]
    [Tooltip("Small mark shown when the line is complete (a bouncing arrow).")]
    [SerializeField] private GameObject continueMark;

    [Tooltip("Optional text next to the mark that names the button to press for the current device.")]
    [SerializeField] private TMP_Text promptText;

    [Tooltip("Prompt shown when playing with keyboard and mouse.")]
    [SerializeField] private string keyboardPrompt = "Space";

    [Tooltip("Prompt shown when playing with a gamepad.")]
    [SerializeField] private string gamepadPrompt = "(A)";

    [Header("Skip")]
    [Tooltip("Root of the 'Hold to skip' ring. Shown only while Esc or Start is held.")]
    [SerializeField] private GameObject skipRoot;

    [Tooltip("The ring Image (Image Type Filled, Radial 360); its fill goes 0 to 1 while holding.")]
    [SerializeField] private Image skipRing;

    [Tooltip("Seconds Esc or Start must be held to skip the conversation.")]
    [SerializeField] private float skipHoldSeconds = 0.6f;

    [Header("Animation")]
    [Tooltip("How many pixels the box slides up while appearing.")]
    [SerializeField] private float slideDistance = 40f;

    [Tooltip("Seconds of the fade in and slide.")]
    [SerializeField] private float fadeInTime = 0.15f;

    [Tooltip("Seconds of the fade out.")]
    [SerializeField] private float fadeOutTime = 0.1f;

    [Tooltip("Degrees the portrait wobbles while text types.")]
    [SerializeField] private float wobbleDegrees = 2f;

    [Tooltip("How many wobbles per second.")]
    [SerializeField] private float wobbleSpeed = 6f;

    /// <summary>Raised once when the player holds Esc or Start long enough. StoryDirector stops the conversation.</summary>
    public static event Action SkipRequested;

    private Vector2 boxHome;
    private float leftBaseAngle;
    private float rightBaseAngle;
    private float appear;          // 0 hidden .. 1 fully shown
    private bool shouldShow;
    private bool typing;
    private float skipHeld;
    private bool skipRaised;

    /// <summary>Hides the box and remembers where the panel and portraits rest.</summary>
    private void Awake()
    {
        if (boxRect != null) boxHome = boxRect.anchoredPosition;
        if (leftFrame != null) leftBaseAngle = leftFrame.localEulerAngles.z;
        if (rightFrame != null) rightBaseAngle = rightFrame.localEulerAngles.z;
        if (skipRoot != null) skipRoot.SetActive(false);
        if (box != null) box.SetActive(false);
    }

    /// <summary>Runs the slide, the portrait wobble and the hold-to-skip ring. Unscaled time, so it works while paused.</summary>
    private void Update()
    {
        if (box == null || !box.activeSelf)
            return;

        // Fade and slide.
        float target = shouldShow ? 1f : 0f;
        float time = shouldShow ? fadeInTime : fadeOutTime;
        appear = time <= 0f ? target : Mathf.MoveTowards(appear, target, Time.unscaledDeltaTime / time);
        if (group != null) group.alpha = appear;
        if (boxRect != null) boxRect.anchoredPosition = boxHome - new Vector2(0f, slideDistance * (1f - appear));

        // Portrait wobble while typing.
        float wobble = typing ? Mathf.Sin(Time.unscaledTime * wobbleSpeed * Mathf.PI * 2f) * wobbleDegrees : 0f;
        if (leftFrame != null) leftFrame.localRotation = Quaternion.Euler(0f, 0f, leftBaseAngle + wobble);
        if (rightFrame != null) rightFrame.localRotation = Quaternion.Euler(0f, 0f, rightBaseAngle + wobble);

        UpdateSkip();
    }

    /// <summary>Shows the box and starts the slide in.</summary>
    public override YarnTask OnDialogueStartedAsync()
    {
        shouldShow = true;
        appear = 0f;
        skipHeld = 0f;
        skipRaised = false;
        if (group != null) group.alpha = 0f;
        if (box != null) box.SetActive(true);
        return YarnTask.CompletedTask;
    }

    /// <summary>Fades the box out, then hides it.</summary>
    public override async YarnTask OnDialogueCompleteAsync()
    {
        shouldShow = false;
        typing = false;
        if (skipRoot != null) skipRoot.SetActive(false);

        // Update() fades it out; wait for that (bounded, in case the object was disabled).
        float waited = 0f;
        while (box != null && box.activeSelf && appear > 0f && waited < 1f)
        {
            waited += Time.unscaledDeltaTime;
            await YarnTask.Yield();
        }

        if (box != null) box.SetActive(false);
    }

    /// <summary>Types one line out and waits for the player to move on.</summary>
    public override async YarnTask RunLineAsync(LocalizedLine line, LineCancellationToken token)
    {
        Speaker speaker = ShowSpeaker(line.CharacterName);
        if (speaker != null && speaker.hasVoice)
            Sfx.Play(speaker.voice);

        lineText.text = line.TextWithoutCharacterName.Text;
        lineText.maxVisibleCharacters = 0;
        lineText.ForceMeshUpdate();
        int length = lineText.textInfo.characterCount;
        if (continueMark != null) continueMark.SetActive(false);

        typing = length > 0;
        float budget = 0f;      // seconds saved up for the next letter
        int revealed = 0;
        int blipCounter = 0;
        float letterTime = lettersPerSecond > 0f ? 1f / lettersPerSecond : 0f;

        while (!token.IsNextContentRequested)
        {
            // Waiting a frame first means one press never counts for two lines.
            await YarnTask.Yield();

            bool pressed = AdvancePressed();

            if (revealed < length)
            {
                if (pressed || token.IsHurryUpRequested)
                {
                    revealed = length;
                }
                else
                {
                    budget += Time.unscaledDeltaTime;
                    while (revealed < length)
                    {
                        float cost = letterTime + PauseAfter(revealed - 1);
                        if (budget < cost) break;
                        budget -= cost;
                        revealed++;
                        if (lettersPerBlip > 0 && IsSpoken(revealed - 1) && ++blipCounter % lettersPerBlip == 0)
                            Sfx.Play(Sound.DialogueBlip);
                    }
                }

                lineText.maxVisibleCharacters = revealed;
                typing = revealed < length;
            }
            else
            {
                typing = false;
                ShowContinue();
                if (pressed)
                {
                    Sfx.Play(Sound.DialogueNext);
                    break;
                }
            }
        }

        typing = false;
    }

    // Extra wait after the letter at this index (the previous letter), for punctuation.
    private float PauseAfter(int index)
    {
        if (index < 0 || index >= lineText.textInfo.characterCount) return 0f;
        char c = lineText.textInfo.characterInfo[index].character;
        if (c == '.' || c == '!' || c == '?') return sentencePause;
        if (c == ',') return commaPause;
        return 0f;
    }

    // True for letters and digits (spaces and punctuation do not blip).
    private bool IsSpoken(int index)
    {
        if (index < 0 || index >= lineText.textInfo.characterCount) return false;
        return char.IsLetterOrDigit(lineText.textInfo.characterInfo[index].character);
    }

    // Shows the continue mark and the prompt for the device in use.
    private void ShowContinue()
    {
        if (continueMark != null) continueMark.SetActive(true);
        if (promptText != null)
            promptText.text = ControllerInputModeTracker.IsControllerMode ? gamepadPrompt : keyboardPrompt;
    }

    // Space, Enter, gamepad A or a click. Start is not included because holding it skips the conversation.
    private static bool AdvancePressed()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard != null &&
            (keyboard.spaceKey.wasPressedThisFrame || keyboard.enterKey.wasPressedThisFrame ||
             keyboard.numpadEnterKey.wasPressedThisFrame))
            return true;

        Gamepad pad = Gamepad.current;
        if (pad != null && pad.buttonSouth.wasPressedThisFrame)
            return true;

        return InputCompat.LeftClickPressedThisFrame();
    }

    // Fills the ring while Esc or Start is held; raises SkipRequested once it is full.
    private void UpdateSkip()
    {
        bool held = (Keyboard.current != null && Keyboard.current.escapeKey.isPressed) ||
                    (Gamepad.current != null && Gamepad.current.startButton.isPressed);

        skipHeld = held ? skipHeld + Time.unscaledDeltaTime : 0f;
        float progress = skipHoldSeconds <= 0f ? 1f : Mathf.Clamp01(skipHeld / skipHoldSeconds);

        if (skipRoot != null) skipRoot.SetActive(held && shouldShow);
        if (skipRing != null) skipRing.fillAmount = progress;

        if (held && progress >= 1f && !skipRaised)
        {
            skipRaised = true;
            SkipRequested?.Invoke();
        }
    }

    // Updates name, tag color and the portrait on the right side. Returns the speaker, or null if unknown.
    private Speaker ShowSpeaker(string speakerName)
    {
        if (nameText != null) nameText.text = speakerName ?? "";

        Speaker speaker = speakers != null ? Array.Find(speakers, s => s.name == speakerName) : null;
        bool hasPicture = speaker != null && speaker.portrait != null;
        bool left = hasPicture && speaker.side == PortraitSide.Left;
        bool right = hasPicture && speaker.side == PortraitSide.Right;

        SetPortrait(portrait, leftFrame, left, hasPicture ? speaker.portrait : null);
        SetPortrait(rightPortrait, rightFrame, right, hasPicture ? speaker.portrait : null);

        if (nameTag != null && speaker != null) nameTag.color = speaker.tagColor;
        return speaker;
    }

    // Turns one portrait slot on or off and gives it the picture.
    private static void SetPortrait(Image image, RectTransform frame, bool visible, Sprite sprite)
    {
        if (frame != null) frame.gameObject.SetActive(visible);
        if (image == null) return;
        image.enabled = visible;
        if (visible) image.sprite = sprite;
    }
}
