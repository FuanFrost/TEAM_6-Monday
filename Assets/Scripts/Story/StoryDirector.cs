using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using Yarn.Unity;

/// <summary>
/// Plays the story conversations of the level, one node at a time, and takes control away from the
/// player while they run. Plays node "Intro" when the level starts; other scripts call
/// StoryDirector.PlayOnce("NodeName") (StoryTrigger boxes, the belfry gate...).
///
/// While a conversation runs: Time.timeScale is 0, Ted's PlayerInput is off, AbilityInput.ExternalBlock
/// is on and the pause menu is blocked. Afterwards it waits until Space / Enter / A / the mouse button is
/// released, so the press that closed the box cannot make Ted float or bark.
/// Each node plays once per run (GameProgress remembers it), so dying never repeats a conversation.
/// Where to edit: add this to one object in MainGame next to the Dialogue Runner; the lines are in
/// Assets/Dialogue/Tuesday.yarn and the box look is in the DialogueBox prefab.
/// </summary>
public class StoryDirector : MonoBehaviour
{
    private const string BellsVariable = "$bells";

    [Tooltip("The Dialogue Runner that plays the Yarn nodes (it must have the DialogueBoxPresenter in its presenters).")]
    [SerializeField] private DialogueRunner dialogue;

    [Tooltip("Node played when the level starts. Leave empty to skip the intro.")]
    [SerializeField] private string introNode = "Intro";

    [Tooltip("Ted's PlayerInput. Found automatically if empty.")]
    [SerializeField] private PlayerInput playerInput;

    [Tooltip("The pause menu to block during conversations. Found automatically if empty.")]
    [SerializeField] private BattlePauseMenuController pause;

    private static StoryDirector instance;
    private readonly Queue<string> pending = new Queue<string>();
    private Coroutine routine;
    private bool skip;
    private float savedTimeScale = 1f;

    /// <summary>True while a conversation is playing or waiting for the button release. Other scripts use it to hold back input.</summary>
    public static bool IsRunning { get; private set; }

    /// <summary>
    /// Plays a Yarn node, once per run. Does nothing if the node was already seen, if no director
    /// exists in the scene, or the name is empty. If another node is playing, this one plays right after it.
    /// </summary>
    /// <param name="node">Yarn node name, for example "Hint_Bark".</param>
    public static void PlayOnce(string node)
    {
        if (instance == null || string.IsNullOrEmpty(node))
            return;

        if (!GameProgress.MarkNodeSeen(node))
            return;

        instance.pending.Enqueue(node);
        if (instance.routine == null)
            instance.routine = instance.StartCoroutine(instance.Run());
    }

    /// <summary>Registers this director and starts a fresh run (bells, deaths, seen nodes, clock).</summary>
    private void Awake()
    {
        instance = this;
        IsRunning = false;
        AbilityInput.ExternalBlock = false;
        GameProgress.Reset();
    }

    /// <summary>Finds missing references and plays the intro.</summary>
    private void Start()
    {
        if (playerInput == null) playerInput = FindFirstObjectByType<PlayerInput>();
        if (pause == null) pause = FindFirstObjectByType<BattlePauseMenuController>();
        PlayOnce(introNode);
    }

    private void OnEnable() => DialogueBoxPresenter.SkipRequested += OnSkipRequested;

    private void OnDisable() => DialogueBoxPresenter.SkipRequested -= OnSkipRequested;

    /// <summary>Gives control back if the scene closes in the middle of a conversation.</summary>
    private void OnDestroy()
    {
        if (instance != this)
            return;

        if (IsRunning)
            EndControl();
        instance = null;
    }

    // The player held Esc or Start: end the current conversation (the queue keeps going).
    private void OnSkipRequested() => skip = true;

    // Plays every queued node, then gives control back.
    private IEnumerator Run()
    {
        BeginControl();

        while (pending.Count > 0)
        {
            string node = pending.Dequeue();
            skip = false;

            SetBellsVariable();
            dialogue.StartDialogue(node);
            yield return null;

            while (dialogue.IsDialogueRunning)
            {
                if (skip)
                {
                    dialogue.Stop();
                    skip = false;
                }
                yield return null;
            }
        }

        // The press that closed the last line must not reach Ted.
        while (ConfirmHeld())
            yield return null;
        yield return null;

        EndControl();
        routine = null;
    }

    // Tells the Yarn script how many path bells Ted has ({$bells}).
    private void SetBellsVariable()
    {
        if (dialogue.VariableStorage != null)
            dialogue.VariableStorage.SetValue(BellsVariable, (float)GameProgress.PathBellCount);
    }

    // Freezes the game and switches the player's input off.
    private void BeginControl()
    {
        IsRunning = true;
        savedTimeScale = Time.timeScale > 0f ? Time.timeScale : 1f;
        Time.timeScale = 0f;
        AbilityInput.ExternalBlock = true;
        if (playerInput != null) playerInput.DeactivateInput();
        if (pause != null) pause.CanPause = false;
    }

    // Unfreezes the game and gives the player back control.
    private void EndControl()
    {
        Time.timeScale = savedTimeScale;
        AbilityInput.ExternalBlock = false;
        if (playerInput != null) playerInput.ActivateInput();
        if (pause != null) pause.CanPause = true;
        IsRunning = false;
    }

    // True while any confirm button is still down.
    private static bool ConfirmHeld()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard != null &&
            (keyboard.spaceKey.isPressed || keyboard.enterKey.isPressed || keyboard.numpadEnterKey.isPressed ||
             keyboard.escapeKey.isPressed))
            return true;

        Gamepad pad = Gamepad.current;
        if (pad != null && (pad.buttonSouth.isPressed || pad.startButton.isPressed))
            return true;

        return Mouse.current != null && Mouse.current.leftButton.isPressed;
    }
}
