// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Power;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Power;
#endif

/// <summary>The power state of the display.</summary>
public enum DisplayPowerState
{
    /// <summary>The display is off.</summary>
    Off = 0,

    /// <summary>The display is on.</summary>
    On = 1,

    /// <summary>The display is dimmed.</summary>
    Dimmed = 2,
}
