// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Input;
#endif
/// <summary>Native input methods.</summary>
public static class NativeInput
{
    /// <summary>The time between two checks of the user activity.</summary>
    private static readonly TimeSpan DefaultActivityInterval = TimeSpan.FromSeconds(1D);

    /// <summary>The longest idle time. The 32-bit counter of Windows makes a time stamp in the future look like almost 49.7 days.</summary>
    private static readonly TimeSpan LongestIdleTime = TimeSpan.FromMilliseconds(uint.MaxValue - 60_000D);

    /// <summary>The native input API override used by deterministic tests.</summary>
    private static INativeInputApi _apiOverride;

    /// <summary>Gets a DateTimeOffset which specifies the last input timestamp.</summary>
    public static DateTimeOffset LastInputDateTime
    {
        get
        {
            var lastInputInfo = LastInputInfo.Create();
            return GetCurrentApi().GetLastInputInfo(ref lastInputInfo) ? lastInputInfo.LastInputDateTime : DateTimeOffset.MinValue;
        }
    }

    /// <summary>Gets a TimeSpan which specifies how long ago the last input was.</summary>
    public static TimeSpan LastInputTimeSpan
    {
        get
        {
            var lastInputInfo = LastInputInfo.Create();
            return GetCurrentApi().GetLastInputInfo(ref lastInputInfo) ? lastInputInfo.LastInputTimeSpan : TimeSpan.MaxValue;
        }
    }

    /// <summary>Observes how long ago the last keyboard, mouse, touch or pen input of this session was.</summary>
    /// <param name="interval">The time between two values.</param>
    /// <returns>
    /// A stream that starts at once and never completes, on a thread pool thread. A value is <see cref="TimeSpan.MaxValue"/> when Windows does
    /// not report the last input.
    /// </returns>
    /// <exception cref="ArgumentOutOfRangeException">The interval is shorter than one millisecond or too long for a timer.</exception>
    /// <remarks>The value belongs to the session of the process. A service has no user, so its value tells nothing.</remarks>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static IObservable<TimeSpan> ObserveIdleTime(TimeSpan interval) =>
        SystemPolling.Observe(static () => new DelegateSampler<TimeSpan>(GetIdleTime), interval);

    /// <summary>Observes whether the user of this session is active or idle, and checks once a second.</summary>
    /// <param name="idleAfter">The time without input after which the user is idle.</param>
    /// <returns>A stream with the current state and each change, on a thread pool thread.</returns>
    /// <exception cref="ArgumentOutOfRangeException">The time is not positive, or longer than about 49.7 days.</exception>
    /// <remarks>
    /// The value belongs to the session of the process. A service has no user, so its value tells nothing. A locked session continues to count.
    /// </remarks>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static IObservable<UserActivityState> ObserveUserActivity(TimeSpan idleAfter) => ObserveUserActivity(idleAfter, DefaultActivityInterval);

    /// <summary>Observes whether the user of this session is active or idle.</summary>
    /// <param name="idleAfter">The time without input after which the user is idle.</param>
    /// <param name="interval">The time between two checks, and the longest delay of a change.</param>
    /// <returns>A stream with the current state and each change, on a thread pool thread.</returns>
    /// <exception cref="ArgumentOutOfRangeException">
    /// <paramref name="idleAfter"/> is not positive or longer than about 49.7 days, or <paramref name="interval"/> is shorter than one millisecond
    /// or too long for a timer.
    /// </exception>
    /// <remarks>
    /// The value belongs to the session of the process. A service has no user, so its value tells nothing. A locked session continues to count.
    /// </remarks>
    public static IObservable<UserActivityState> ObserveUserActivity(TimeSpan idleAfter, TimeSpan interval)
    {
        if (idleAfter <= TimeSpan.Zero || idleAfter > LongestIdleTime)
        {
            throw new ArgumentOutOfRangeException(nameof(idleAfter), "The idle time must be positive and at most about 49.7 days.");
        }

        return ObserveIdleTime(interval)
            .Select(idle => idle >= idleAfter ? UserActivityState.Idle : UserActivityState.Active)
            .DistinctUntilChanged();
    }

    /// <summary>Wrapper to simplify sending of inputs.</summary>
    /// <param name="inputs">Input array.</param>
    /// <returns>inputs send.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="inputs"/> is <see langword="null"/>.</exception>
    public static uint SendInput(DesktopInput[] inputs)
    {
        Throw.IfNull(inputs, nameof(inputs));
        return GetCurrentApi().SendInput(inputs);
    }

    /// <summary>Replaces the native input API for deterministic tests.</summary>
    /// <param name="api">The replacement native input API.</param>
    /// <returns>The previous native input API.</returns>
    internal static INativeInputApi SetApiForTesting(INativeInputApi api)
    {
        Throw.IfNull(api);
        var currentApi = GetCurrentApi();
        _apiOverride = ((api == WindowsNativeInputApi.Instance) ? null : api);
        return currentApi;
    }

    /// <summary>Gets the idle time. A time stamp slightly in the future, which SendInput can cause, counts as input just now.</summary>
    /// <returns>The idle time, or the maximum value when Windows does not report input.</returns>
    private static TimeSpan GetIdleTime()
    {
        var idle = LastInputTimeSpan;
        return idle != TimeSpan.MaxValue && idle > LongestIdleTime ? TimeSpan.Zero : idle;
    }

    /// <summary>Gets the current native input API.</summary>
    /// <returns>The active native input API.</returns>
    private static INativeInputApi GetCurrentApi() => _apiOverride ?? WindowsNativeInputApi.Instance;
}
