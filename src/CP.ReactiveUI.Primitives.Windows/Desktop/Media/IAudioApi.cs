// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Media;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Media;
#endif

/// <summary>Defines the Windows audio functions, so that tests can replace the audio hardware.</summary>
internal interface IAudioApi
{
    /// <summary>Lists devices.</summary>
    /// <param name="kind">The direction, or null for both.</param>
    /// <param name="states">The states to include.</param>
    /// <returns>The devices.</returns>
    IReadOnlyList<AudioDevice> GetDevices(AudioDeviceKind? kind, AudioDeviceStates states);

    /// <summary>Reads one device.</summary>
    /// <param name="selection">The selected device.</param>
    /// <returns>The device, or null when there is none.</returns>
    AudioDevice? FindDevice(AudioSelection selection);

    /// <summary>Reads the volume.</summary>
    /// <param name="selection">The selected device.</param>
    /// <returns>The volume, or null when there is no usable device.</returns>
    AudioVolume? ReadVolume(AudioSelection selection);

    /// <summary>Changes the volume.</summary>
    /// <param name="selection">The selected device.</param>
    /// <param name="change">The command.</param>
    /// <returns><see langword="false"/> when there is no usable device; otherwise, <see langword="true"/>.</returns>
    bool ChangeVolume(AudioSelection selection, AudioVolumeChange change);

    /// <summary>Lists the sessions of a device.</summary>
    /// <param name="selection">The selected device.</param>
    /// <returns>The sessions.</returns>
    IReadOnlyList<AudioSession> GetSessions(AudioSelection selection);

    /// <summary>Changes the volume of one session.</summary>
    /// <param name="selection">The selected device.</param>
    /// <param name="sessionId">The session identifier.</param>
    /// <param name="change">The command.</param>
    /// <returns><see langword="false"/> when the session is gone; otherwise, <see langword="true"/>.</returns>
    bool ChangeSession(AudioSelection selection, string sessionId, AudioVolumeChange change);

    /// <summary>Opens a level meter.</summary>
    /// <param name="selection">The selected device.</param>
    /// <returns>The meter, which finds its device again after a change.</returns>
    ISystemSampler<float?> OpenPeakMeter(AudioSelection selection);

    /// <summary>Registers for device changes, and for volume changes of the selected device, on the current thread.</summary>
    /// <param name="selection">The selected device.</param>
    /// <param name="post">Stores a device change, or null for a volume change. It is called on a thread of Windows.</param>
    /// <returns>The registration.</returns>
    INativeEventSource<AudioDeviceChange?> WatchVolume(AudioSelection selection, Action<AudioDeviceChange?> post);

    /// <summary>Registers for device changes on the current thread.</summary>
    /// <param name="post">Stores a change. It is called on a thread of Windows.</param>
    /// <returns>The registration.</returns>
    INativeEventSource<AudioDeviceChange> WatchDevices(Action<AudioDeviceChange> post);
}
