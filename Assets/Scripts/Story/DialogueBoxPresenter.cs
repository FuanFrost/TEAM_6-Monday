using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Yarn.Unity;

/// <summary>
/// Shows Yarn Spinner lines in our dialogue box: portrait, name and text typed out letter by letter.
/// Space, Enter, A or a click finishes the line, and pressing again moves on.
/// The look is in the prefab Assets/Prefabs/Story; the words are in Assets/Dialogue/Story.yarn.
/// </summary>
public class DialogueBoxPresenter : DialoguePresenterBase
{
    /// <summary>Which picture goes with which name in the .yarn file.</summary>
    [Serializable]
    private class Speaker
    {
        [Tooltip("The name written before the colon in the .yarn file.")]
        public string name;
        public Sprite portrait;
    }

    [SerializeField] private GameObject box;
    [SerializeField] private Image portrait;
    [SerializeField] private TMP_Text nameText;
    [SerializeField] private TMP_Text lineText;
    [Tooltip("Small mark shown when the line is complete.")]
    [SerializeField] private GameObject continueMark;
    [SerializeField] private float lettersPerSecond = 45f;
    [SerializeField] private Speaker[] speakers;

    private void Awake() => box.SetActive(false);

    public override YarnTask OnDialogueStartedAsync()
    {
        box.SetActive(true);
        return YarnTask.CompletedTask;
    }

    public override YarnTask OnDialogueCompleteAsync()
    {
        box.SetActive(false);
        return YarnTask.CompletedTask;
    }

    public override async YarnTask RunLineAsync(LocalizedLine line, LineCancellationToken token)
    {
        ShowSpeaker(line.CharacterName);
        lineText.text = line.TextWithoutCharacterName.Text;
        lineText.maxVisibleCharacters = 0;
        lineText.ForceMeshUpdate();
        int length = lineText.textInfo.characterCount;
        continueMark.SetActive(false);

        float shown = 0f;
        while (!token.IsNextContentRequested)
        {
            // Waiting a frame first means one press never counts for two lines.
            await YarnTask.Yield();

            bool pressed = InputCompat.SubmitPressedThisFrame() || InputCompat.LeftClickPressedThisFrame();
            bool typing = lineText.maxVisibleCharacters < length;

            if (typing)
            {
                shown = pressed || token.IsHurryUpRequested ? length : shown + lettersPerSecond * Time.unscaledDeltaTime;
                lineText.maxVisibleCharacters = (int)shown;
            }
            else
            {
                continueMark.SetActive(true);
                if (pressed)
                    break;
            }
        }
    }

    private void ShowSpeaker(string speakerName)
    {
        nameText.text = speakerName ?? "";

        Speaker speaker = Array.Find(speakers, s => s.name == speakerName);
        portrait.enabled = speaker != null && speaker.portrait != null;
        if (portrait.enabled)
            portrait.sprite = speaker.portrait;
    }
}
