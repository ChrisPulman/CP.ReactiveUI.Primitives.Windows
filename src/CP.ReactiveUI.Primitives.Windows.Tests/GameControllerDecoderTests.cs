// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

using Windows.Win32.UI.Input.XboxController;
#if REACTIVE_TEST_SHIM
using CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Controllers;
#else
using CP.ReactiveUI.Primitives.Windows.Desktop.Input.Controllers;
#endif

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Checks the dead zones and the scaling of game controllers.</summary>
public sealed class GameControllerDecoderTests
{
    /// <summary>The accepted difference of two positions.</summary>
    private const double Tolerance = 0.0001D;

    /// <summary>Checks that a trigger starts above its threshold and ends at 1.</summary>
    /// <param name="value">The native value.</param>
    /// <param name="expected">The position.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments((byte)0, 0D)]
    [Arguments((byte)30, 0D)]
    [Arguments((byte)75, 0.2D)]
    [Arguments((byte)255, 1D)]
    public async Task Decode_Trigger_IsScaledAboveItsThresholdAsync(byte value, double expected)
    {
        var state = GameControllerDecoder.Decode(new() { bLeftTrigger = value, bRightTrigger = byte.MaxValue });

        await Assert.That(state.LeftTrigger).IsEqualTo(expected).Within(Tolerance);
        await Assert.That(state.RightTrigger).IsEqualTo(1D);
    }

    /// <summary>Checks that a stick starts outside its dead zone and ends at 1 in every direction.</summary>
    /// <param name="x">The horizontal native value.</param>
    /// <param name="y">The vertical native value.</param>
    /// <param name="expectedX">The horizontal position.</param>
    /// <param name="expectedY">The vertical position.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments((short)0, (short)0, 0D, 0D)]
    [Arguments((short)7849, (short)0, 0D, 0D)]
    [Arguments((short)-32_768, (short)0, -1D, 0D)]
    [Arguments((short)0, (short)32_767, 0D, 1D)]
    [Arguments((short)0, (short)-20_308, 0D, -0.5D)]
    [Arguments((short)32_767, (short)32_767, 0.70711D, 0.70711D)]
    public async Task Decode_LeftStick_IsScaledOutsideItsDeadZoneAsync(short x, short y, double expectedX, double expectedY)
    {
        var state = GameControllerDecoder.Decode(new() { sThumbLX = x, sThumbLY = y });

        await Assert.That(state.LeftStick.X).IsEqualTo(expectedX).Within(Tolerance);
        await Assert.That(state.LeftStick.Y).IsEqualTo(expectedY).Within(Tolerance);
        await Assert.That(state.RightStick).IsEqualTo(default(GameControllerStick));
    }

    /// <summary>Checks the larger dead zone of the right stick, the buttons and the connection.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Decode_Controller_HasButtonsAndRightStickAsync()
    {
        const short RightDeadZone = 8689;
        const XINPUT_GAMEPAD_BUTTON_FLAGS Pressed = XINPUT_GAMEPAD_BUTTON_FLAGS.XINPUT_GAMEPAD_A | XINPUT_GAMEPAD_BUTTON_FLAGS.XINPUT_GAMEPAD_DPAD_LEFT;

        var resting = GameControllerDecoder.Decode(new() { sThumbRY = RightDeadZone, wButtons = Pressed });
        var moved = GameControllerDecoder.Decode(new() { sThumbRX = short.MaxValue });

        await Assert.That(resting).IsEqualTo(new(true, GameControllerButtons.A | GameControllerButtons.DPadLeft, 0D, 0D, default, default));
        await Assert.That(moved.RightStick).IsEqualTo(new(1D, 0D));
    }
}
