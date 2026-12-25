// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Controllers;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Input.Controllers;
#endif

/// <summary>The kind of battery of a game controller.</summary>
public enum GameControllerBatteryType
{
    /// <summary>The controller is not connected.</summary>
    Disconnected = 0,

    /// <summary>The controller has a cable and no battery.</summary>
    Wired = 1,

    /// <summary>Alkaline batteries.</summary>
    Alkaline = 2,

    /// <summary>Nickel metal hydride batteries.</summary>
    NickelMetalHydride = 3,

    /// <summary>Windows does not know the battery.</summary>
    Unknown = 255,
}
