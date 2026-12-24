// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Media;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Media;
#endif

/// <summary>Defines what happened to an audio device.</summary>
public enum AudioDeviceChangeKind
{
    /// <summary>Windows found a device that it did not know before.</summary>
    Added = 0,

    /// <summary>A device was removed from the list of known devices.</summary>
    Removed = 1,

    /// <summary>The device state changed, for example because the user plugged in a headset.</summary>
    StateChanged = 2,

    /// <summary>Another device became the default device of a role, or none is left.</summary>
    DefaultChanged = 3,

    /// <summary>A name of the device changed.</summary>
    Renamed = 4,
}
