// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Media;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Media;
#endif

/// <summary>
/// Lists the audio devices and reports their changes. It needs no special rights, no window and no message loop. A computer without
/// audio devices, or without a running audio service, has an empty list.
/// </summary>
public static class AudioDevices
{
    /// <summary>The process-wide device directory.</summary>
    private static readonly AudioDeviceDirectory Directory = new(WindowsAudioApi.Instance);

    /// <summary>Gets the usable playback and recording devices.</summary>
    /// <returns>The active devices, or an empty list when there are none.</returns>
    /// <exception cref="NativeWin32Exception">Windows cannot read the devices.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static IReadOnlyList<AudioDevice> GetDevices() => Directory.GetDevices();

    /// <summary>Gets the usable devices of one direction.</summary>
    /// <param name="kind">Whether to list playback or recording devices.</param>
    /// <returns>The active devices, or an empty list when there are none.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="kind"/> is not defined.</exception>
    /// <exception cref="NativeWin32Exception">Windows cannot read the devices.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static IReadOnlyList<AudioDevice> GetDevices(AudioDeviceKind kind) => Directory.GetDevices(kind, AudioDeviceStates.Active);

    /// <summary>Gets the devices of one direction that are in one of the requested states.</summary>
    /// <param name="kind">Whether to list playback or recording devices.</param>
    /// <param name="states">The states to include.</param>
    /// <returns>The matching devices, or an empty list when there are none.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="kind"/> is not defined, or <paramref name="states"/> contains no state or an unknown one.</exception>
    /// <exception cref="NativeWin32Exception">Windows cannot read the devices.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static IReadOnlyList<AudioDevice> GetDevices(AudioDeviceKind kind, AudioDeviceStates states) => Directory.GetDevices(kind, states);

    /// <summary>Finds a device by its identifier, in any state.</summary>
    /// <param name="deviceId">The value of <see cref="AudioDevice.Id"/>.</param>
    /// <returns>The device, or null when Windows does not know it.</returns>
    /// <exception cref="ArgumentException"><paramref name="deviceId"/> is empty.</exception>
    /// <exception cref="NativeWin32Exception">Windows cannot read the device.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static AudioDevice? Find(string deviceId) => Directory.Find(deviceId);

    /// <summary>
    /// Observes single device changes on a thread that belongs to the stream. A headset that Windows already knows is a state change
    /// when the user plugs it in, not an addition.
    /// </summary>
    /// <returns>A shared stream without an initial value. A failed registration is an error of the stream.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static IObservable<AudioDeviceChange> ObserveChanges() => Directory.Changes;

    /// <summary>Observes the usable playback and recording devices.</summary>
    /// <returns>
    /// A stream that starts with the current list and continues with a new list after each change. The first list arrives while the
    /// subscription is created, and later lists arrive on a thread that belongs to the stream.
    /// </returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static IObservable<IReadOnlyList<AudioDevice>> ObserveDevices() => Directory.ObserveDevices();

    /// <summary>Observes the usable devices of one direction.</summary>
    /// <param name="kind">Whether to list playback or recording devices.</param>
    /// <returns>
    /// A stream that starts with the current list and continues with a new list after each change. The first list arrives while the
    /// subscription is created, and later lists arrive on a thread that belongs to the stream.
    /// </returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="kind"/> is not defined.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static IObservable<IReadOnlyList<AudioDevice>> ObserveDevices(AudioDeviceKind kind) => Directory.ObserveDevices(kind);
}
