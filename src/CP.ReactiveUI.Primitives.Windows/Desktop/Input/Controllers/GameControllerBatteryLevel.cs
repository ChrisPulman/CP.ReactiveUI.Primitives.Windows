// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Controllers;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Input.Controllers;
#endif

/// <summary>The charge of the battery of a game controller.</summary>
public enum GameControllerBatteryLevel
{
    /// <summary>An almost empty battery.</summary>
    Empty = 0,

    /// <summary>A low charge.</summary>
    Low = 1,

    /// <summary>A medium charge.</summary>
    Medium = 2,

    /// <summary>A full battery.</summary>
    Full = 3,
}
