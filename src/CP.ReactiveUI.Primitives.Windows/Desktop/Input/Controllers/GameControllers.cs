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

/// <summary>Reads up to four XInput game controllers and controls their motors.</summary>
/// <remarks>
/// <para>
/// This class needs no message loop. Since Windows 10, controllers work only while a window of the application has the focus. Without the focus
/// a controller is connected, and no button is pressed.
/// </para>
/// <para>
/// Only controllers with XInput work, such as the Xbox controllers. Use <see cref="RawInputMonitor"/> for other devices. XInput 1.4 is a part of
/// Windows since Windows 8. Without it, no controller is connected.
/// </para>
/// </remarks>
public static class GameControllers
{
    /// <summary>The number of controllers that XInput supports, XUSER_MAX_COUNT.</summary>
    private const int UserMaximumCount = 4;

    /// <summary>The highest motor speed.</summary>
    private const double MaximumMotorSpeed = ushort.MaxValue;

    /// <summary>The time between two reads, which is about one frame.</summary>
    private static readonly TimeSpan DefaultInterval = TimeSpan.FromMilliseconds(16);

    /// <summary>The native operations.</summary>
    private static GameControllerOperations _operations =
        new(GameControllerNative.GetState, GameControllerNative.SetState, GameControllerNative.GetBattery);

    /// <summary>Gets the number of controllers that Windows supports.</summary>
    public static int MaximumCount => UserMaximumCount;

    /// <summary>Gets the current state of a controller.</summary>
    /// <param name="index">The controller, from 0 to 3.</param>
    /// <returns>The state, which is not connected when there is no such controller, or when Windows has no XInput 1.4.</returns>
    /// <exception cref="ArgumentOutOfRangeException">The index is not from 0 to 3.</exception>
    public static GameControllerState GetState(int index)
    {
        ValidateIndex(index);
        try
        {
            var (error, state) = _operations.GetState((uint)index);
            return error == 0U ? GameControllerDecoder.Decode(state.Gamepad) : default;
        }
        catch (DllNotFoundException)
        {
            return default;
        }
    }

    /// <summary>Observes a controller, and reads it about sixty times a second.</summary>
    /// <param name="index">The controller, from 0 to 3.</param>
    /// <returns>A stream with the current state and each change, on a thread pool thread. It never completes.</returns>
    /// <exception cref="ArgumentOutOfRangeException">The index is not from 0 to 3.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static IObservable<GameControllerState> Observe(int index) => Observe(index, DefaultInterval);

    /// <summary>Observes a controller.</summary>
    /// <param name="index">The controller, from 0 to 3.</param>
    /// <param name="interval">The time between two reads of a connected controller. A missing controller is checked every two seconds.</param>
    /// <returns>A stream with the current state and each change, on a thread pool thread. It never completes.</returns>
    /// <exception cref="ArgumentOutOfRangeException">The index is not from 0 to 3, or the interval is not valid for a timer.</exception>
    public static IObservable<GameControllerState> Observe(int index, TimeSpan interval)
    {
        ValidateIndex(index);
        return SystemPolling
            .Observe(() => new GameControllerSampler(() => GetState(index), TimeProvider.System), interval)
            .DistinctUntilChanged();
    }

    /// <summary>Gets the battery of a controller.</summary>
    /// <param name="index">The controller, from 0 to 3.</param>
    /// <param name="battery">The battery, or the default value.</param>
    /// <returns><see langword="true"/> when the controller is connected.</returns>
    /// <exception cref="ArgumentOutOfRangeException">The index is not from 0 to 3.</exception>
    public static bool TryGetBattery(int index, out GameControllerBattery battery)
    {
        ValidateIndex(index);
        battery = default;
        try
        {
            var (error, native) = _operations.GetBattery((uint)index);
            if (error == 0U)
            {
                battery = new((GameControllerBatteryType)native.BatteryType, (GameControllerBatteryLevel)native.BatteryLevel);
            }
        }
        catch (DllNotFoundException)
        {
            return false;
        }

        return battery.Type != GameControllerBatteryType.Disconnected;
    }

    /// <summary>Sets the motors of a controller. They keep the speed until the next call.</summary>
    /// <param name="index">The controller, from 0 to 3.</param>
    /// <param name="lowFrequency">The speed of the left, slow motor from 0 to 1.</param>
    /// <param name="highFrequency">The speed of the right, fast motor from 0 to 1.</param>
    /// <returns><see langword="true"/> when the controller is connected.</returns>
    /// <exception cref="ArgumentOutOfRangeException">The index is not from 0 to 3, or a speed is not from 0 to 1.</exception>
    public static bool TrySetVibration(int index, double lowFrequency, double highFrequency)
    {
        ValidateIndex(index);
        XINPUT_VIBRATION vibration = new() { wLeftMotorSpeed = ToMotorSpeed(lowFrequency, nameof(lowFrequency)), wRightMotorSpeed = ToMotorSpeed(highFrequency, nameof(highFrequency)) };
        try
        {
            return _operations.SetState((uint)index, vibration) == 0U;
        }
        catch (DllNotFoundException)
        {
            return false;
        }
    }

    /// <summary>Replaces the native operations for deterministic tests.</summary>
    /// <param name="operations">The replacement operations.</param>
    /// <returns>A scope that restores the previous operations.</returns>
    internal static IDisposable OverrideOperationsForTesting(GameControllerOperations operations)
    {
        Throw.IfNull(operations);
        var previous = _operations;
        _operations = operations;
        return Scope.Create(previous, static previousOperations => _operations = previousOperations);
    }

    /// <summary>Checks the index of a controller.</summary>
    /// <param name="index">The index.</param>
    /// <exception cref="ArgumentOutOfRangeException">The index is not from 0 to 3.</exception>
    private static void ValidateIndex(int index)
    {
        if (index < 0 || index >= MaximumCount)
        {
            throw new ArgumentOutOfRangeException(nameof(index), "The index of a game controller is from 0 to 3.");
        }
    }

    /// <summary>Converts a speed to the native value.</summary>
    /// <param name="speed">The speed from 0 to 1.</param>
    /// <param name="parameterName">The name of the parameter.</param>
    /// <returns>The native speed.</returns>
    /// <exception cref="ArgumentOutOfRangeException">The speed is not from 0 to 1.</exception>
    private static ushort ToMotorSpeed(double speed, string parameterName) =>
        speed is >= 0D and <= 1D ? (ushort)(speed * MaximumMotorSpeed) : throw new ArgumentOutOfRangeException(parameterName, "The speed of a motor is from 0 to 1.");
}
