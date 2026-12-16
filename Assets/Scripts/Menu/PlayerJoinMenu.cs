using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Main menu join: a key press joins the keyboard to the first free slot,
// and a controller button joins that controller to the next free slot.
// Start stays locked until both slots are filled.
public class PlayerJoinMenu : MonoBehaviour
{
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

    private void Update()
    {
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
            startButton.interactable = PlayerJoin.Ready;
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
