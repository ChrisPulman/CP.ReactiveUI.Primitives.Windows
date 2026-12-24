// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Replaces the audio hardware with values that the test sets.</summary>
internal sealed class FakeAudioApi : IAudioApi
{
    /// <summary>Gets or sets the devices.</summary>
    internal IReadOnlyList<AudioDevice> Devices { get; set; } = [];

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

    /// <summary>Creates a device.</summary>
    /// <param name="id">The identifier.</param>
    /// <returns>The device.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static AudioDevice CreateDevice(string id) =>
        new(id, "Speakers (Card)", "Speakers", "Card", AudioDeviceKind.Output, AudioDeviceStates.Active, AudioFormFactor.Speakers);
}
