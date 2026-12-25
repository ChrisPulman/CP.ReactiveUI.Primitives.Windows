// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

using global::Windows.Win32.UI.Input.XboxController;

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Controllers;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Input.Controllers;
#endif

/// <summary>Calls XInput for a controller, and returns its result code with the value.</summary>
/// <param name="GetState">Reads the state of a controller.</param>
/// <param name="SetState">Sets the speed of the motors.</param>
/// <param name="GetBattery">Reads the battery of a controller.</param>
internal sealed record GameControllerOperations(
    Func<uint, (uint Error, XINPUT_STATE State)> GetState,
    Func<uint, XINPUT_VIBRATION, uint> SetState,
    Func<uint, (uint Error, XINPUT_BATTERY_INFORMATION Battery)> GetBattery);
