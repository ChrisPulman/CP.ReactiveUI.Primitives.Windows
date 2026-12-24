// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

using TUnit.Assertions.Enums;

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Checks the streams of the idle time and the user activity.</summary>
[NotInParallel]
public sealed class UserActivityTests
{
    /// <summary>The idle time of the tests, in milliseconds.</summary>
    private const double IdleAfter = 100_000D;

    /// <summary>The time between two checks.</summary>
    private static readonly TimeSpan Interval = TimeSpan.FromMilliseconds(1D);

    /// <summary>Checks that only changes of the state arrive after the first state.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ObserveUserActivity_ReportsTheFirstStateAndEachChangeAsync()
    {
        using var api = new InputApi(IdleAfter + One, IdleAfter * Two, Zero, One, IdleAfter + One);
        var completed = new TaskCompletionSource<int>(TaskCreationOptions.RunContinuationsAsynchronously);
        List<UserActivityState> states = [];
        using var subscription = NativeInput.ObserveUserActivity(TimeSpan.FromMilliseconds(IdleAfter), Interval).Subscribe(state =>
        {
            states.Add(state);
            if (states.Count == Three)
            {
                _ = completed.TrySetResult(states.Count);
            }
        });
        _ = await TaskTimeout.WithinAsync(completed.Task, TimeSpan.FromSeconds(Thirty));

        await Assert.That(states).IsEquivalentTo([UserActivityState.Idle, UserActivityState.Active, UserActivityState.Idle], CollectionOrdering.Matching);
    }

    /// <summary>Checks that a user without reported input is idle.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ObserveIdleTime_WithoutInput_IsTheLongestTimeAsync()
    {
        using var api = new InputApi();

        await Assert.That(await FirstSample.ReadAsync(NativeInput.ObserveIdleTime(Interval))).IsEqualTo(TimeSpan.MaxValue);
        await Assert.That(await FirstSample.ReadAsync(NativeInput.ObserveUserActivity(TimeSpan.FromMilliseconds(IdleAfter)))).IsEqualTo(UserActivityState.Idle);
    }

    /// <summary>Checks that a time stamp in the future counts as input just now.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ObserveIdleTime_ForInputInTheFuture_IsZeroAsync()
    {
        const double Future = -30_000D;
        using var api = new InputApi(Future);

        await Assert.That(await FirstSample.ReadAsync(NativeInput.ObserveIdleTime(Interval))).IsEqualTo(TimeSpan.Zero);
        await Assert.That(await FirstSample.ReadAsync(NativeInput.ObserveUserActivity(TimeSpan.FromMilliseconds(One)))).IsEqualTo(UserActivityState.Active);
    }

    /// <summary>Checks that times outside the documented range throw.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ObserveUserActivity_WithInvalidTimes_ThrowsAsync()
    {
        const string IdleAfterName = "idleAfter";
        const string IntervalName = "interval";
        const int TooManyDays = 50;

        await Assert.That(static () => NativeInput.ObserveUserActivity(TimeSpan.Zero)).Throws<ArgumentOutOfRangeException>().WithParameterName(IdleAfterName);
        await Assert.That(static () => NativeInput.ObserveUserActivity(TimeSpan.FromDays(-One))).Throws<ArgumentOutOfRangeException>().WithParameterName(IdleAfterName);
        await Assert.That(static () => NativeInput.ObserveUserActivity(TimeSpan.FromDays(TooManyDays))).Throws<ArgumentOutOfRangeException>().WithParameterName(IdleAfterName);
        await Assert.That(static () => NativeInput.ObserveUserActivity(Interval, TimeSpan.Zero)).Throws<ArgumentOutOfRangeException>().WithParameterName(IntervalName);
        await Assert.That(static () => NativeInput.ObserveIdleTime(TimeSpan.Zero)).Throws<ArgumentOutOfRangeException>().WithParameterName(IntervalName);
    }

    /// <summary>Checks the idle time of this computer.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ObserveIdleTime_OnThisComputer_IsNotNegativeAsync() =>
        await Assert.That(await FirstSample.ReadAsync(NativeInput.ObserveIdleTime(Interval))).IsGreaterThanOrEqualTo(TimeSpan.Zero);

    /// <summary>Replaces the last input of the session.</summary>
    private sealed class InputApi : INativeInputApi, IDisposable
    {
        /// <summary>The idle times of the next reads, in milliseconds. The last one stays.</summary>
        private readonly double[] _idleTimes;

        /// <summary>The API before this one.</summary>
        private readonly INativeInputApi _previous;

        /// <summary>The number of reads.</summary>
        private int _reads;

        /// <summary>Initializes a new instance of the <see cref="InputApi"/> class.</summary>
        /// <param name="idleTimes">The idle times of the next reads, in milliseconds, or nothing when Windows does not report input.</param>
        internal InputApi(params double[] idleTimes)
        {
            _idleTimes = idleTimes;
            _previous = NativeInput.SetApiForTesting(this);
        }

        /// <inheritdoc />
        public void Dispose() => _ = NativeInput.SetApiForTesting(_previous);

        /// <inheritdoc />
        public bool GetLastInputInfo(ref LastInputInfo lastInputInfo)
        {
            if (_idleTimes.Length == 0)
            {
                return false;
            }

            var idle = _idleTimes[Math.Min(_reads, _idleTimes.Length - One)];
            _reads++;
            var time = unchecked(NativeEventTime.TickCount - (uint)(long)idle);
            lastInputInfo = MemoryMarshal.Read<LastInputInfo>(MemoryMarshal.AsBytes([lastInputInfo.Size, time]));
            return true;
        }

        /// <inheritdoc />
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public uint SendInput(Input[] inputs) => 0U;
    }
}
