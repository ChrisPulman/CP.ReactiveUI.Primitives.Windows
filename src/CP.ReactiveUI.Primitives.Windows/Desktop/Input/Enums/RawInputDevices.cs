// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Enums;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Input.Enums;
#endif
/// <summary>This is used for mapping a device to Usage Page and Usage, to register for RawInput.</summary>
public enum RawInputDevices
{
    /// <summary>Pointer UsagePage: 0x01 Usage: 0x01 Hardware ID: HID_DEVICE_SYSTEM_MOUSE.</summary>
    Pointer = 0,
    /// <summary>Mouse UsagePage: 0x01 Usage: 0x02 Hardware ID: HID_DEVICE_SYSTEM_MOUSE.</summary>
    Mouse = 1,
    /// <summary>Pointer UsagePage: 0x01 Usage: 0x04 Hardware ID: HID_DEVICE_SYSTEM_GAME.</summary>
    Joystick = 2,
    /// <summary>Pointer UsagePage: 0x01 Usage: 0x05 Hardware ID: HID_DEVICE_SYSTEM_GAME.</summary>
    GamePad = 3,
    /// <summary>Pointer UsagePage: 0x01 Usage: 0x06 Hardware ID: HID_DEVICE_SYSTEM_KEYBOARD.</summary>
    Keyboard = 4,
    /// <summary>Pointer UsagePage: 0x01 Usage: 0x07 Hardware ID: HID_DEVICE_SYSTEM_KEYBOARD.</summary>
    Keypad = 5,
    /// <summary>Pointer UsagePage: 0x01 Usage: 0x80 Hardware ID: HID_DEVICE_SYSTEM_CONTROL.</summary>
    SystemControl = 6,
    /// <summary>Pointer UsagePage: 0x0C Usage: 0x01 Hardware ID: HID_DEVICE_SYSTEM_CONSUMER.</summary>
    ConsumerAudioControl = 7,
}
