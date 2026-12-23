# Eight players: Xbox, DualSense and keyboard

Press A on Xbox, Cross on DualSense, or the join/bomb key of a keyboard layout.
Type or edit the player name and press Enter (or choose Save and join).
Each successful join takes one of eight player places, regardless of input type.
One controller or keyboard layout belongs to one player. Bots also use a place.

Examples: 6 Xbox + 2 DualSense; 3 Xbox + 3 DualSense + 2 keyboard layouts;
8 gamepads; or 4 gamepads + 4 keyboard layouts. Players join one at a time.

Gamepads: left stick or D-pad moves; A/Cross drops bombs and joins;
B/Circle operates remote bombs; Menu/Options opens the menu.

| Keyboard layout | Up / Down / Left / Right | Join / bomb | Remote bomb |
|---|---|---|---|
| 1 | W / S / A / D | Left Ctrl | Left Shift |
| 2 | Arrow keys | Right Ctrl | Right Shift |
| 3 | I / K / J / L | U | O |
| 4 | T / G / F / H | R | Y |

Enter starts the game outside name entry. Escape opens/closes the menu; B adds a bot.
There are four keyboard layouts. All keyboards share the Windows keyboard state:
use different layouts for different players, not the same keys on different keyboards.
Many keyboards cannot register many simultaneous keys; that is a hardware limitation.

Xbox input uses Windows.Gaming.Input, without the four-slot XInput interface.
Native DualSense and DualSense Edge use the mapped Windows gamepad view when
available, otherwise their Sony raw HID layout (VID 054c, PID 0ce6 / 0df2).
Connect by USB or pair normally with Windows. No Xbox emulation is needed.

Only RawGameController enumerates devices; the mapped Gamepad view is used solely
to read that same device. Matching NonRoamableId values are deduplicated. Unplugging
one device does not shift the others. A newly connected pad fills a free pad slot.
If external tools create a separate virtual Xbox device, Windows gives it a separate
identity; the game cannot reliably associate it with the original physical pad.
Use native input without DS4Windows/Steam Input virtual-controller emulation to avoid
that extra device. The game does not guess based on matching button presses.

Automated simulations cover mixed input, duplicate Windows device identities,
simultaneous input and disconnect/reordering. A physical eight-device test is still
required, particularly for DualSense USB/Bluetooth driver mappings.
