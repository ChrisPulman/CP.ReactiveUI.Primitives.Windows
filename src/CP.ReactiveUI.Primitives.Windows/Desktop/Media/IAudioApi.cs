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

    /// <summary>Registers for device changes on the current thread.</summary>
    /// <param name="post">Stores a change. It is called on a thread of Windows.</param>
    /// <returns>The registration.</returns>
    INativeEventSource<AudioDeviceChange> WatchDevices(Action<AudioDeviceChange> post);
}
