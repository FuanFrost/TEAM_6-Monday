using Fungus;
using UnityEngine;
using Yarn.Unity;

/// <summary>
/// Fungus command: starts a Yarn Spinner conversation from a Flowchart block.
/// In a block, press + and pick Yarn > Start Yarn Node.
/// </summary>
[CommandInfo("Yarn", "Start Yarn Node", "Starts a Yarn Spinner node and, optionally, waits for it to finish.")]
public class StartYarnNode : Command
{
    [Tooltip("The Dialogue System in the scene.")]
    [SerializeField] private DialogueRunner dialogueRunner;

    [Tooltip("Title of the node in the .yarn file.")]
    [SerializeField] private string nodeName;

    [Tooltip("Keep the block paused until the conversation ends.")]
    [SerializeField] private bool waitUntilFinished = true;

    public override void OnEnter()
    {
        if (dialogueRunner == null || string.IsNullOrEmpty(nodeName))
        {
            Debug.LogWarning("Start Yarn Node needs a Dialogue Runner and a node name.", this);
            Continue();
            return;
        }

        if (waitUntilFinished)
        {
            // Empty when the runner was added by code instead of in the Inspector.
            if (dialogueRunner.onDialogueComplete == null)
                dialogueRunner.onDialogueComplete = new UnityEngine.Events.UnityEvent();
            dialogueRunner.onDialogueComplete.AddListener(Finish);
        }

        dialogueRunner.StartDialogue(nodeName);

        if (!waitUntilFinished)
            Continue();
    }

    private void Finish()
    {
        dialogueRunner.onDialogueComplete.RemoveListener(Finish);
        Continue();
    }

    // Text shown on the command inside the Flowchart window.
    public override string GetSummary() => string.IsNullOrEmpty(nodeName) ? "Error: no node name" : nodeName;
}
