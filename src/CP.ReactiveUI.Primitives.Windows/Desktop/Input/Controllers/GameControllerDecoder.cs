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

/// <summary>Translates the state of XInput and applies the dead zones that Microsoft recommends.</summary>
internal static class GameControllerDecoder
{
    /// <summary>The dead zone of the left stick, XINPUT_GAMEPAD_LEFT_THUMB_DEADZONE.</summary>
    private const double LeftDeadZone = 7849D;

    /// <summary>The dead zone of the right stick, XINPUT_GAMEPAD_RIGHT_THUMB_DEADZONE.</summary>
    private const double RightDeadZone = 8689D;

    /// <summary>The dead zone of a trigger, XINPUT_GAMEPAD_TRIGGER_THRESHOLD.</summary>
    private const int TriggerThreshold = 30;

    /// <summary>The largest stick value.</summary>
    private const double MaximumStick = short.MaxValue;

    /// <summary>The range of a trigger above its threshold.</summary>
    private const double TriggerRange = byte.MaxValue - TriggerThreshold;

    /// <summary>Translates the state of a connected controller.</summary>
    /// <param name="gamepad">The native state.</param>
    /// <returns>The state.</returns>
    internal static GameControllerState Decode(XINPUT_GAMEPAD gamepad) => new(
        true,
        (GameControllerButtons)gamepad.wButtons,
        ToTrigger(gamepad.bLeftTrigger),
        ToTrigger(gamepad.bRightTrigger),
        ToStick(gamepad.sThumbLX, gamepad.sThumbLY, LeftDeadZone),
        ToStick(gamepad.sThumbRX, gamepad.sThumbRY, RightDeadZone));

    /// <summary>Scales a trigger above its threshold.</summary>
    /// <param name="value">The native value.</param>
    /// <returns>A value from 0 to 1.</returns>
    private static double ToTrigger(byte value) => Math.Max(value - TriggerThreshold, 0) / TriggerRange;

    /// <summary>Applies the circular dead zone of a stick and scales the rest.</summary>
    /// <param name="x">The horizontal native value.</param>
    /// <param name="y">The vertical native value.</param>
    /// <param name="deadZone">The radius of the dead zone.</param>
    /// <returns>The position.</returns>
    private static GameControllerStick ToStick(double x, double y, double deadZone)
    {
        var magnitude = Math.Sqrt((x * x) + (y * y));
        if (magnitude <= deadZone)
        {
            return default;
        }

        var scale = (Math.Min(magnitude, MaximumStick) - deadZone) / (MaximumStick - deadZone) / magnitude;
        return new(x * scale, y * scale);
    }
}
