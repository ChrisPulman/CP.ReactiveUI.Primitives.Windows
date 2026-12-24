// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>
/// A clock with timers that a test moves by hand. Timers run on the thread that calls <see cref="Advance"/>, one after the other in the
/// order of their due times. A timer that is due at once also waits for the next call. <see cref="ManualClock"/> is the version without timers.
/// </summary>
internal sealed class ManualTimeProvider : TimeProvider
{
    /// <summary>Synchronizes the time and the timers. It is never held while a timer runs.</summary>
    private readonly Lock _gate = new();

    /// <summary>The timers that will run.</summary>
    private readonly List<ManualTimer> _timers = [];

    /// <summary>The current time.</summary>
    private DateTimeOffset _now = new(2026, 1, 2, 3, 4, 5, TimeSpan.Zero);

    /// <inheritdoc />
    public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;

    /// <inheritdoc />
    public override long TimestampFrequency => TimeSpan.TicksPerSecond;

    /// <summary>Gets the number of timers that will run, so a test can check that the code under test stopped its timers.</summary>
    internal int ActiveTimers
    {
        get
        {
            lock (_gate)
            {
                return _timers.Count;
            }
        }
    }

    /// <inheritdoc />
    public override DateTimeOffset GetUtcNow()
    {
        lock (_gate)
        {
            return _now;
        }
    }

    /// <inheritdoc />
    public override long GetTimestamp() => GetUtcNow().Ticks;

    /// <inheritdoc />
    public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
    {
        var timer = new ManualTimer(this, callback, state);
        _ = timer.Change(dueTime, period);
        return timer;
    }

    /// <summary>Moves the clock and runs the timers that become due. Each timer sees its due time as the current time.</summary>
    /// <param name="time">The time to add. Zero runs the timers that are already due.</param>
    internal void Advance(TimeSpan time)
    {
        var target = GetUtcNow() + time;
        while (TakeNext(target) is { } timer)
        {
            timer.Run();
        }

        lock (_gate)
        {
            _now = target;
        }
    }

    /// <summary>Takes the next due timer, moves the clock to its due time, and plans its next run.</summary>
    /// <param name="target">The time until which timers run.</param>
    /// <returns>The timer, or null when no more timer is due.</returns>
    private ManualTimer? TakeNext(DateTimeOffset target)
    {
        lock (_gate)
        {
            ManualTimer? next = null;
            foreach (var timer in _timers)
            {
                if (timer.Due <= target && (next is null || timer.Due < next.Due))
                {
                    next = timer;
                }
            }

            if (next is null)
            {
                return null;
            }

            _now = next.Due;
            if (next.Period > TimeSpan.Zero)
            {
                next.Due += next.Period;
            }
            else
            {
                _ = _timers.Remove(next);
            }

            return next;
        }
    }

    /// <summary>A timer of the manual clock.</summary>
    /// <param name="owner">The clock.</param>
    /// <param name="callback">The method to run.</param>
    /// <param name="state">The argument of the method.</param>
    private sealed class ManualTimer(ManualTimeProvider owner, TimerCallback callback, object? state) : ITimer
    {
        /// <summary>Whether the timer has ended.</summary>
        private bool _isDisposed;

        /// <summary>Gets or sets the time of the next run.</summary>
        internal DateTimeOffset Due { get; set; }

        /// <summary>Gets the time between two runs. Zero or less runs the timer once.</summary>
        internal TimeSpan Period { get; private set; }

        /// <inheritdoc />
        public bool Change(TimeSpan dueTime, TimeSpan period)
        {
            lock (owner._gate)
            {
                _ = owner._timers.Remove(this);
                if (_isDisposed)
                {
                    return false;
                }

                Period = period;
                if (dueTime >= TimeSpan.Zero)
                {
                    Due = owner._now + dueTime;
                    owner._timers.Add(this);
                }

                return true;
            }
        }

        /// <inheritdoc />
        public void Dispose()
        {
            lock (owner._gate)
            {
                _isDisposed = true;
                _ = owner._timers.Remove(this);
            }
        }

        /// <inheritdoc />
        public ValueTask DisposeAsync()
        {
            Dispose();
            return default;
        }

        /// <summary>Runs the method.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal void Run() => callback(state);
    }
}
