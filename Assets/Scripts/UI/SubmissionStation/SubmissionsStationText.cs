using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using TMPro;

public class SubmissionStationHintText : MonoBehaviour
{

    [Header("HintBoard UI and Interaction")]
    [SerializeField] private InputActionReference m_interactKeyReference;
    [SerializeField] private TMP_Text m_hintBoardText;

    private string m_hintTextPreKey = "Press ";
    private string m_hintTextPostKey = " to Deliver";

    private void OnEnable()
    {
            // InputSystem.onDeviceChange += UpdateHintTextOnDeviceChange;
            SetHintBoardText();
    }
    private void OnDisable()
    {
            // InputSystem.onDeviceChange -= UpdateHintTextOnDeviceChange;
    }

    /// <summary>
    /// Get text for the interact input
    /// </summary>
    /// <returns>The text for the input</returns>
    public string GetInputText()
    {
        // var action = m_interactKeyReference.ToString();
        // @NOTE: In case of failure to detect specific inputs
        // This shows all possible keys
        string interactKeyText = m_interactKeyReference.ToInputAction().GetBindingDisplayString();

        return interactKeyText;
    }

    private string GetInputTextForDevice()
    {
        string interactKeyText = m_interactKeyReference.ToInputAction().GetBindingDisplayString();

        string desiredKeybind = interactKeyText;
        return desiredKeybind;
    }

    /// <summary>
    /// Sets the hintboard text including the correct hintkey
    /// </summary>
    public void SetHintBoardText()
    {
        m_hintBoardText.text = m_hintTextPreKey + GetInputText() + m_hintTextPostKey;
    }

    /// <summary>
    /// We Re-evaluate hint board text on device change so it can show hint
    /// key of the correct device
    /// </summary>
    public void UpdateHintTextOnDeviceChange(InputDevice device, InputDeviceChange change)
    {
        SetHintBoardText();
    }

}
