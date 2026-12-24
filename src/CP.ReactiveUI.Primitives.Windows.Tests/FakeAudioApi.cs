// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
#if REACTIVE_TEST_SHIM
using CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring;
#else
using CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring;
#endif

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Replaces the audio hardware with values that the test sets.</summary>
internal sealed class FakeAudioApi : IAudioApi
{
    /// <summary>Gets or sets the devices.</summary>
    internal IReadOnlyList<AudioDevice> Devices { get; set; } = [];

    /// <summary>Gets or sets the volume, or null when there is no usable device. The test replaces it while the delivery thread may read it.</summary>
    internal AudioVolume? Volume
    {
        get
        {
            lock (VolumeEvents)
            {
                return field;
            }
        }

        set
        {
            lock (VolumeEvents)
            {
                field = value;
            }
        }
    }

    /// <summary>Gets or sets the sessions.</summary>
    internal IReadOnlyList<AudioSession> Sessions { get; set; } = [];

    /// <summary>Gets the number of reads of the sessions.</summary>
    internal int SessionReads { get; private set; }

    /// <summary>Gets the device and volume notifications of a target.</summary>
    internal FakeNativeEvents<AudioDeviceChange?> VolumeEvents { get; } = new();

    /// <summary>Gets the calls with their arguments.</summary>
    internal List<string> Calls { get; } = [];

    /// <summary>Gets the device notifications.</summary>
    internal FakeNativeEvents<AudioDeviceChange> DeviceEvents { get; } = new();

    /// <inheritdoc />
    public IReadOnlyList<AudioDevice> GetDevices(AudioDeviceKind? kind, AudioDeviceStates states)
    {
        Calls.Add($"{nameof(GetDevices)} {kind} {states}");
        return Devices;
    }

    /// <inheritdoc />
    public AudioDevice? FindDevice(AudioSelection selection)
    {
        Calls.Add($"{nameof(FindDevice)} {selection}");
        return Devices.Count == 0 ? null : Devices[0];
    }

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public INativeEventSource<AudioDeviceChange> WatchDevices(Action<AudioDeviceChange> post) => DeviceEvents.Open(post);

    /// <inheritdoc />
    public AudioVolume? ReadVolume(AudioSelection selection)
    {
        Calls.Add($"{nameof(ReadVolume)} {selection}");
        return Volume;
    }

    /// <inheritdoc />
    public bool ChangeVolume(AudioSelection selection, AudioVolumeChange change)
    {
        Calls.Add($"{nameof(ChangeVolume)} {selection} {change}");
        return Volume is not null;
    }

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public INativeEventSource<AudioDeviceChange?> WatchVolume(AudioSelection selection, Action<AudioDeviceChange?> post) => VolumeEvents.Open(post);

    /// <inheritdoc />
    public IReadOnlyList<AudioSession> GetSessions(AudioSelection selection)
    {
        SessionReads++;
        return Sessions;
    }

    /// <inheritdoc />
    public bool ChangeSession(AudioSelection selection, string sessionId, AudioVolumeChange change)
    {
        Calls.Add($"{nameof(ChangeSession)} {selection} {sessionId} {change}");
        return Sessions[0].Id == sessionId;
    }

    /// <inheritdoc />
    public ISystemSampler<float?> OpenPeakMeter(AudioSelection selection)
    {
        Calls.Add($"{nameof(OpenPeakMeter)} {selection}");
        return new DelegateSampler<float?>(() => Volume?.Level);
    }

    /// <summary>Creates a device.</summary>
    /// <param name="id">The identifier.</param>
    /// <returns>The device.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static AudioDevice CreateDevice(string id) =>
        new(id, "Speakers (Card)", "Speakers", "Card", AudioDeviceKind.Output, AudioDeviceStates.Active, AudioFormFactor.Speakers);
}
