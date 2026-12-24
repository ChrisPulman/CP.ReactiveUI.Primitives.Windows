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

/// <summary>Tests performance-counter validation and unavailable-value semantics.</summary>
public class PerformanceCounterQueryTests
{
    /// <summary>Counter path used to construct a query.</summary>
    private const string CounterPath = @"\Processor Information(*)\% Processor Time";

    /// <summary>Path used to query a category that is not installed.</summary>
    private const string UnknownCounterPath = @"\CP.Nonexistent.Performance.Category\Unknown Counter";

    /// <summary>Path used to query process identifiers.</summary>
    private const string ProcessIdCounterPath = @"\Process(*)\ID Process";

    /// <summary>Valid counter value used by status tests.</summary>
    private const double ValidCounterValue = 42.5D;

    /// <summary>Path of a counter without instances, whose first sample is valid.</summary>
    private const string MemoryCounterPath = @"\Memory\Available Bytes";

    /// <summary>The instance of a wildcard counter.</summary>
    private const string InstanceName = "first";

    /// <summary>The status of a counter whose data is invalid.</summary>
    private const uint InvalidData = 0xC0000BC6;

    /// <summary>The status of a query without data.</summary>
    private const uint NoData = 0x800007D5;

    /// <summary>Successful counter statuses used by disposal and validation cases.</summary>
    private static readonly string[] CounterPaths = [CounterPath];

    /// <summary>Whitespace-only invalid path used by validation.</summary>
    private static readonly string[] BlankCounterPaths = [" "];

    /// <summary>Path used to query the unknown counter category.</summary>
    private static readonly string[] UnknownCounterPaths = [UnknownCounterPath];

    /// <summary>Path used to query process identifiers.</summary>
    private static readonly string[] ProcessIdCounterPaths = [ProcessIdCounterPath];

    /// <summary>Paths of one valid and one unknown counter.</summary>
    private static readonly string[] MixedCounterPaths = [MemoryCounterPath, UnknownCounterPath];

    /// <summary>Verifies a query that cannot be opened reports its status for every path and is opened again.</summary>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    public async Task Capture_OpenFails_ReportsEveryPathAndRetries()
    {
        using var api = new FakePerformanceCounterApi { OpenStatus = NoData, Items = [(null, 0U, ValidCounterValue)] };
        using var query = new PerformanceCounterQuery(MixedCounterPaths, api);
        PerformanceCounterSample[] failed = [.. query.Capture()];
        api.OpenStatus = 0;
        var opened = query.Capture();
        _ = query.Capture();

        await Assert.That(Array.ConvertAll(failed, static sample => sample.CounterPath).SequenceEqual(MixedCounterPaths)).IsTrue();
        await Assert.That(Array.TrueForAll(failed, static sample => sample is { Status: NoData, Value: null })).IsTrue();
        await Assert.That(opened[0].Value).IsEqualTo(ValidCounterValue);
        await Assert.That(api.OpenCount).IsEqualTo(1 + 1);
    }

    /// <summary>Verifies failed collection is reported for each counter that was added, and other counters keep their own status.</summary>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    public async Task Capture_CollectFails_PreservesCounterStatus()
    {
        const uint noObject = 0xC0000BB8;
        using var api = new FakePerformanceCounterApi { AddStatuses = { [UnknownCounterPath] = noObject }, CollectStatus = NoData };
        using var query = new PerformanceCounterQuery(MixedCounterPaths, api);
        var samples = query.Capture();

        await Assert.That(samples[0].Status).IsEqualTo(NoData);
        await Assert.That(samples[0].Value).IsNull();
        await Assert.That(samples[1].Status).IsEqualTo(noObject);
        await Assert.That(samples[1].Value).IsNull();
    }

    /// <summary>Verifies an explicit instance is read from the path when object and counter names have parentheses.</summary>
    /// <param name="path">The counter path.</param>
    /// <param name="expected">The instance name.</param>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    [Arguments(MemoryCounterPath, "")]
    [Arguments(@"\PhysicalDisk(_Total)\% Idle Time", "_Total")]
    [Arguments(@"\\server\PhysicalDisk(0 C:)\% Idle Time", "0 C:")]
    [Arguments(@"\SQLServer:Databases(tempdb)\Data File(s) Size (KB)", "tempdb")]
    [Arguments(@"\TCPIP Performance Diagnostics (Per-CPU)(0)\TCP current connections", "0")]
    [Arguments(@"\Process(host(1))\ID Process", "host(1)")]
    [Arguments(@"\Process host)\ID Process", "")]
    public async Task Capture_ExplicitInstance_ReturnsNameAndValue(string path, string expected)
    {
        using var api = new FakePerformanceCounterApi { Items = [("unused", 1U, ValidCounterValue)] };
        using var query = new PerformanceCounterQuery([path], api);
        var samples = query.Capture();

        await Assert.That(samples.Count).IsEqualTo(1);
        await Assert.That(samples[0].CounterPath).IsEqualTo(path);
        await Assert.That(samples[0].InstanceName).IsEqualTo(expected);
        await Assert.That(samples[0].Status).IsEqualTo(1U);
        await Assert.That(samples[0].Value).IsEqualTo(ValidCounterValue);
    }

    /// <summary>Verifies a failed read has no value and reports the most specific status.</summary>
    /// <param name="counterStatus">The status of the counter data.</param>
    /// <param name="expected">The reported status.</param>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    [Arguments(0U, NoData)]
    [Arguments(InvalidData, InvalidData)]
    public async Task Capture_ReadFails_ReportsStatusWithoutValue(uint counterStatus, uint expected)
    {
        using var api = new FakePerformanceCounterApi { ReadStatus = NoData, Items = [(null, counterStatus, ValidCounterValue)] };
        using var query = new PerformanceCounterQuery([MemoryCounterPath], api);
        var samples = query.Capture();

        await Assert.That(samples[0].Status).IsEqualTo(expected);
        await Assert.That(samples[0].Value).IsNull();
    }

    /// <summary>Verifies instances of a wildcard counter keep their names, statuses, and values, also after new instances appeared.</summary>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    public async Task Capture_GrowingInstances_ReadsAgain()
    {
        using var api = new FakePerformanceCounterApi { GrowingReads = 1, Items = [(InstanceName, 0U, ValidCounterValue), (null, InvalidData, 1D)] };
        using var query = new PerformanceCounterQuery(CounterPaths, api);
        var samples = query.Capture();

        await Assert.That(samples.Count).IsEqualTo(api.Items.Length);
        await Assert.That(samples[0].InstanceName).IsEqualTo(InstanceName);
        await Assert.That(samples[0].Value).IsEqualTo(ValidCounterValue);
        await Assert.That(samples[1].InstanceName).IsEqualTo(string.Empty);
        await Assert.That(samples[1].Status).IsEqualTo(InvalidData);
        await Assert.That(samples[1].Value).IsNull();
    }

    /// <summary>Verifies a wildcard counter whose instances never stop growing is reported after three reads.</summary>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    public async Task Capture_InstancesKeepGrowing_ReportsStatus()
    {
        const int attempts = 3;
        using var api = new FakePerformanceCounterApi { GrowingReads = int.MaxValue, Items = [(InstanceName, 0U, ValidCounterValue)] };
        using var query = new PerformanceCounterQuery(CounterPaths, api);
        var samples = query.Capture();

        await Assert.That(samples.Count).IsEqualTo(1);
        await Assert.That(samples[0].Status).IsEqualTo(FakePerformanceCounterApi.MoreData);
        await Assert.That(samples[0].Value).IsNull();
        await Assert.That(api.ArrayReadCount).IsEqualTo(attempts);
    }

    /// <summary>Verifies failed and empty wildcard reads are one unavailable sample.</summary>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    public async Task Capture_WildcardFails_ReportsStatus()
    {
        using var unread = new FakePerformanceCounterApi { ReadStatus = InvalidData, Items = [(InstanceName, 0U, ValidCounterValue)] };
        using var unavailable = new FakePerformanceCounterApi { ProbeStatus = NoData, Items = [(InstanceName, 0U, ValidCounterValue)] };
        using var empty = new FakePerformanceCounterApi();

        await AssertUnavailableAsync(unread, InvalidData);
        await AssertUnavailableAsync(unavailable, NoData);
        await AssertUnavailableAsync(empty, FakePerformanceCounterApi.MoreData);

        static async Task AssertUnavailableAsync(FakePerformanceCounterApi api, uint expected)
        {
            using var query = new PerformanceCounterQuery(CounterPaths, api);
            var samples = query.Capture();
            await Assert.That(samples.Count).IsEqualTo(1);
            await Assert.That(samples[0].CounterPath).IsEqualTo(CounterPath);
            await Assert.That(samples[0].Status).IsEqualTo(expected);
            await Assert.That(samples[0].Value).IsNull();
        }
    }

    /// <summary>Verifies an opened query is closed once.</summary>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    public async Task Dispose_AfterCapture_ClosesQueryOnce()
    {
        using var api = new FakePerformanceCounterApi { Items = [(null, 0U, ValidCounterValue)] };
        var query = new PerformanceCounterQuery([MemoryCounterPath], api);
        _ = query.Capture();
        await Assert.That(api.CloseCount).IsEqualTo(0);
        query.Dispose();
        query.Dispose();

        await Assert.That(api.CloseCount).IsEqualTo(1);
        await Assert.That(query.Capture).Throws<ObjectDisposedException>();
    }

    /// <summary>Verifies Windows supplies the value of counters without a wildcard.</summary>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    public async Task Capture_ExplicitGauges_ReadsWindowsValues()
    {
        using var query = new PerformanceCounterQuery([MemoryCounterPath, @"\Process(Idle)\ID Process"]);
        var samples = query.Capture();

        await Assert.That(samples.Count).IsEqualTo(1 + 1);
        await Assert.That(samples[0].Status <= 1).IsTrue();
        await Assert.That(samples[0].Value > 0).IsTrue();
        await Assert.That(samples[1].InstanceName).IsEqualTo("Idle");
        await Assert.That(samples[1].Value).IsEqualTo(0D);
    }

    /// <summary>Verifies observed counters are validated and copied when the stream is created, and read by each subscription.</summary>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    public async Task Observe_Counter_EmitsWindowsValue()
    {
        var paths = new[] { MemoryCounterPath };
        var stream = PerformanceCounterMonitoring.Observe(paths, TimeSpan.FromSeconds(1));
        paths[0] = UnknownCounterPath;
        var samples = await FirstSample.ReadAsync(stream);

        await Assert.That(samples.Count).IsEqualTo(1);
        await Assert.That(samples[0].CounterPath).IsEqualTo(MemoryCounterPath);
        await Assert.That(samples[0].Value > 0).IsTrue();
        await Assert.That(static () => PerformanceCounterMonitoring.Observe(BlankCounterPaths, TimeSpan.FromSeconds(1))).Throws<ArgumentException>();
        await Assert.That(static () => PerformanceCounterMonitoring.Observe(CounterPaths, TimeSpan.Zero)).Throws<ArgumentOutOfRangeException>();
    }

    /// <summary>Verifies valid PDH statuses preserve values.</summary>
    /// <param name="status">The native status.</param>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    [Arguments(0U)]
    [Arguments(1U)]
    public async Task ValidValue_SuccessStatus_PreservesValue(uint status) =>
        await Assert.That(PerformanceCounterQuery.ValidValue(status, ValidCounterValue)).IsEqualTo(ValidCounterValue);

    /// <summary>Verifies warmup and invalid data are absent, rather than zero.</summary>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    public async Task ValidValue_InvalidData_IsNull()
    {
        await Assert.That(PerformanceCounterQuery.ValidValue(0xC0000BBAU, 0)).IsNull();
        await Assert.That(PerformanceCounterQuery.ValidValue(0U, double.NaN)).IsNull();
        await Assert.That(PerformanceCounterQuery.ValidValue(1U, double.PositiveInfinity)).IsNull();
    }

    /// <summary>Verifies disposal before initialization never acquires native resources.</summary>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    public async Task Capture_DisposedBeforeFirstRead_Throws()
    {
        var query = new PerformanceCounterQuery(CounterPaths);
        query.Dispose();
        query.Dispose();
        await Assert.That(() => query.Capture()).Throws<ObjectDisposedException>();
    }

    /// <summary>Verifies counter lists are validated eagerly.</summary>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    public async Task ValidatePaths_EmptyOrBlank_Throws()
    {
        await Assert.That(static () => PerformanceCounterQuery.ValidatePaths([])).Throws<ArgumentException>();
        await Assert.That(static () => PerformanceCounterQuery.ValidatePaths(BlankCounterPaths)).Throws<ArgumentException>();
    }

    /// <summary>Verifies paths are snapshotted before callers can mutate their collection.</summary>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    public async Task ValidatePaths_MutableInput_CopiesPaths()
    {
        var paths = new[] { CounterPath };
        var captured = PerformanceCounterQuery.ValidatePaths(paths);
        paths[0] = string.Empty;
        await Assert.That(captured[0]).IsEqualTo(CounterPath);
    }

    /// <summary>Verifies unknown native categories preserve their failure status.</summary>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    public async Task Capture_UnknownCategory_ReturnsUnavailableStatus()
    {
        using var query = new PerformanceCounterQuery(UnknownCounterPaths);
        var samples = query.Capture();
        await Assert.That(samples.Count).IsEqualTo(1);
        await Assert.That(samples[0].Value).IsNull();
        await Assert.That(samples[0].Status > 1).IsTrue();
    }

    /// <summary>Verifies wildcard PDH formatting returns named instances when the provider is installed.</summary>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    public async Task Capture_WildcardGauge_PreservesInstanceValues()
    {
        using var query = new PerformanceCounterQuery(ProcessIdCounterPaths);
        var samples = query.Capture();
        await Assert.That(samples.Count > 0).IsTrue();
        foreach (var sample in samples)
        {
            if (sample.Status <= 1)
            {
                await Assert.That(sample.InstanceName.Length > 0).IsTrue();
                await Assert.That(sample.Value.HasValue).IsTrue();
                await Assert.That(sample.Value >= 0).IsTrue();
            }
            else
            {
                await Assert.That(sample.Value).IsNull();
            }
        }
    }
}
