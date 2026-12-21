// Copyright (c) Timofei Zhakov. All rights reserved.

using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using WGI = Windows.Gaming.Input;
using Microsoft.Xna.Framework.Input;

namespace MrBoom
{
    [Flags]
    public enum PlayerKeys
    {
        Up = 0x001,
        Down = 0x002,
        Left = 0x004,
        Right = 0x008,
        Bomb = 0x010,
        RcDitonate = 0x020,
        StartGame = 0x040,
        Continue = 0x080,
        Menu = 0x100,
        Back = 0x200,
        AddBot = 0x400
    }

    public static class Controller
    {
        public static bool IsKeyDown(IEnumerable<IController> controllers, PlayerKeys key)
        {
            foreach (IController controller in controllers)
            {
                if (controller.IsKeyDown(key))
                {
                    return true;
                }
            }

            return false;
        }

        public static void Reset(IEnumerable<IController> controllers)
        {
            foreach (IController controller in controllers)
            {
                controller.Reset();
            }
        }
    }

    public interface IController
    {
        bool IsKeyDown(PlayerKeys key);

        void Reset();
        void Update();
    }

    public abstract class AbstractController : IController
    {
        private PlayerKeys state;
        private PlayerKeys mask;

        public AbstractController()
        {
        }

        public bool IsKeyDown(PlayerKeys key)
        {
            return state.HasFlag(key);
        }

        public void Reset()
        {
            mask = ~GetState();
        }

        public void Update()
        {
            var newState = GetState();

            mask |= ~newState;

            state = newState & mask;
        }

        protected abstract PlayerKeys GetState();
    }

    public class KeyboardController : AbstractController
    {
        readonly Keys KeyUp;
        readonly Keys KeyDown;
        readonly Keys KeyLeft;
        readonly Keys KeyRight;
        readonly Keys KeyBomb;
        readonly Keys KeyRcDitonate;

        public KeyboardController(Keys keyUp, Keys keyDown, Keys keyLeft,
            Keys keyRight, Keys keyBomb, Keys keyRcDitonate)
        {
            KeyUp = keyUp;
            KeyDown = keyDown;
            KeyLeft = keyLeft;
            KeyRight = keyRight;
            KeyBomb = keyBomb;
            KeyRcDitonate = keyRcDitonate;
        }

        protected override PlayerKeys GetState()
        {
            PlayerKeys result = 0;

            var keyboardState = Keyboard.GetState();

            if (keyboardState.IsKeyDown(KeyUp)) result |= PlayerKeys.Up;
            if (keyboardState.IsKeyDown(KeyDown)) result |= PlayerKeys.Down;
            if (keyboardState.IsKeyDown(KeyLeft)) result |= PlayerKeys.Left;
            if (keyboardState.IsKeyDown(KeyRight)) result |= PlayerKeys.Right;
            if (keyboardState.IsKeyDown(KeyBomb)) result |= PlayerKeys.Bomb;
            if (keyboardState.IsKeyDown(KeyRcDitonate)) result |= PlayerKeys.RcDitonate;
            if (keyboardState.IsKeyDown(Keys.Enter)) result |= PlayerKeys.StartGame;
            if (keyboardState.IsKeyDown(Keys.Escape)) result |= PlayerKeys.Menu | PlayerKeys.Back;
            if (keyboardState.IsKeyDown(Keys.B)) result |= PlayerKeys.AddBot;
            if (keyboardState.GetPressedKeyCount() > 0) result |= PlayerKeys.Continue;

            return result;
        }
    }

    public class GamepadController : AbstractController
    {
        public const int MaximumPlayers = 8;
        private static readonly WGI.Gamepad[] slots = new WGI.Gamepad[MaximumPlayers];
        private static readonly object slotsLock = new object();
        private readonly int index;
        private const double DeadZone = 0.5;

        public GamepadController(int index)
        {
            if (index < 0 || index >= MaximumPlayers)
                throw new ArgumentOutOfRangeException(nameof(index));
            this.index = index;
        }

        private bool TryGetReading(out WGI.GamepadReading reading)
        {
            lock (slotsLock)
            {
                // Keep connected devices in their slots even when the OS list is reordered.
                // Removing one pad must not move any of the other seven players.
                var connected = new List<WGI.Gamepad>(WGI.Gamepad.Gamepads);
                for (int i = 0; i < slots.Length; i++)
                {
                    if (slots[i] != null && !connected.Contains(slots[i]))
                        slots[i] = null;
                }
                foreach (var gamepad in connected)
                {
                    if (Array.IndexOf(slots, gamepad) >= 0)
                        continue;
                    int freeSlot = Array.IndexOf(slots, null);
                    if (freeSlot < 0)
                        break;
                    slots[freeSlot] = gamepad;
                }

                reading = default(WGI.GamepadReading);
                var device = slots[index];
                if (device == null)
                    return false;
                try
                {
                    // Read Windows.Gaming.Input directly: no XInput player indices.
                    reading = device.GetCurrentReading();
                    return true;
                }
                catch (COMException)
                {
                    // A device can disappear between enumeration and polling.
                    return false;
                }
                catch (InvalidOperationException)
                {
                    return false;
                }
            }
        }

        protected override PlayerKeys GetState()
        {
            if (!TryGetReading(out var state))
                return 0;

            PlayerKeys result = 0;
            var buttons = state.Buttons;
            if (state.LeftThumbstickY > DeadZone || (buttons & WGI.GamepadButtons.DPadUp) != 0)
                result |= PlayerKeys.Up;
            if (state.LeftThumbstickY < -DeadZone || (buttons & WGI.GamepadButtons.DPadDown) != 0)
                result |= PlayerKeys.Down;
            if (state.LeftThumbstickX < -DeadZone || (buttons & WGI.GamepadButtons.DPadLeft) != 0)
                result |= PlayerKeys.Left;
            if (state.LeftThumbstickX > DeadZone || (buttons & WGI.GamepadButtons.DPadRight) != 0)
                result |= PlayerKeys.Right;
            if ((buttons & WGI.GamepadButtons.A) != 0)
                result |= PlayerKeys.Bomb;
            if ((buttons & WGI.GamepadButtons.B) != 0)
                result |= PlayerKeys.RcDitonate | PlayerKeys.Back | PlayerKeys.AddBot;
            if ((buttons & WGI.GamepadButtons.Menu) != 0)
                result |= PlayerKeys.Menu;
            if ((buttons & (WGI.GamepadButtons.A | WGI.GamepadButtons.B |
                            WGI.GamepadButtons.X | WGI.GamepadButtons.Y)) != 0)
                result |= PlayerKeys.Continue;
            return result;
        }
    }
}
