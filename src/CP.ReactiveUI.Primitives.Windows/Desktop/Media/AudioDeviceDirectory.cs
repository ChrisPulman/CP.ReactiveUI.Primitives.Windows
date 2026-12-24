// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Media;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Media;
#endif

/// <summary>Reads and observes the list of audio devices.</summary>
/// <param name="api">The Windows audio functions.</param>
internal sealed class AudioDeviceDirectory(IAudioApi api)
{
    /// <summary>Gets the shared device changes.</summary>
    internal IObservable<AudioDeviceChange> Changes { get; } = NativeEventSubscription<AudioDeviceChange>.Share("Audio devices", api.WatchDevices);

    /// <summary>Lists the usable devices of both directions.</summary>
    /// <returns>The devices.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal IReadOnlyList<AudioDevice> GetDevices() => api.GetDevices(null, AudioDeviceStates.Active);

    /// <summary>Lists the devices of one direction.</summary>
    /// <param name="kind">The direction.</param>
    /// <param name="states">The states to include.</param>
    /// <returns>The devices.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal IReadOnlyList<AudioDevice> GetDevices(AudioDeviceKind kind, AudioDeviceStates states) =>
        api.GetDevices(AudioArguments.CheckKind(kind), AudioArguments.CheckStates(states));

    /// <summary>Finds a device by its identifier.</summary>
    /// <param name="deviceId">The device identifier.</param>
    /// <returns>The device, or null when Windows does not know it.</returns>
    internal AudioDevice? Find(string deviceId)
    {
        Throw.IfNullOrWhiteSpace(deviceId, nameof(deviceId));
        return api.FindDevice(new(deviceId, default, default));
    }

    /// <summary>Observes the usable devices of both directions.</summary>
    /// <returns>A stream that starts with the current list.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal IObservable<IReadOnlyList<AudioDevice>> ObserveDevices() =>
        StateSignal.Create(Changes, GetDevices, SequenceComparer<AudioDevice>.Instance);

    /// <summary>Observes the usable devices of one direction.</summary>
    /// <param name="kind">The direction.</param>
    /// <returns>A stream that starts with the current list.</returns>
    internal IObservable<IReadOnlyList<AudioDevice>> ObserveDevices(AudioDeviceKind kind)
    {
        _ = AudioArguments.CheckKind(kind);
        return StateSignal.Create(Changes, () => api.GetDevices(kind, AudioDeviceStates.Active), SequenceComparer<AudioDevice>.Instance);
    }
}
