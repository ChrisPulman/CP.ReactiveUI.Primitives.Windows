// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Controllers;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Input.Controllers;
#endif

/// <summary>The state of a game controller.</summary>
/// <param name="IsConnected">Whether the controller is connected. All other values are zero when it is not.</param>
/// <param name="Buttons">The pressed buttons.</param>
/// <param name="LeftTrigger">The left trigger from 0 to 1.</param>
/// <param name="RightTrigger">The right trigger from 0 to 1.</param>
/// <param name="LeftStick">The left stick.</param>
/// <param name="RightStick">The right stick.</param>
[System.Diagnostics.DebuggerDisplay("IsConnected = {IsConnected}, Buttons = {Buttons}")]
public readonly record struct GameControllerState(
    bool IsConnected,
    GameControllerButtons Buttons,
    double LeftTrigger,
    double RightTrigger,
    GameControllerStick LeftStick,
    GameControllerStick RightStick);
