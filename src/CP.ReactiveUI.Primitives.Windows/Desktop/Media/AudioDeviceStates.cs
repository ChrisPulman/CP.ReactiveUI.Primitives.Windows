// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Media;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Media;
#endif

/// <summary>Defines the states of an audio device. Combine them to select devices.</summary>
[Flags]
public enum AudioDeviceStates
{
    /// <summary>No state.</summary>
    None = 0,

    /// <summary>The device can be used.</summary>
    Active = 1 << 0,

    /// <summary>The user disabled the device.</summary>
    Disabled = 1 << 1,

    /// <summary>The audio adapter of the device is removed or disabled.</summary>
    NotPresent = 1 << 2,

    /// <summary>Nothing is plugged into the jack of the device.</summary>
    Unplugged = 1 << 3,

    /// <summary>Every state.</summary>
    All = Active | Disabled | NotPresent | Unplugged,
}
