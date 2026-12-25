// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

using TUnit.Assertions.Enums;
using Windows.Win32.UI.Input.XboxController;
#if REACTIVE_TEST_SHIM
using CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Controllers;
#else
using CP.ReactiveUI.Primitives.Windows.Desktop.Input.Controllers;
#endif

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Checks the state, the stream, the battery and the motors of game controllers.</summary>
[NotInParallel]
public sealed class GameControllersTests
{
    /// <summary>The result ERROR_DEVICE_NOT_CONNECTED of Windows.</summary>
    private const uint NotConnected = 1167U;

    /// <summary>The controller of the tests.</summary>
    private const int Controller = 3;

    /// <summary>Gets the state of a connected controller without pressed buttons.</summary>
    private static GameControllerState Resting => new(true, GameControllerButtons.None, 0D, 0D, default, default);

    /// <summary>Checks a connected controller, a missing one, and Windows without XInput.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task GetState_IsTheStateOfAConnectedControllerAsync()
    {
        using (Override(getState: static index => (index == Controller ? 0U : NotConnected, new() { Gamepad = new() { wButtons = XINPUT_GAMEPAD_BUTTON_FLAGS.XINPUT_GAMEPAD_Y } })))
        {
            await Assert.That(GameControllers.GetState(Controller)).IsEqualTo(Resting with { Buttons = GameControllerButtons.Y });
            await Assert.That(GameControllers.GetState(Zero)).IsEqualTo(default(GameControllerState));
        }

        using (Override(getState: static _ => throw new DllNotFoundException()))
        {
            await Assert.That(GameControllers.GetState(Controller)).IsEqualTo(default(GameControllerState));
        }
    }

    /// <summary>Checks that the stream starts with the current state and reports only changes.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Observe_ReportsTheFirstStateAndEachChangeAsync()
    {
        var reads = Zero;
        using var scope = Override(getState: index =>
        {
            var buttons = Interlocked.Increment(ref reads) > Three ? XINPUT_GAMEPAD_BUTTON_FLAGS.XINPUT_GAMEPAD_B : 0;
            return (index == Controller ? 0U : NotConnected, new() { Gamepad = new() { wButtons = buttons } });
        });
        var changed = new TaskCompletionSource<int>(TaskCreationOptions.RunContinuationsAsynchronously);
        List<GameControllerState> states = [];
        using var subscription = GameControllers.Observe(Controller, TimeSpan.FromMilliseconds(One)).Subscribe(state =>
        {
            states.Add(state);
            if (state.Buttons == GameControllerButtons.B)
            {
                _ = changed.TrySetResult(states.Count);
            }
        });
        _ = await TaskTimeout.WithinAsync(changed.Task, TimeSpan.FromSeconds(Thirty));

        await Assert.That(states).IsEquivalentTo([Resting, Resting with { Buttons = GameControllerButtons.B }], CollectionOrdering.Matching);
        await Assert.That(await FirstSample.ReadAsync(GameControllers.Observe(Controller))).IsEqualTo(Resting with { Buttons = GameControllerButtons.B });
    }

    /// <summary>Checks the battery of a connected controller, a missing one, and Windows without XInput.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TryGetBattery_NeedsAConnectedControllerAsync()
    {
        XINPUT_BATTERY_INFORMATION native = new() { BatteryType = BATTERY_TYPE.BATTERY_TYPE_NIMH, BatteryLevel = BATTERY_LEVEL.BATTERY_LEVEL_MEDIUM };
        using (Override(getBattery: index => (index == Controller ? 0U : NotConnected, native)))
        {
            await Assert.That(GameControllers.TryGetBattery(Controller, out var battery)).IsTrue();
            await Assert.That(battery).IsEqualTo(new(GameControllerBatteryType.NickelMetalHydride, GameControllerBatteryLevel.Medium));
            await Assert.That(GameControllers.TryGetBattery(Zero, out var missing)).IsFalse();
            await Assert.That(missing).IsEqualTo(default(GameControllerBattery));
        }

        using (Override(getBattery: static _ => (0U, new() { BatteryType = BATTERY_TYPE.BATTERY_TYPE_DISCONNECTED })))
        {
            await Assert.That(GameControllers.TryGetBattery(Controller, out _)).IsFalse();
        }

        using (Override(getBattery: static _ => throw new DllNotFoundException()))
        {
            await Assert.That(GameControllers.TryGetBattery(Controller, out _)).IsFalse();
        }
    }

    /// <summary>Checks the motor speeds, a missing controller, and Windows without XInput.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TrySetVibration_ScalesTheSpeedsAsync()
    {
        const double Half = 0.5D;
        const ushort NativeHalf = 32_767;
        List<(uint Index, ushort Low, ushort High)> calls = [];
        using (Override(setState: (index, vibration) =>
        {
            calls.Add((index, vibration.wLeftMotorSpeed, vibration.wRightMotorSpeed));
            return index == Controller ? 0U : NotConnected;
        }))
        {
            await Assert.That(GameControllers.TrySetVibration(Controller, Half, 1D)).IsTrue();
            await Assert.That(GameControllers.TrySetVibration(Zero, 0D, 0D)).IsFalse();
        }

        await Assert.That(calls).IsEquivalentTo([((uint)Controller, NativeHalf, ushort.MaxValue), (0U, (ushort)0, (ushort)0)], CollectionOrdering.Matching);
        using (Override(setState: static (_, _) => throw new DllNotFoundException()))
        {
            await Assert.That(GameControllers.TrySetVibration(Controller, 0D, 0D)).IsFalse();
        }
    }

    /// <summary>Checks that speeds outside the range throw before a motor starts.</summary>
    /// <param name="speed">The speed.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(-0.1D)]
    [Arguments(1.1D)]
    [Arguments(double.NaN)]
    public async Task TrySetVibration_InvalidSpeed_ThrowsAsync(double speed)
    {
        using var scope = Override();

        await Assert.That(() => GameControllers.TrySetVibration(Controller, speed, 0D)).Throws<ArgumentOutOfRangeException>().WithParameterName("lowFrequency");
        await Assert.That(() => GameControllers.TrySetVibration(Controller, 0D, speed)).Throws<ArgumentOutOfRangeException>().WithParameterName("highFrequency");
    }

    /// <summary>Checks that only the controllers 0 to 3 are accepted.</summary>
    /// <param name="index">The index.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(-1)]
    [Arguments(4)]
    public async Task EachMethod_InvalidIndex_ThrowsAsync(int index)
    {
        const string ParameterName = "index";
        using var scope = Override();

        await Assert.That(() => GameControllers.GetState(index)).Throws<ArgumentOutOfRangeException>().WithParameterName(ParameterName);
        await Assert.That(() => GameControllers.Observe(index)).Throws<ArgumentOutOfRangeException>().WithParameterName(ParameterName);
        await Assert.That(() => GameControllers.TryGetBattery(index, out _)).Throws<ArgumentOutOfRangeException>().WithParameterName(ParameterName);
        await Assert.That(() => GameControllers.TrySetVibration(index, 0D, 0D)).Throws<ArgumentOutOfRangeException>().WithParameterName(ParameterName);
        await Assert.That(static () => GameControllers.Observe(Zero, TimeSpan.Zero)).Throws<ArgumentOutOfRangeException>().WithParameterName("interval");
        await Assert.That(GameControllers.MaximumCount).IsEqualTo(Four);
        await Assert.That(static () => GameControllers.OverrideOperationsForTesting(null!)).Throws<ArgumentNullException>();
    }

    /// <summary>Checks the controllers of this computer, which usually has none.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task GetState_OnThisComputer_IsConnectedOrEmptyAsync()
    {
        var state = GameControllers.GetState(Controller);

        await Assert.That(state.IsConnected || state == default).IsTrue();
    }

    /// <summary>Replaces the native operations. An operation that a test does not expect fails.</summary>
    /// <param name="getState">Reads the state.</param>
    /// <param name="setState">Sets the motors.</param>
    /// <param name="getBattery">Reads the battery.</param>
    /// <returns>The scope that restores the operations.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static IDisposable Override(
        Func<uint, (uint Error, XINPUT_STATE State)>? getState = null,
        Func<uint, XINPUT_VIBRATION, uint>? setState = null,
        Func<uint, (uint Error, XINPUT_BATTERY_INFORMATION Battery)>? getBattery = null) =>
        GameControllers.OverrideOperationsForTesting(new(
            getState ?? (static _ => throw new InvalidOperationException()),
            setState ?? (static (_, _) => throw new InvalidOperationException()),
            getBattery ?? (static _ => throw new InvalidOperationException())));
}
