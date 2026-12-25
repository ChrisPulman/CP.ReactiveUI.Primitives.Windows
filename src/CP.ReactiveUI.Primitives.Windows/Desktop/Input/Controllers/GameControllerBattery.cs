// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Controllers;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Input.Controllers;
#endif

/// <summary>The battery of a game controller.</summary>
/// <param name="Type">The kind of battery.</param>
/// <param name="Level">The charge, which is meaningful only for a known battery.</param>
[System.Diagnostics.DebuggerDisplay("{Type}, {Level}")]
public readonly record struct GameControllerBattery(GameControllerBatteryType Type, GameControllerBatteryLevel Level);
