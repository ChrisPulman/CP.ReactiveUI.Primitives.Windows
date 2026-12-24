// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

using Windows.Win32.UI.Input.KeyboardAndMouse;
using Windows.Win32.UI.Input.XboxController;
using PInvoke = Windows.Win32.PInvoke;
using PointerType = Windows.Win32.UI.WindowsAndMessaging.POINTER_INPUT_TYPE;
#if REACTIVE_TEST_SHIM
using CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Controllers;
using CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Pointers;
#else
using CP.ReactiveUI.Primitives.Windows.Desktop.Input.Controllers;
using CP.ReactiveUI.Primitives.Windows.Desktop.Input.Pointers;
#endif

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Checks that the enumerations for input have the values of Windows.</summary>
public sealed class InputNativeConstantTests
{
    /// <summary>Checks the modifier keys of hot keys.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task HotKeyModifiers_HaveTheNativeValuesAsync()
    {
        (long Value, long Native)[] pairs =
        [
            ((long)HotKeyModifiers.Alt, (long)HOT_KEY_MODIFIERS.MOD_ALT),
            ((long)HotKeyModifiers.Control, (long)HOT_KEY_MODIFIERS.MOD_CONTROL),
            ((long)HotKeyModifiers.Shift, (long)HOT_KEY_MODIFIERS.MOD_SHIFT),
            ((long)HotKeyModifiers.Windows, (long)HOT_KEY_MODIFIERS.MOD_WIN),
            (new HotKeyRequest(default, AllowRepeat: false).NativeModifiers, (long)HOT_KEY_MODIFIERS.MOD_NOREPEAT),
        ];

        await Assert.That(FindDifferences(pairs)).IsEmpty();
    }

    /// <summary>Checks the devices and the pen buttons of pointers.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task PointerValues_HaveTheNativeValuesAsync()
    {
        (long Value, long Native)[] pairs =
        [
            ((long)PointerDeviceKind.Touch, (long)PointerType.PT_TOUCH),
            ((long)PointerDeviceKind.Pen, (long)PointerType.PT_PEN),
            ((long)PointerDeviceKind.Mouse, (long)PointerType.PT_MOUSE),
            ((long)PointerDeviceKind.Touchpad, (long)PointerType.PT_TOUCHPAD),
            ((long)PenButtons.Barrel, PInvoke.PEN_FLAG_BARREL),
            ((long)PenButtons.Inverted, PInvoke.PEN_FLAG_INVERTED),
            ((long)PenButtons.Eraser, PInvoke.PEN_FLAG_ERASER),
        ];

        await Assert.That(FindDifferences(pairs)).IsEmpty();
    }

    /// <summary>Checks the buttons and the battery values of game controllers.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task GameControllerValues_HaveTheNativeValuesAsync()
    {
        (long Value, long Native)[] pairs =
        [
            ((long)GameControllerButtons.DPadUp, (long)XINPUT_GAMEPAD_BUTTON_FLAGS.XINPUT_GAMEPAD_DPAD_UP),
            ((long)GameControllerButtons.DPadDown, (long)XINPUT_GAMEPAD_BUTTON_FLAGS.XINPUT_GAMEPAD_DPAD_DOWN),
            ((long)GameControllerButtons.DPadLeft, (long)XINPUT_GAMEPAD_BUTTON_FLAGS.XINPUT_GAMEPAD_DPAD_LEFT),
            ((long)GameControllerButtons.DPadRight, (long)XINPUT_GAMEPAD_BUTTON_FLAGS.XINPUT_GAMEPAD_DPAD_RIGHT),
            ((long)GameControllerButtons.Start, (long)XINPUT_GAMEPAD_BUTTON_FLAGS.XINPUT_GAMEPAD_START),
            ((long)GameControllerButtons.Back, (long)XINPUT_GAMEPAD_BUTTON_FLAGS.XINPUT_GAMEPAD_BACK),
            ((long)GameControllerButtons.LeftStick, (long)XINPUT_GAMEPAD_BUTTON_FLAGS.XINPUT_GAMEPAD_LEFT_THUMB),
            ((long)GameControllerButtons.RightStick, (long)XINPUT_GAMEPAD_BUTTON_FLAGS.XINPUT_GAMEPAD_RIGHT_THUMB),
            ((long)GameControllerButtons.LeftShoulder, (long)XINPUT_GAMEPAD_BUTTON_FLAGS.XINPUT_GAMEPAD_LEFT_SHOULDER),
            ((long)GameControllerButtons.RightShoulder, (long)XINPUT_GAMEPAD_BUTTON_FLAGS.XINPUT_GAMEPAD_RIGHT_SHOULDER),
            ((long)GameControllerButtons.A, (long)XINPUT_GAMEPAD_BUTTON_FLAGS.XINPUT_GAMEPAD_A),
            ((long)GameControllerButtons.B, (long)XINPUT_GAMEPAD_BUTTON_FLAGS.XINPUT_GAMEPAD_B),
            ((long)GameControllerButtons.X, (long)XINPUT_GAMEPAD_BUTTON_FLAGS.XINPUT_GAMEPAD_X),
            ((long)GameControllerButtons.Y, (long)XINPUT_GAMEPAD_BUTTON_FLAGS.XINPUT_GAMEPAD_Y),
            ((long)GameControllerBatteryType.Disconnected, (long)BATTERY_TYPE.BATTERY_TYPE_DISCONNECTED),
            ((long)GameControllerBatteryType.Wired, (long)BATTERY_TYPE.BATTERY_TYPE_WIRED),
            ((long)GameControllerBatteryType.Alkaline, (long)BATTERY_TYPE.BATTERY_TYPE_ALKALINE),
            ((long)GameControllerBatteryType.NickelMetalHydride, (long)BATTERY_TYPE.BATTERY_TYPE_NIMH),
            ((long)GameControllerBatteryType.Unknown, (long)BATTERY_TYPE.BATTERY_TYPE_UNKNOWN),
            ((long)GameControllerBatteryLevel.Empty, (long)BATTERY_LEVEL.BATTERY_LEVEL_EMPTY),
            ((long)GameControllerBatteryLevel.Low, (long)BATTERY_LEVEL.BATTERY_LEVEL_LOW),
            ((long)GameControllerBatteryLevel.Medium, (long)BATTERY_LEVEL.BATTERY_LEVEL_MEDIUM),
            ((long)GameControllerBatteryLevel.Full, (long)BATTERY_LEVEL.BATTERY_LEVEL_FULL),
        ];

        await Assert.That(FindDifferences(pairs)).IsEmpty();
    }

    /// <summary>Checks the application commands against the numbers in the documentation of WM_APPCOMMAND.</summary>
    /// <param name="command">The command.</param>
    /// <param name="expected">The documented number.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments((int)AppCommand.BrowserBackward, 1)]
    [Arguments((int)AppCommand.BrowserHome, 7)]
    [Arguments((int)AppCommand.VolumeMute, 8)]
    [Arguments((int)AppCommand.MediaPlayPause, 14)]
    [Arguments((int)AppCommand.LaunchApp2, 18)]
    [Arguments((int)AppCommand.TrebleUp, 23)]
    [Arguments((int)AppCommand.MicrophoneVolumeUp, 26)]
    [Arguments((int)AppCommand.Help, 27)]
    [Arguments((int)AppCommand.Paste, 38)]
    [Arguments((int)AppCommand.SpellCheck, 42)]
    [Arguments((int)AppCommand.CorrectionList, 45)]
    [Arguments((int)AppCommand.MediaChannelDown, 52)]
    public async Task AppCommand_HasTheDocumentedValueAsync(int command, int expected) =>
        await Assert.That(command).IsEqualTo(expected);

    /// <summary>Finds the pairs with two different values.</summary>
    /// <param name="pairs">The values of the library and of Windows.</param>
    /// <returns>The pairs with different values.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static (long Value, long Native)[] FindDifferences((long Value, long Native)[] pairs) =>
        Array.FindAll(pairs, static pair => pair.Value != pair.Native);
}
