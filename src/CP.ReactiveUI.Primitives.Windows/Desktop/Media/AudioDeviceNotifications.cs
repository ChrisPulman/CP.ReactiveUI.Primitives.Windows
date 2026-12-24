// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using Windows.Win32;
using Windows.Win32.Foundation;

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Media;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Media;
#endif

/// <summary>Copies the device notifications of Windows.</summary>
/// <param name="post">Stores a change.</param>
#if NET
[System.Runtime.InteropServices.Marshalling.GeneratedComClass]
internal sealed unsafe partial class AudioDeviceNotifications(Action<AudioDeviceChange> post) : IAudioDeviceNotifications
#else
internal sealed unsafe class AudioDeviceNotifications(Action<AudioDeviceChange> post) : IAudioDeviceNotifications
#endif
{
    /// <summary>The successful native status.</summary>
    private const int Success = 0;

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int OnDeviceStateChanged(char* deviceId, uint state) =>
        Report(new(AudioDeviceChangeKind.StateChanged, new(deviceId), (AudioDeviceStates)state, null, null));

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int OnDeviceAdded(char* deviceId) => Report(new(AudioDeviceChangeKind.Added, new(deviceId), null, null, null));

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int OnDeviceRemoved(char* deviceId) => Report(new(AudioDeviceChangeKind.Removed, new(deviceId), null, null, null));

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int OnDefaultDeviceChanged(int flow, int role, char* deviceId) =>
        Report(new(AudioDeviceChangeKind.DefaultChanged, deviceId is null ? null : new(deviceId), null, (AudioDeviceKind)flow, (AudioRole)role));

    /// <inheritdoc />
    public int OnPropertyValueChanged(char* deviceId, AudioPropertyKey key) =>
        IsName(key) ? Report(new(AudioDeviceChangeKind.Renamed, new(deviceId), null, null, null)) : Success;

    /// <summary>Determines whether a property is one of the device names.</summary>
    /// <param name="key">The property.</param>
    /// <returns><see langword="true"/> for a name; otherwise, <see langword="false"/>.</returns>
    private static bool IsName(AudioPropertyKey key) =>
        IsSame(key, PInvoke.PKEY_Device_FriendlyName) || IsSame(key, PInvoke.PKEY_Device_DeviceDesc) || IsSame(key, PInvoke.PKEY_DeviceInterface_FriendlyName);

    /// <summary>Compares two property keys.</summary>
    /// <param name="left">The first key.</param>
    /// <param name="right">The second key.</param>
    /// <returns><see langword="true"/> when the keys are equal; otherwise, <see langword="false"/>.</returns>
    private static bool IsSame(AudioPropertyKey left, PROPERTYKEY right) => left.PropertyId == right.pid && left.FormatId == right.fmtid;

    /// <summary>Stores a change.</summary>
    /// <param name="change">The change.</param>
    /// <returns>The native status.</returns>
    private int Report(in AudioDeviceChange change)
    {
        post(change);
        return Success;
    }
}
