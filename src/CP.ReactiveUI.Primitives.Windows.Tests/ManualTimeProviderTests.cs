// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using TUnit.Assertions.Enums;

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies the clock with timers that tests move by hand.</summary>
public sealed class ManualTimeProviderTests
{
    /// <summary>The time between two steps.</summary>
    private static readonly TimeSpan Second = TimeSpan.FromSeconds(One);

    /// <summary>Verifies the clock moves only by hand, and the timestamp follows it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Advance_WithoutTimers_MovesTimeAsync()
    {
        var clock = new ManualTimeProvider();
        var start = clock.GetUtcNow();
        var timestamp = clock.GetTimestamp();
        clock.Advance(Second);

        await Assert.That(clock.GetUtcNow() - start).IsEqualTo(Second);
        await Assert.That(clock.GetElapsedTime(timestamp)).IsEqualTo(Second);
        await Assert.That(clock.GetLocalNow().Offset).IsEqualTo(TimeSpan.Zero);
    }

    /// <summary>Verifies timers run in the order of their due times and see their due time.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Advance_WithTimers_RunsThemInOrderAsync()
    {
        var clock = new ManualTimeProvider();
        var start = clock.GetUtcNow();
        List<string> runs = [];
        await using var once = clock.CreateTimer(Record, "once", Second + Second, Timeout.InfiniteTimeSpan);
        await using var periodic = clock.CreateTimer(Record, "periodic", Second, Second);
        await using var stopped = clock.CreateTimer(Record, "stopped", Timeout.InfiniteTimeSpan, Second);
        await Assert.That(clock.ActiveTimers).IsEqualTo(Two);
        clock.Advance(TimeSpan.FromSeconds(Three));

        await Assert.That(runs).IsEquivalentTo(["periodic 1", "once 2", "periodic 2", "periodic 3"], CollectionOrdering.Matching);
        await Assert.That(clock.ActiveTimers).IsEqualTo(1);

        void Record(object? name) => runs.Add($"{name} {(clock.GetUtcNow() - start).TotalSeconds}");
    }

    /// <summary>Verifies a timer that is due at once waits for the test, and can be changed and stopped.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Change_AndDispose_ControlTheTimerAsync()
    {
        var clock = new ManualTimeProvider();
        var runs = 0;
        var timer = clock.CreateTimer(_ => runs++, null, TimeSpan.Zero, TimeSpan.Zero);
        await Assert.That(runs).IsEqualTo(0);
        clock.Advance(TimeSpan.Zero);
        clock.Advance(Second);
        await Assert.That(runs).IsEqualTo(1);

        await Assert.That(timer.Change(Second, Second)).IsTrue();
        clock.Advance(Second);
        await Assert.That(runs).IsEqualTo(Two);

        await timer.DisposeAsync();
        clock.Advance(Second);
        await Assert.That(runs).IsEqualTo(Two);
        await Assert.That(timer.Change(Second, Second)).IsFalse();
        await Assert.That(clock.ActiveTimers).IsEqualTo(0);
    }
}
