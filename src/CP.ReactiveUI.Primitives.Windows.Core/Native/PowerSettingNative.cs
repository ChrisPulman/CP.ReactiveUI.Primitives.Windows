// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using Windows.Win32;
using Windows.Win32.System.Power;
using Windows.Win32.UI.WindowsAndMessaging;

namespace CP.ReactiveUI.Primitives.Windows.Native;

/// <summary>Provides access to native window power setting notifications.</summary>
internal static class PowerSettingNative
{
    /// <summary>Registers a window for changes to a power setting.</summary>
    /// <param name="window">The recipient window.</param>
    /// <param name="setting">The power setting identifier.</param>
    /// <returns>The notification handle, or zero if registration fails.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static unsafe nint Register(nint window, Guid setting) =>
        PInvoke.RegisterPowerSettingNotification(new(window), &setting, REGISTER_NOTIFICATION_FLAGS.DEVICE_NOTIFY_WINDOW_HANDLE).Value;

    /// <summary>Unregisters an acquired notification handle.</summary>
    /// <param name="registration">The notification handle.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static void Unregister(nint registration) =>
        _ = PInvoke.UnregisterPowerSettingNotification(new(registration));

    /// <summary>Copies a DWORD payload from a live power setting notification.</summary>
    /// <param name="address">The address valid for the current window message.</param>
    /// <param name="setting">The power setting identifier.</param>
    /// <param name="value">The copied setting value.</param>
    /// <returns>Whether the notification contains a DWORD.</returns>
    internal static unsafe bool TryReadValue(nint address, out Guid setting, out uint value)
    {
        var data = (POWERBROADCAST_SETTING*)address;
        if (address == 0 || data->DataLength != sizeof(uint))
        {
            setting = default;
            value = default;
            return false;
        }

        setting = data->PowerSetting;
        value = *(uint*)&data->Data;
        return true;
    }
}
