// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

using Windows.Win32;
using Windows.Win32.UI.Input.XboxController;

namespace CP.ReactiveUI.Primitives.Windows.Native;

/// <summary>Provides access to XInput 1.4, which is a part of Windows since Windows 8.</summary>
internal static class GameControllerNative
{
    /// <summary>Reads the state of a controller.</summary>
    /// <param name="index">The controller, from 0 to 3.</param>
    /// <returns>The Windows error code and the state.</returns>
    internal static (uint Error, XINPUT_STATE State) GetState(uint index) => (PInvoke.XInputGetState(index, out var state), state);

    /// <summary>Sets the speed of the motors.</summary>
    /// <param name="index">The controller, from 0 to 3.</param>
    /// <param name="vibration">The speeds.</param>
    /// <returns>The Windows error code.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static uint SetState(uint index, XINPUT_VIBRATION vibration) => PInvoke.XInputSetState(index, in vibration);

    /// <summary>Reads the battery of a controller.</summary>
    /// <param name="index">The controller, from 0 to 3.</param>
    /// <returns>The Windows error code and the battery.</returns>
    internal static (uint Error, XINPUT_BATTERY_INFORMATION Battery) GetBattery(uint index) =>
        (PInvoke.XInputGetBatteryInformation(index, BATTERY_DEVTYPE.BATTERY_DEVTYPE_GAMEPAD, out var battery), battery);
}
