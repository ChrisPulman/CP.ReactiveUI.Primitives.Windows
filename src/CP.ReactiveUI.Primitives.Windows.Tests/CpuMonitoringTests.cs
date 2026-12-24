// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#if REACTIVE_TEST_SHIM
using CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring;
#else
using CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring;
#endif

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies CPU instance mapping and unavailable rate handling.</summary>
public sealed class CpuMonitoringTests
{
    /// <summary>The utilization counter path.</summary>
    private const string UtilizationPath = @"\Processor Information(*)\% Processor Time";

    /// <summary>The frequency counter path.</summary>
    private const string FrequencyPath = @"\Processor Information(*)\Processor Frequency";

    /// <summary>The counter instance that combines every processor.</summary>
    private const string TotalInstance = "_Total";

    /// <summary>The identity of the first fixture processor.</summary>
    private const string FirstProcessor = "0,2";

    /// <summary>A valid processor frequency in megahertz.</summary>
    private const double Frequency = 3600D;

    /// <summary>A valid utilization percentage.</summary>
    private const double Utilization = 40D;

    /// <summary>Processor groups are parsed independently of the current culture.</summary>
    /// <param name="identity">The logical processor identity.</param>
    /// <param name="expectedGroup">The expected processor group.</param>
    /// <param name="expectedProcessor">The expected group-relative processor number.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("2,17", 2, 17)]
    public async Task ProcessorIdentity_MapsGroupAndProcessor(string identity, int expectedGroup, int expectedProcessor)
    {
        await Assert.That(CpuSampler.TryParseProcessorIdentity(identity, out var group, out var processor)).IsTrue();
        await Assert.That(group).IsEqualTo(expectedGroup);
        await Assert.That(processor).IsEqualTo(expectedProcessor);
    }

    /// <summary>Aggregate and malformed identities cannot become logical processor entries.</summary>
    /// <param name="identity">The invalid identity.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("_Total")]
    [Arguments("0,_Total")]
    [Arguments("0")]
    [Arguments("-1,2")]
    [Arguments("0,1,2")]
    public async Task ProcessorIdentity_RejectsAggregateAndMalformed(string identity) =>
        await Assert.That(CpuSampler.TryParseProcessorIdentity(identity, out _, out _)).IsFalse();

    /// <summary>Invalid or absent rates remain unavailable.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task NormalizePercentage_PreservesUnavailable()
    {
        await Assert.That(CpuSampler.NormalizePercentage(null)).IsNull();
        await Assert.That(CpuSampler.NormalizePercentage(double.NaN)).IsNull();
        await Assert.That(CpuSampler.NormalizePercentage(double.PositiveInfinity)).IsNull();
    }

    /// <summary>Formatted percentages are bounded to a logical processor's capacity.</summary>
    /// <param name="input">The formatted percentage.</param>
    /// <param name="expected">The bounded percentage.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(-10D, 0D)]
    [Arguments(110D, 100D)]
    [Arguments(37.5D, 37.5D)]
    public async Task NormalizePercentage_ClampsBounds(double input, double expected) =>
        await Assert.That(CpuSampler.NormalizePercentage(input)).IsEqualTo(expected);

    /// <summary>Counters of one processor are combined, and processors are sorted by group and number.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Sampler_Counters_AreCombinedAndSorted()
    {
        var counters = new FakeCounters(
            (UtilizationPath, "1,0", null),
            (UtilizationPath, "0,10", null),
            (UtilizationPath, FirstProcessor, Utilization),
            (UtilizationPath, "0,_Total", Frequency),
            (UtilizationPath, TotalInstance, Utilization),
            (FrequencyPath, FirstProcessor, Frequency),
            ("unknown", FirstProcessor, 1D));
        var sampler = new CpuSampler(counters);
        var sample = sampler.Capture();
        var order = new List<string>();
        foreach (var processor in sample.LogicalProcessors)
        {
            order.Add(processor.InstanceName);
        }

        await Assert.That(string.Join(";", order)).IsEqualTo("0,2;0,10;1,0");
        await Assert.That(sample.LogicalProcessorCount).IsEqualTo(order.Count);
        await Assert.That(sample.LogicalProcessors[0].Utilization.TotalPercent).IsEqualTo(Utilization);
        await Assert.That(sample.LogicalProcessors[0].Utilization.UserPercent).IsNull();
        await Assert.That(sample.LogicalProcessors[0].FrequencyMegahertz).IsEqualTo(Frequency);
        await Assert.That(sample.Total.TotalPercent).IsEqualTo(Utilization);
        await Assert.That(counters.IsDisposed).IsFalse();
        sampler.Dispose();
        await Assert.That(counters.IsDisposed).IsTrue();
    }

    /// <summary>A frequency that is missing, not positive or not finite is unavailable, as is a missing total.</summary>
    /// <param name="frequency">The reported frequency.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(null)]
    [Arguments(0D)]
    [Arguments(-1D)]
    [Arguments(double.NaN)]
    [Arguments(double.PositiveInfinity)]
    public async Task Sampler_InvalidFrequency_IsUnavailable(double? frequency)
    {
        using var sampler = new CpuSampler(new FakeCounters((FrequencyPath, FirstProcessor, frequency)));
        var sample = sampler.Capture();

        await Assert.That(sample.LogicalProcessorCount).IsEqualTo(1);
        await Assert.That(sample.LogicalProcessors[0].FrequencyMegahertz).IsNull();
        await Assert.That(sample.Total.TotalPercent).IsNull();
    }

    /// <summary>The real Windows provider discovers individual processor identities.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Capture_DiscoversLogicalProcessors()
    {
        var sample = CpuMonitoring.Capture();
        await Assert.That(sample.LogicalProcessorCount > 0).IsTrue();
        await Assert.That(sample.LogicalProcessors.Count).IsEqualTo(sample.LogicalProcessorCount);
        foreach (var processor in sample.LogicalProcessors)
        {
            await Assert.That(processor.GroupNumber >= 0).IsTrue();
            await Assert.That(processor.ProcessorNumber >= 0).IsTrue();
        }
    }

    /// <summary>Provides fixed counter values and records their release.</summary>
    /// <param name="values">The path, instance and value of each counter.</param>
    private sealed class FakeCounters(params (string Path, string Instance, double? Value)[] values) : ISystemSampler<IReadOnlyList<PerformanceCounterSample>>
    {
        /// <summary>Gets a value indicating whether the counters are released.</summary>
        internal bool IsDisposed { get; private set; }

        /// <inheritdoc />
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IReadOnlyList<PerformanceCounterSample> Capture() =>
            Array.ConvertAll(values, static value => new PerformanceCounterSample { CounterPath = value.Path, InstanceName = value.Instance, Value = value.Value });

        /// <inheritdoc />
        public void Dispose() => IsDisposed = true;
    }
}
