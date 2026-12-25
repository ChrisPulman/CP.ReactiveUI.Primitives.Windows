// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Controllers;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Input.Controllers;
#endif

/// <summary>The position of a stick after the dead zone.</summary>
/// <param name="X">The position from -1 (left) to 1 (right).</param>
/// <param name="Y">The position from -1 (down) to 1 (up).</param>
[System.Diagnostics.DebuggerDisplay("X = {X}, Y = {Y}")]
public readonly record struct GameControllerStick(double X, double Y);
