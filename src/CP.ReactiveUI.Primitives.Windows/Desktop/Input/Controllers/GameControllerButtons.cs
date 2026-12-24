// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Controllers;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Input.Controllers;
#endif

/// <summary>The buttons of a game controller.</summary>
[Flags]
public enum GameControllerButtons
{
    /// <summary>No button.</summary>
    None = 0,

    /// <summary>Up on the directional pad.</summary>
    DPadUp = 1 << 0,

    /// <summary>Down on the directional pad.</summary>
    DPadDown = 1 << 1,

    /// <summary>Left on the directional pad.</summary>
    DPadLeft = 1 << 2,

    /// <summary>Right on the directional pad.</summary>
    DPadRight = 1 << 3,

    /// <summary>The Start or Menu button.</summary>
    Start = 1 << 4,

    /// <summary>The Back or View button.</summary>
    Back = 1 << 5,

    /// <summary>The left stick, pressed.</summary>
    LeftStick = 1 << 6,

    /// <summary>The right stick, pressed.</summary>
    RightStick = 1 << 7,

    /// <summary>The left shoulder button.</summary>
    LeftShoulder = 1 << 8,

    /// <summary>The right shoulder button.</summary>
    RightShoulder = 1 << 9,

    /// <summary>The A button.</summary>
    A = 1 << 12,

    /// <summary>The B button.</summary>
    B = 1 << 13,

    /// <summary>The X button.</summary>
    X = 1 << 14,

    /// <summary>The Y button.</summary>
    Y = 1 << 15,
}
