// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Media;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Media;
#endif

#if NET
/// <summary>Receives the audio device notifications of Windows (IMMNotificationClient). Every method returns immediately.</summary>
[GeneratedComInterface]
[Guid(InterfaceId)]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal unsafe partial interface IAudioDeviceNotifications
#else
/// <summary>Receives the audio device notifications of Windows (IMMNotificationClient). Every method returns immediately.</summary>
[ComImport]
[Guid(InterfaceId)]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal unsafe interface IAudioDeviceNotifications
#endif
{
    /// <summary>The interface identifier.</summary>
    internal const string InterfaceId = "7991EEC9-7E89-4D85-8390-6C703CEC60C0";

    /// <summary>Reports a new device state.</summary>
    /// <param name="deviceId">The device identifier.</param>
    /// <param name="state">The new state.</param>
    /// <returns>The native status.</returns>
    [PreserveSig]
    int OnDeviceStateChanged(char* deviceId, uint state);

    /// <summary>Reports a new device.</summary>
    /// <param name="deviceId">The device identifier.</param>
    /// <returns>The native status.</returns>
    [PreserveSig]
    int OnDeviceAdded(char* deviceId);

    /// <summary>Reports a removed device.</summary>
    /// <param name="deviceId">The device identifier.</param>
    /// <returns>The native status.</returns>
    [PreserveSig]
    int OnDeviceRemoved(char* deviceId);

    /// <summary>Reports a new default device.</summary>
    /// <param name="flow">The direction.</param>
    /// <param name="role">The role.</param>
    /// <param name="deviceId">The device identifier, or null when there is none.</param>
    /// <returns>The native status.</returns>
    [PreserveSig]
    int OnDefaultDeviceChanged(int flow, int role, char* deviceId);

    /// <summary>Reports a changed device property.</summary>
    /// <param name="deviceId">The device identifier.</param>
    /// <param name="key">The property.</param>
    /// <returns>The native status.</returns>
    [PreserveSig]
    int OnPropertyValueChanged(char* deviceId, AudioPropertyKey key);
}
