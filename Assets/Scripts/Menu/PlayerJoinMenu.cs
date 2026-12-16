using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Main menu join: a key press joins the keyboard to the first free slot,
// and a controller button joins that controller to the next free slot.
// Start stays locked until both slots are filled.
// Runs before the EventSystem (order -1000), so the join is known when that same press is turned into a click.
[DefaultExecutionOrder(-2000)]
public class PlayerJoinMenu : MonoBehaviour
{
    private static int lastControllerJoinFrame = -1;

    /// <summary>True in the frame a controller joined, so the same press does not also click a button.</summary>
    public static bool ControllerJoinedThisFrame => lastControllerJoinFrame == Time.frameCount;

    [SerializeField] private TMP_Text[] slotLabels = new TMP_Text[2];
    [SerializeField] private Button startButton;
    [SerializeField] private Color waitingColor = new Color(0.6f, 0.6f, 0.6f, 1f);
    [SerializeField] private Color joinedColor = Color.white;

    private bool changed;

    private void Awake()
    {
        PlayerJoin.Clear();
        changed = true;
        Refresh();
    }

    private int selectStartFrame = -1;

    // The press that joins a device must not also press the selected button. The selection is
    // cleared for that frame (this runs before the EventSystem) and given back on the next one.
    private GameObject selectionToRestore;
    private int restoreSelectionFrame = -1;

    private void SwallowJoinPress()
    {
        lastControllerJoinFrame = Time.frameCount;

        EventSystem events = EventSystem.current;

        if (events == null)
            return;

        if (events.currentSelectedGameObject != null)
        {
            selectionToRestore = events.currentSelectedGameObject;
            events.SetSelectedGameObject(null);
        }

        restoreSelectionFrame = Time.frameCount + 1;
    }

    private void Update()
    {
        if (restoreSelectionFrame >= 0 && Time.frameCount >= restoreSelectionFrame)
        {
            restoreSelectionFrame = -1;

            if (selectionToRestore != null && selectionToRestore.activeInHierarchy &&
                EventSystem.current != null && EventSystem.current.currentSelectedGameObject == null)
            {
                EventSystem.current.SetSelectedGameObject(selectionToRestore);
            }

            selectionToRestore = null;
        }

        if (selectStartFrame >= 0 && Time.frameCount >= selectStartFrame)
        {
            selectStartFrame = -1;

            if (startButton != null && startButton.interactable && EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(startButton.gameObject);
        }

        // Free a slot whose device was unplugged, so someone else can take it.
        for (int slot = 0; slot < 2; slot++)
        {
            InputDevice device = PlayerJoin.Get(slot);
            if (device != null && !device.added)
            {
                PlayerJoin.Set(slot, null);
                changed = true;
            }
        }

        if (!PlayerJoin.Ready)
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && !PlayerJoin.HasKeyboard && keyboard.anyKey.wasPressedThisFrame)
                TryJoin(keyboard);

            foreach (Gamepad pad in Gamepad.all)
            {
                if (!PlayerJoin.Contains(pad) && PressedThisFrame(pad))
                    TryJoin(pad);
            }
        }

        if (changed)
            Refresh();
    }

    private void TryJoin(InputDevice device)
    {
        for (int slot = 0; slot < 2; slot++)
        {
            if (PlayerJoin.Get(slot) == null)
            {
                PlayerJoin.Set(slot, device);
                changed = true;
                SwallowJoinPress();
                return;
            }
        }
    }

    private void Refresh()
    {
        changed = false;

        for (int slot = 0; slot < slotLabels.Length; slot++)
        {
            if (slotLabels[slot] == null)
                continue;

            InputDevice device = PlayerJoin.Get(slot);
            string playerName = "P" + (slot + 1);

            if (device == null)
            {
                slotLabels[slot].text = playerName + ": press a key or a button";
                slotLabels[slot].color = waitingColor;
            }
            else if (device is Keyboard)
            {
                slotLabels[slot].text = playerName + ": Keyboard";
                slotLabels[slot].color = joinedColor;
            }
            else
            {
                slotLabels[slot].text = playerName + ": Controller";
                slotLabels[slot].color = joinedColor;
            }
        }

        if (startButton != null)
        {
            bool wasReady = startButton.interactable;
            startButton.interactable = PlayerJoin.Ready;

            // With a controller, jump to START once both players are in. Done in a later frame,
            // so the press that joined the second player does not also press START.
            if (PlayerJoin.Ready && !wasReady && ControllerInputModeTracker.IsControllerMode)
                selectStartFrame = Time.frameCount + 1;
        }
    }

    private static bool PressedThisFrame(Gamepad pad)
    {
        return pad.buttonSouth.wasPressedThisFrame ||
               pad.buttonEast.wasPressedThisFrame ||
               pad.buttonNorth.wasPressedThisFrame ||
               pad.buttonWest.wasPressedThisFrame ||
               pad.startButton.wasPressedThisFrame;
    }
}
