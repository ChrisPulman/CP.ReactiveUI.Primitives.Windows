// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
#if REACTIVE_TEST_SHIM
using CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring;
#else
using CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring;
#endif

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies cached readings stay current, also when the system clock changes.</summary>
public sealed class RefreshWindowTests
{
    /// <summary>The inventory refresh period of the graphics sampler, in minutes.</summary>
    private const int InventoryMinutes = 5;

    /// <summary>The number of counter paths the graphics sampler requests.</summary>
    private const int GraphicsCounterCount = 5;

    /// <summary>The number of readings after one refresh.</summary>
    private const int SecondReading = 2;

    /// <summary>The number of readings after two refreshes.</summary>
    private const int ThirdReading = 3;

    /// <summary>The fixture start time.</summary>
    private static readonly DateTimeOffset Start = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    /// <summary>Verifies a provider without a cache is read again after the clock moved back.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ProviderSlot_ClockMovedBack_ReadsAgainAsync()
    {
        var reads = 0;
        using var slot = new ProviderSlot<int>(
            true,
            () => new DelegateSampler<int>(() =>
            {
                reads++;
                return reads;
            }),
            TimeSpan.Zero);

        await Assert.That(slot.Capture(Start).Value).IsEqualTo(1);
        await Assert.That(slot.Capture(Start.AddHours(-1)).Value).IsEqualTo(SecondReading);
        await Assert.That(reads).IsEqualTo(SecondReading);
    }

    /// <summary>Verifies the adapter inventory is kept for its period and read again after the clock moved back.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task GraphicsSampler_Inventory_RefreshesAfterPeriodOrClockChangeAsync()
    {
        var clock = new ManualTimeProvider { Now = Start };
        var reads = 0;
        var counters = new FakeCounters();
        var sampler = new GraphicsSampler(
            counters,
            () =>
            {
                reads++;
                return new(WmiQueryStatus.Available, []);
            },
            clock);

        var first = sampler.Capture();
        clock.Now = Start.AddMinutes(InventoryMinutes).AddTicks(-1);
        await Assert.That(sampler.Capture().Inventory).IsSameReferenceAs(first.Inventory);
        await Assert.That(reads).IsEqualTo(1);

        clock.Now = Start.AddMinutes(InventoryMinutes);
        _ = sampler.Capture();
        await Assert.That(reads).IsEqualTo(SecondReading);

        clock.Now = Start.AddHours(-1);
        _ = sampler.Capture();
        await Assert.That(reads).IsEqualTo(ThirdReading);

        sampler.Dispose();
        await Assert.That(counters.IsDisposed).IsTrue();
    }

    /// <summary>Verifies the sampler over the Windows providers reads the inventory and reports every requested counter.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task GraphicsMonitoring_Capture_ReadsWindowsProvidersAsync()
    {
        var snapshot = GraphicsMonitoring.Capture();

        // A counter that Windows does not have still returns one sample with its status.
        await Assert.That(snapshot.Counters.Count).IsGreaterThanOrEqualTo(GraphicsCounterCount);
        await Assert.That(snapshot.Inventory.Status).IsEqualTo(WmiQueryStatus.Available);
    }

    /// <summary>Supplies a time that the test sets.</summary>
    private sealed class ManualTimeProvider : TimeProvider
    {
        /// <summary>Gets or sets the current time.</summary>
        internal DateTimeOffset Now { get; set; }

        /// <inheritdoc />
        public override DateTimeOffset GetUtcNow() => Now;
    }

    /// <summary>Provides no counters and records its disposal.</summary>
    private sealed class FakeCounters : ISystemSampler<IReadOnlyList<PerformanceCounterSample>>
    {
        /// <summary>Gets a value indicating whether the counters are released.</summary>
        internal bool IsDisposed { get; private set; }

        /// <inheritdoc />
        public IReadOnlyList<PerformanceCounterSample> Capture() => [];

        /// <inheritdoc />
        public void Dispose() => IsDisposed = true;
    }
}
