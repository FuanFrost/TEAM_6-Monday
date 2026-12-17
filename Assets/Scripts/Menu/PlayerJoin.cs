using UnityEngine.InputSystem;

// Which device controls each player, chosen on the main menu (slot 0 = Player 1, slot 1 = Player 2).
// Until both players have joined, Player keeps the old setup: keyboard for both, gamepad by index.
// Once both have joined, a lone keyboard player may use WASD, the arrows and Space (see Player.HandleInput).
public static class PlayerJoin
{
    private static readonly InputDevice[] devices = new InputDevice[2];

    public static bool Ready => devices[0] != null && devices[1] != null;

    public static bool HasKeyboard => devices[0] is Keyboard || devices[1] is Keyboard;

    public static bool Contains(InputDevice device) => devices[0] == device || devices[1] == device;

    public static InputDevice Get(int slot) => devices[slot];

    public static void Set(int slot, InputDevice device) => devices[slot] = device;

    public static void Clear()
    {
        devices[0] = null;
        devices[1] = null;
    }

    public static bool UsesKeyboard(int playerNumber)
    {
        if (!Ready)
            return true;

        return devices[playerNumber - 1] is Keyboard;
    }

    public static Gamepad GamepadFor(int playerNumber)
    {
        if (!Ready)
        {
            int index = playerNumber - 1;
            return index < Gamepad.all.Count ? Gamepad.all[index] : null;
        }

        return devices[playerNumber - 1] as Gamepad;
    }
}
