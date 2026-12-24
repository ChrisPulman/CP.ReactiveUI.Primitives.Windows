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

/// <summary>Verifies the streams over the Windows providers sample immediately after a subscription.</summary>
public sealed class MonitoringStreamTests
{
    /// <summary>The longest wait for a first sample, in minutes. The hardware inventory runs ten provider queries.</summary>
    private const int TimeoutMinutes = 5;

    /// <summary>The number of provider classes in the hardware inventory.</summary>
    private const int HardwareQueryCount = 10;

    /// <summary>An interval that allows one sample per test.</summary>
    private static readonly TimeSpan Interval = TimeSpan.FromHours(1);

    /// <summary>Verifies every stream rejects an interval that no timer accepts.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task Observe_InvalidInterval_ThrowsAsync()
    {
        await Assert.That(static () => BrightnessMonitoring.Observe(TimeSpan.Zero)).Throws<ArgumentOutOfRangeException>();
        await Assert.That(static () => CpuMonitoring.Observe(TimeSpan.Zero)).Throws<ArgumentOutOfRangeException>();
        await Assert.That(static () => GraphicsMonitoring.Observe(TimeSpan.Zero)).Throws<ArgumentOutOfRangeException>();
        await Assert.That(static () => HardwareMonitoring.Observe(TimeSpan.Zero)).Throws<ArgumentOutOfRangeException>();
        await Assert.That(static () => MemoryMonitoring.Observe(TimeSpan.Zero)).Throws<ArgumentOutOfRangeException>();
        await Assert.That(static () => NetworkMonitoring.Observe(TimeSpan.Zero)).Throws<ArgumentOutOfRangeException>();
    }

    /// <summary>Verifies brightness reports each display or the reason why it is unavailable, and that the inventory matches.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task Brightness_FirstSample_ReportsDisplaysOrReasonsAsync()
    {
        var snapshot = await FirstAsync(BrightnessMonitoring.Observe(Interval));

        await Assert.That(snapshot.Timestamp.Offset).IsEqualTo(TimeSpan.Zero);
        await Assert.That(snapshot.Timestamp).IsNotEqualTo(default);
        foreach (var display in snapshot.Displays)
        {
            await Assert.That(display.Id).IsNotEmpty();
            await Assert.That(display.Current is null || display.IsSupported).IsTrue();
        }

        foreach (var error in snapshot.Errors)
        {
            await Assert.That(error).IsNotEmpty();
        }

        await Assert.That(Array.ConvertAll(BrightnessMonitoring.GetDisplays(), static display => display.Id))
            .IsEquivalentTo(Array.ConvertAll(snapshot.Displays, static display => display.Id));
    }

    /// <summary>Verifies processor counters report every logical processor.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task Cpu_FirstSample_ReportsLogicalProcessorsAsync()
    {
        var sample = await FirstAsync(CpuMonitoring.Observe(Interval));
        await Assert.That(sample.LogicalProcessorCount).IsGreaterThan(0);
        await Assert.That(sample.LogicalProcessors.Count).IsEqualTo(sample.LogicalProcessorCount);
    }

    /// <summary>Verifies graphics counters include the adapter inventory.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task Graphics_FirstSample_ReportsInventoryAsync()
    {
        var snapshot = await FirstAsync(GraphicsMonitoring.Observe(Interval));
        await Assert.That(snapshot.Inventory.Status).IsEqualTo(WmiQueryStatus.Available);
        await Assert.That(snapshot.Counters.Count).IsGreaterThan(0);
    }

    /// <summary>Verifies the hardware inventory identifies this computer and its Windows version.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task Hardware_FirstSample_IdentifiesComputerAsync()
    {
        var snapshot = await FirstAsync(HardwareMonitoring.Observe(Interval));

        await Assert.That(snapshot.Queries.Count).IsEqualTo(HardwareQueryCount);
        await Assert.That(snapshot.Queries["win32_operatingsystem"].Status).IsEqualTo(WmiQueryStatus.Available);
        await Assert.That(snapshot.OperatingSystems.Count).IsEqualTo(1);
        await Assert.That(snapshot.OperatingSystems[0].Name!).Contains("Windows");
        await Assert.That(snapshot.OperatingSystems[0].LastBootTime).IsNotNull();
        await Assert.That(snapshot.Machines.Count).IsEqualTo(1);
        await Assert.That(snapshot.Machines[0].Name!.ToUpperInvariant()).IsEqualTo(Environment.MachineName.ToUpperInvariant());
        await Assert.That(snapshot.PnpDevices.Count).IsEqualTo(snapshot.Queries["Win32_PnPEntity"].Rows.Count);
    }

    /// <summary>Verifies the memory stream reports the installed memory.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task Memory_FirstSample_ReportsPhysicalMemoryAsync()
    {
        var sample = await FirstAsync(MemoryMonitoring.Observe(Interval));
        await Assert.That(sample.TotalPhysicalBytes).IsGreaterThan(0UL);
        await Assert.That(sample.UsedPhysicalBytes).IsGreaterThan(0UL);
    }

    /// <summary>Verifies the network stream reports interfaces without a rate before the second sample.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task Network_FirstSample_HasNoRatesAsync()
    {
        var snapshot = await FirstAsync(NetworkMonitoring.Observe(Interval));
        await Assert.That(snapshot.Interfaces.Count).IsGreaterThan(0);
        foreach (var adapter in snapshot.Interfaces)
        {
            await Assert.That(adapter.ReceiveBytesPerSecond).IsNull();
            await Assert.That(adapter.SendBytesPerSecond).IsNull();
        }
    }

    /// <summary>Waits for the first value of a stream and ends the subscription.</summary>
    /// <typeparam name="T">The value type.</typeparam>
    /// <param name="source">The stream.</param>
    /// <returns>The first value. The wait fails when the stream fails.</returns>
    private static async Task<T> FirstAsync<T>(IObservable<T> source)
    {
        var first = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
        using var subscription = source.Subscribe(value => _ = first.TrySetResult(value), error => _ = first.TrySetException(error));
        return await TaskTimeout.WithinAsync(first.Task, TimeSpan.FromMinutes(TimeoutMinutes));
    }
}
