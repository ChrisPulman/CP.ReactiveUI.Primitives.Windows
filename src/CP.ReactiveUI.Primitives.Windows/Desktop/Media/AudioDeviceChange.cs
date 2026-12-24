// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Media;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Media;
#endif

/// <summary>Reports one change of the audio devices.</summary>
/// <param name="Kind">What happened.</param>
/// <param name="DeviceId">The device, or null when no default device is left.</param>
/// <param name="State">The new state for <see cref="AudioDeviceChangeKind.StateChanged"/>; otherwise, null.</param>
/// <param name="DefaultKind">The direction for <see cref="AudioDeviceChangeKind.DefaultChanged"/>; otherwise, null.</param>
/// <param name="DefaultRole">The role for <see cref="AudioDeviceChangeKind.DefaultChanged"/>; otherwise, null.</param>
[DebuggerDisplay("{Kind}: {DeviceId,nq}")]
public readonly record struct AudioDeviceChange(
    AudioDeviceChangeKind Kind,
    string? DeviceId,
    AudioDeviceStates? State,
    AudioDeviceKind? DefaultKind,
    AudioRole? DefaultRole);
