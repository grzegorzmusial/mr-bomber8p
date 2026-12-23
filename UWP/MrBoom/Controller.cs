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
        public static List<IController> CreateInputs()
        {
            return new List<IController>()
            {
                new GamepadController(0),
                new GamepadController(1),
                new GamepadController(2),
                new GamepadController(3),
                new GamepadController(4),
                new GamepadController(5),
                new GamepadController(6),
                new GamepadController(7),
                // Input candidates are independent of player slots: first eight joins win.
                new KeyboardController(Keys.W, Keys.S, Keys.A, Keys.D, Keys.LeftControl, Keys.LeftShift),
                new KeyboardController(Keys.Up, Keys.Down, Keys.Left, Keys.Right, Keys.RightControl, Keys.RightShift),
                new KeyboardController(Keys.I, Keys.K, Keys.J, Keys.L, Keys.U, Keys.O),
                new KeyboardController(Keys.T, Keys.G, Keys.F, Keys.H, Keys.R, Keys.Y),
            };
        }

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
        private static readonly PhysicalPad[] slots = new PhysicalPad[MaximumPlayers];
        private static readonly object slotsLock = new object();
        private readonly int index;

        public GamepadController(int index)
        {
            if (index < 0 || index >= MaximumPlayers)
                throw new ArgumentOutOfRangeException(nameof(index));
            this.index = index;
        }

        private static bool SameDevice(WGI.RawGameController first, WGI.RawGameController second)
        {
            if (Equals(first, second)) return true;
            return !string.IsNullOrEmpty(first.NonRoamableId) &&
                first.NonRoamableId == second.NonRoamableId;
        }

        protected override PlayerKeys GetState()
        {
            lock (slotsLock)
            {
                // Enumerate a physical device only once, never both its raw and Gamepad views.
                var connected = new List<WGI.RawGameController>(WGI.RawGameController.RawGameControllers);
                for (int i = 0; i < slots.Length; i++)
                {
                    if (slots[i] == null) continue;
                    var current = connected.Find(p => SameDevice(p, slots[i].Device));
                    if (current == null) slots[i] = null;
                    else if (!Equals(current, slots[i].Device))
                        slots[i] = new PhysicalPad(current, WGI.Gamepad.FromGameController(current));
                }
                foreach (var device in connected)
                {
                    if (Array.Exists(slots, p => p != null && SameDevice(p.Device, device)))
                        continue;
                    var mapped = WGI.Gamepad.FromGameController(device);
                    bool sony = device.HardwareVendorId == 0x054c &&
                        (device.HardwareProductId == 0x0ce6 || device.HardwareProductId == 0x0df2);
                    if (mapped == null && !sony) continue;
                    int freeSlot = Array.IndexOf(slots, null);
                    if (freeSlot < 0) break;
                    slots[freeSlot] = new PhysicalPad(device, mapped);
                }

                try { return slots[index] == null ? 0 : slots[index].Read(); }
                catch (COMException) { return 0; }
                catch (InvalidOperationException) { return 0; }
            }
        }

        private sealed class PhysicalPad
        {
            public readonly WGI.RawGameController Device;
            private readonly WGI.Gamepad mapped;
            private readonly bool[] buttons;
            private readonly WGI.GameControllerSwitchPosition[] switches;
            private readonly double[] axes;

            public PhysicalPad(WGI.RawGameController device, WGI.Gamepad mapped)
            {
                Device = device;
                this.mapped = mapped;
                buttons = new bool[device.ButtonCount];
                switches = new WGI.GameControllerSwitchPosition[device.SwitchCount];
                axes = new double[device.AxisCount];
            }

            public PlayerKeys Read()
            {
                if (mapped != null)
                {
                    var state = mapped.GetCurrentReading();
                    var b = state.Buttons;
                    return Map(state.LeftThumbstickX, state.LeftThumbstickY,
                        (b & WGI.GamepadButtons.DPadUp) != 0, (b & WGI.GamepadButtons.DPadDown) != 0,
                        (b & WGI.GamepadButtons.DPadLeft) != 0, (b & WGI.GamepadButtons.DPadRight) != 0,
                        (b & WGI.GamepadButtons.A) != 0, (b & WGI.GamepadButtons.B) != 0,
                        (b & WGI.GamepadButtons.Menu) != 0,
                        (b & (WGI.GamepadButtons.A | WGI.GamepadButtons.B | WGI.GamepadButtons.X | WGI.GamepadButtons.Y)) != 0);
                }

                // Native DualSense / DualSense Edge HID layout, USB and Bluetooth.
                Device.GetCurrentReading(buttons, switches, axes);
                var hat = switches.Length > 0 ? switches[0] : WGI.GameControllerSwitchPosition.Center;
                bool up = hat == WGI.GameControllerSwitchPosition.Up || hat == WGI.GameControllerSwitchPosition.UpLeft || hat == WGI.GameControllerSwitchPosition.UpRight;
                bool down = hat == WGI.GameControllerSwitchPosition.Down || hat == WGI.GameControllerSwitchPosition.DownLeft || hat == WGI.GameControllerSwitchPosition.DownRight;
                bool left = hat == WGI.GameControllerSwitchPosition.Left || hat == WGI.GameControllerSwitchPosition.UpLeft || hat == WGI.GameControllerSwitchPosition.DownLeft;
                bool right = hat == WGI.GameControllerSwitchPosition.Right || hat == WGI.GameControllerSwitchPosition.UpRight || hat == WGI.GameControllerSwitchPosition.DownRight;
                bool cross = Button(WGI.GameControllerButtonLabel.Cross, 1);
                bool circle = Button(WGI.GameControllerButtonLabel.Circle, 2);
                return Map(axes.Length > 0 ? axes[0] * 2 - 1 : 0,
                    axes.Length > 1 ? 1 - axes[1] * 2 : 0,
                    up, down, left, right, cross, circle,
                    Button(WGI.GameControllerButtonLabel.Options, 9),
                    cross || circle || Button(WGI.GameControllerButtonLabel.Square, 0) || Button(WGI.GameControllerButtonLabel.Triangle, 3));
            }

            private bool Button(WGI.GameControllerButtonLabel label, int fallback)
            {
                for (int i = 0; i < buttons.Length; i++)
                    if (Device.GetButtonLabel(i) == label) return buttons[i];
                return fallback < buttons.Length && buttons[fallback];
            }
        }

        private static PlayerKeys Map(double x, double y, bool up, bool down, bool left, bool right,
            bool bomb, bool remote, bool menu, bool proceed)
        {
            PlayerKeys result = 0;
            if (y > 0.5 || up) result |= PlayerKeys.Up;
            if (y < -0.5 || down) result |= PlayerKeys.Down;
            if (x < -0.5 || left) result |= PlayerKeys.Left;
            if (x > 0.5 || right) result |= PlayerKeys.Right;
            if (bomb) result |= PlayerKeys.Bomb;
            if (remote) result |= PlayerKeys.RcDitonate | PlayerKeys.Back | PlayerKeys.AddBot;
            if (menu) result |= PlayerKeys.Menu;
            if (proceed) result |= PlayerKeys.Continue;
            return result;
        }
    }
}
