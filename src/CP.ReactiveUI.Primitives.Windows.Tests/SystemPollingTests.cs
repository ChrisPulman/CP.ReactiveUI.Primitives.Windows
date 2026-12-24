// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#if REACTIVE_TEST_SHIM
using CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring;
#else
using CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring;
#endif

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies the creation of polling streams.</summary>
public sealed class SystemPollingTests
{
    /// <summary>Verifies nothing is sampled before a subscription, and each subscription has its own sampler.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task Observe_EachSubscription_CreatesSamplerAsync()
    {
        var created = 0;
        var stream = SystemPolling.Observe(
            () =>
            {
                var number = Interlocked.Increment(ref created);
                return new DelegateSampler<int>(() => number);
            },
            TimeSpan.FromDays(1));

        await Assert.That(created).IsEqualTo(0);
        await Assert.That(await FirstSample.ReadAsync(stream)).IsEqualTo(1);
        await Assert.That(await FirstSample.ReadAsync(stream)).IsEqualTo(1 + 1);
        await Assert.That(created).IsEqualTo(1 + 1);
    }

    /// <summary>Verifies invalid arguments are rejected before a subscription.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task Observe_InvalidArguments_ThrowsAsync()
    {
        await Assert.That(static () => SystemPolling.Observe<int>(null, TimeSpan.FromSeconds(1))).Throws<ArgumentNullException>();
        await Assert.That(static () => SystemPolling.Observe(static () => new DelegateSampler<int>(static () => 0), TimeSpan.Zero)).Throws<ArgumentOutOfRangeException>();
    }

    /// <summary>Verifies the interval limits of a Windows timer.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ValidateInterval_Limits_AcceptsTimerRangeAsync()
    {
        const double Longest = uint.MaxValue - 1D;
        await Assert.That(static () => SystemPolling.ValidateInterval(TimeSpan.FromMilliseconds(1))).ThrowsNothing();
        await Assert.That(static () => SystemPolling.ValidateInterval(TimeSpan.FromMilliseconds(Longest))).ThrowsNothing();
        await Assert.That(static () => SystemPolling.ValidateInterval(TimeSpan.FromTicks(TimeSpan.TicksPerMillisecond - 1))).Throws<ArgumentOutOfRangeException>();
        await Assert.That(static () => SystemPolling.ValidateInterval(TimeSpan.FromMilliseconds(-1))).Throws<ArgumentOutOfRangeException>();
        await Assert.That(static () => SystemPolling.ValidateInterval(TimeSpan.FromMilliseconds(Longest + 1))).Throws<ArgumentOutOfRangeException>();
    }
}
