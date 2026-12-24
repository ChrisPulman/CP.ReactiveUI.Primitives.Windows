// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Media;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Media;
#endif

/// <summary>Describes one audio device.</summary>
/// <param name="Id">The identifier that Windows assigned. It stays the same when the device is plugged in again and when the computer restarts.</param>
/// <param name="Name">The name that Windows shows, for example "Speakers (XYZ Audio Adapter)".</param>
/// <param name="Description">The short name, for example "Speakers".</param>
/// <param name="AdapterName">The name of the audio adapter, for example "XYZ Audio Adapter".</param>
/// <param name="Kind">Whether the device plays or records sound.</param>
/// <param name="State">The state of the device.</param>
/// <param name="FormFactor">The physical form of the device.</param>
[DebuggerDisplay("{Name,nq} ({Kind}, {State})")]
public sealed record AudioDevice(
    string Id,
    string Name,
    string Description,
    string AdapterName,
    AudioDeviceKind Kind,
    AudioDeviceStates State,
    AudioFormFactor FormFactor);
