using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CookingGame
{
    /// <summary>How one player controls their cook.</summary>
    public enum ControlScheme
    {
        /// <summary>Keyboard, WASD side (Space, E, Q, Left Shift).</summary>
        KeyboardWasd,
        /// <summary>Keyboard, arrow side (Right Shift, Right Ctrl, Slash, Period).</summary>
        KeyboardArrows,
        /// <summary>The whole keyboard moves one cook (used when only one controller exists).</summary>
        KeyboardAll,
        /// <summary>One gamepad, and only that gamepad.</summary>
        Gamepad
    }

    /// <summary>
    /// Which device controls each player, chosen on the join screen (slot 0 = Player 1, slot 1 = Player 2).
    /// Ported from the Wednesday project and made scheme-aware, so the keyboard can count as one or two controls.
    /// While no slot is filled the game keeps its old defaults (see <see cref="CoopBootstrap"/>).
    /// </summary>
    public static class PlayerJoin
    {
        public const int SlotCount = 2;

        private struct Slot
        {
            public bool Filled;
            public ControlScheme Scheme;
            public InputDevice Device;
            public bool Lost;
        }

        private static readonly Slot[] slots = new Slot[SlotCount];
        private static bool subscribed;

        /// <summary>Raised whenever a slot is filled, freed or cleared.</summary>
        public static event Action Changed;
        /// <summary>A joined gamepad was unplugged during play. The argument is the slot.</summary>
        public static event Action<int> DeviceLost;
        /// <summary>A gamepad that was lost came back. The argument is the slot.</summary>
        public static event Action<int> DeviceRestored;

        /// <summary>True when both players have a control.</summary>
        public static bool Ready => slots[0].Filled && slots[1].Filled;

        /// <summary>True when at least one slot is filled.</summary>
        public static bool AnyJoined => slots[0].Filled || slots[1].Filled;

        /// <summary>True when any joined gamepad is currently unplugged.</summary>
        public static bool AnyDeviceLost => slots[0].Lost || slots[1].Lost;

        public static bool IsFilled(int slot) => InRange(slot) && slots[slot].Filled;

        public static ControlScheme SchemeOf(int slot) => InRange(slot) ? slots[slot].Scheme : ControlScheme.KeyboardWasd;

        public static InputDevice DeviceOf(int slot) => InRange(slot) ? slots[slot].Device : null;

        public static Gamepad GamepadOf(int slot) => DeviceOf(slot) as Gamepad;

        public static bool IsDeviceLost(int slot) => InRange(slot) && slots[slot].Lost;

        /// <summary>True when this scheme (keyboard) or this pad is already taken by a slot.</summary>
        public static bool Contains(ControlScheme scheme, InputDevice device)
        {
            for (int i = 0; i < SlotCount; i++)
            {
                if (!slots[i].Filled) continue;
                if (scheme == ControlScheme.Gamepad)
                {
                    if (slots[i].Scheme == ControlScheme.Gamepad && slots[i].Device == device) return true;
                }
                else if (slots[i].Scheme == scheme)
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>True when a keyboard scheme (of any kind) is already taken.</summary>
        public static bool HasKeyboard => IsKeyboardScheme(0) || IsKeyboardScheme(1);

        /// <summary>Puts the device in the first free slot. Returns the slot, or -1 when it is full or already joined.</summary>
        public static int Join(ControlScheme scheme, InputDevice device)
        {
            if (Contains(scheme, device)) return -1;
            for (int i = 0; i < SlotCount; i++)
            {
                if (slots[i].Filled) continue;
                Set(i, scheme, device);
                return i;
            }
            return -1;
        }

        public static void Set(int slot, ControlScheme scheme, InputDevice device)
        {
            if (!InRange(slot)) return;
            slots[slot] = new Slot { Filled = true, Scheme = scheme, Device = device, Lost = false };
            Changed?.Invoke();
        }

        public static void Free(int slot)
        {
            if (!InRange(slot) || !slots[slot].Filled) return;
            slots[slot] = default;
            Changed?.Invoke();
        }

        public static void Clear()
        {
            bool had = AnyJoined;
            slots[0] = default;
            slots[1] = default;
            if (had) Changed?.Invoke();
        }

        /// <summary>Frees every slot whose gamepad is no longer connected. Used on the join screen. Returns how many were freed.</summary>
        public static int ReleaseUnplugged()
        {
            int freed = 0;
            for (int i = 0; i < SlotCount; i++)
            {
                if (!slots[i].Filled || slots[i].Scheme != ControlScheme.Gamepad) continue;
                if (slots[i].Device != null && slots[i].Device.added) continue;
                slots[i] = default;
                freed++;
            }
            if (freed > 0) Changed?.Invoke();
            return freed;
        }

        private static bool IsKeyboardScheme(int slot) =>
            slots[slot].Filled && slots[slot].Scheme != ControlScheme.Gamepad;

        private static bool InRange(int slot) => slot >= 0 && slot < SlotCount;

        // ------------------------------------------------------------------ device changes during play

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset()
        {
            slots[0] = default;
            slots[1] = default;
            Changed = null;
            DeviceLost = null;
            DeviceRestored = null;
            if (!subscribed)
            {
                InputSystem.onDeviceChange += OnDeviceChange;
                subscribed = true;
            }
        }

        private static void OnDeviceChange(InputDevice device, InputDeviceChange change)
        {
            bool gone = change == InputDeviceChange.Removed || change == InputDeviceChange.Disconnected;
            bool back = change == InputDeviceChange.Added || change == InputDeviceChange.Reconnected;
            if (!gone && !back) return;

            // A pad that is plugged back in often arrives as a brand new device object. Hand it to a slot that lost its pad,
            // so the match can go on (the player's controls are re-pointed at it through DeviceRestored).
            if (back && device is Gamepad && !Contains(ControlScheme.Gamepad, device))
            {
                for (int i = 0; i < SlotCount; i++)
                {
                    if (!slots[i].Filled || slots[i].Scheme != ControlScheme.Gamepad || !slots[i].Lost) continue;
                    slots[i].Device = device;
                    slots[i].Lost = false;
                    DeviceRestored?.Invoke(i);
                    return;
                }
            }

            for (int i = 0; i < SlotCount; i++)
            {
                if (!slots[i].Filled || slots[i].Scheme != ControlScheme.Gamepad || slots[i].Device != device) continue;
                if (gone && !slots[i].Lost)
                {
                    slots[i].Lost = true;
                    DeviceLost?.Invoke(i);
                }
                else if (back && slots[i].Lost)
                {
                    slots[i].Lost = false;
                    DeviceRestored?.Invoke(i);
                }
            }
        }
    }
}
