// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Media;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Media;
#endif

/// <summary>Identifies the device that an operation uses.</summary>
/// <param name="DeviceId">The device identifier, or null for the default device.</param>
/// <param name="Kind">The direction of the default device.</param>
/// <param name="Role">The role of the default device.</param>
internal readonly record struct AudioSelection(string? DeviceId, AudioDeviceKind Kind, AudioRole Role);
