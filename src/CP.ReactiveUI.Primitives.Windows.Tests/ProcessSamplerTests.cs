// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using System.ComponentModel;
using System.Diagnostics;
using System.Security.Principal;
using Microsoft.Win32.SafeHandles;
#if REACTIVE_TEST_SHIM
using CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring;
#else
using CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring;
#endif

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Process telemetry delta, identity and error isolation tests.</summary>
public class ProcessSamplerTests
{
    /// <summary>The SampleSeconds test value.</summary>
    private const int SampleSeconds = 2;

    /// <summary>The ProcessorCount test value.</summary>
    private const int ProcessorCount = 4;

    /// <summary>The AccessDenied test value.</summary>
    private const int AccessDenied = 5;

    /// <summary>The ExpectedCpuPercent test value.</summary>
    private const int ExpectedCpuPercent = 25;

    /// <summary>The AvailableMemory test value.</summary>
    private const int AvailableMemory = 42;

    /// <summary>The InitialReadBytes test value.</summary>
    private const int InitialReadBytes = 100;

    /// <summary>The InitialWriteBytes test value.</summary>
    private const int InitialWriteBytes = 200;

    /// <summary>The ExpectedWriteRate test value.</summary>
    private const int ExpectedWriteRate = 300;

    /// <summary>The CurrentReadBytes test value.</summary>
    private const int CurrentReadBytes = 500;

    /// <summary>The CurrentWriteBytes test value.</summary>
    private const int CurrentWriteBytes = 800;

    /// <summary>The SampleYear test value.</summary>
    private const int SampleYear = 2026;

    /// <summary>Checks machine-normalized CPU and I/O deltas.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task ApplyRates_SameLifetime_NormalizesCpuAndIo()
    {
        var start = new DateTimeOffset(SampleYear, 1, 1, 0, 0, 0, TimeSpan.Zero);
        var previous = new ProcessInfo { ProcessId = 1, StartTimeUtc = start, TotalProcessorTime = TimeSpan.FromSeconds(SampleSeconds), ReadBytes = InitialReadBytes, WriteBytes = InitialWriteBytes };

        var current = new ProcessInfo { ProcessId = 1, StartTimeUtc = start, TotalProcessorTime = TimeSpan.FromSeconds(ProcessorCount), ReadBytes = CurrentReadBytes, WriteBytes = CurrentWriteBytes };

        ProcessSampler.ApplyRates(current, previous, SampleSeconds, ProcessorCount);
        await Assert.That(current.CpuUsagePercent).IsEqualTo(ExpectedCpuPercent);
        await Assert.That(current.ReadBytesPerSecond).IsEqualTo(InitialWriteBytes);
        await Assert.That(current.WriteBytesPerSecond).IsEqualTo(ExpectedWriteRate);
    }

    /// <summary>Checks that recycled identifiers never inherit old counters.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task ApplyRates_RecycledIdentifier_HasNoRates()
    {
        var previous = new ProcessInfo { ProcessId = 1, StartTimeUtc = new DateTimeOffset(SampleYear, 1, 1, 0, 0, 0, TimeSpan.Zero), TotalProcessorTime = TimeSpan.Zero, ReadBytes = 1 };

        var current = new ProcessInfo
        {
            ProcessId = 1,
            StartTimeUtc = previous.StartTimeUtc.GetValueOrDefault().AddSeconds(1),
            TotalProcessorTime = TimeSpan.FromSeconds(1),
            ReadBytes = InitialReadBytes,
        };

        ProcessSampler.ApplyRates(current, previous, 1, 1);
        await Assert.That(current.CpuUsagePercent).IsNull();
        await Assert.That(current.ReadBytesPerSecond).IsNull();
    }

    /// <summary>Checks that counter resets and invalid timing remain unavailable.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task ApplyRates_ResetCounters_DoesNotUnderflow()
    {
        var previous = new ProcessInfo { ProcessId = 1, StartTimeUtc = new DateTimeOffset(SampleYear, 1, 1, 0, 0, 0, TimeSpan.Zero), ReadBytes = InitialReadBytes };

        var current = new ProcessInfo { ProcessId = 1, StartTimeUtc = previous.StartTimeUtc, ReadBytes = 1 };

        ProcessSampler.ApplyRates(current, previous, 1, 1);
        await Assert.That(current.ReadBytesPerSecond).IsNull();
        ProcessSampler.ApplyRates(current, previous, 0, 1);
        await Assert.That(current.CpuUsagePercent).IsNull();
    }

    /// <summary>Checks field errors are isolated and recorded.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task ReadField_AccessDenied_ReturnsUnavailableAndError()
    {
        var errors = new List<string>();
        var value = ProcessSampler.ReadField<long?>(static () => throw new Win32Exception(AccessDenied), "Memory", errors);
        await Assert.That(value).IsNull();
        await Assert.That(errors.Count).IsEqualTo(1);
        var available = ProcessSampler.ReadField<long?>(static () => AvailableMemory, "Memory", errors);
        await Assert.That(available).IsEqualTo(AvailableMemory);
    }

    /// <summary>Checks a process that exits during capture leaves a field-specific error.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task ReadField_ProcessExited_ReturnsUnavailableAndError()
    {
        var errors = new List<string>();
        var value = ProcessSampler.ReadField<int?>(static () => throw new InvalidOperationException("Process exited."), "Threads", errors);
        await Assert.That(value).IsNull();
        await Assert.That(errors.Count).IsEqualTo(1);
    }

    /// <summary>Checks an account without a name leaves a field error instead of ending the capture.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task ReadField_UnmappedIdentity_ReturnsUnavailableAndError()
    {
        var errors = new List<string>();
        var value = ProcessSampler.ReadField<string>(static () => throw new IdentityNotMappedException("unmapped"), nameof(ProcessInfo.UserName), errors);
        await Assert.That(value).IsNull();
        await Assert.That(errors.Count).IsEqualTo(1);
        await Assert.That(errors[0]).Contains("unmapped");
    }

    /// <summary>Checks a deleted account is identified by its security identifier.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task ReadAccountName_UnmappedIdentity_ReturnsSecurityIdentifier()
    {
        const string identifier = "S-1-5-21-1-2-3-1001";
        var named = ProcessSampler.ReadAccountName(null, "account", static name => name);
        var unmapped = ProcessSampler.ReadAccountName(identifier, 0, static _ => throw new IdentityNotMappedException());
        var anonymous = ProcessSampler.ReadAccountName(null, 0, static _ => throw new IdentityNotMappedException());

        await Assert.That(named).IsEqualTo("account");
        await Assert.That(unmapped).IsEqualTo(identifier);
        await Assert.That(anonymous).IsNull();
    }

    /// <summary>Checks the reported architecture, which needs a direct query only for a process outside WOW64 on Arm64.</summary>
    /// <param name="processMachine">The WOW64 machine type.</param>
    /// <param name="nativeMachine">The machine type of Windows.</param>
    /// <param name="queriedMachine">The directly queried machine type, or zero when the query fails.</param>
    /// <param name="expected">The expected architecture.</param>
    /// <param name="expectedQueries">The expected number of direct queries.</param>
    /// <returns>The asynchronous test.</returns>
    [Test]
    [Arguments(0, 0xAA64, 0x8664, "x64", 1)]
    [Arguments(0, 0xAA64, 0xAA64, "arm64", 1)]
    [Arguments(0, 0xAA64, 0, "arm64", 1)]
    [Arguments(0x014C, 0xAA64, 0, "x86", 0)]
    [Arguments(0x01C4, 0xAA64, 0, "arm", 0)]
    [Arguments(0x014C, 0x8664, 0, "x86", 0)]
    [Arguments(0, 0x8664, 0, "x64", 0)]
    [Arguments(0, 0x0001, 0, "unknown", 0)]
    [Arguments(0, 0x0200, 0, "unknown", 0)]
    public async Task ReadArchitecture_MachineTypes_ReturnsRunningArchitecture(
        int processMachine,
        int nativeMachine,
        int queriedMachine,
        string expected,
        int expectedQueries)
    {
        using var process = new SafeProcessHandle(IntPtr.Zero, ownsHandle: false);
        var queries = 0;
        var architecture = ProcessSampler.ReadArchitecture(process, (ushort)processMachine, (ushort)nativeMachine, handle =>
        {
            queries += ReferenceEquals(handle, process) ? 1 : 0;
            return queriedMachine == 0 ? null : (ushort)queriedMachine;
        });

        await Assert.That(architecture).IsEqualTo(expected);
        await Assert.That(queries).IsEqualTo(expectedQueries);
    }

    /// <summary>Checks the direct query reports the machine of a running process and fails without a process.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task QueryMachine_CurrentProcess_MatchesRunningArchitecture()
    {
        using var current = Process.GetCurrentProcess();
        using var missing = new SafeProcessHandle(IntPtr.Zero, ownsHandle: false);
        var machine = ProcessSampler.QueryMachine(current.SafeHandle);

        // Windows before build 22000 does not support the query.
        await Assert.That(machine is null || machine != 0).IsTrue();
        await Assert.That(ProcessSampler.QueryMachine(missing)).IsNull();
    }

    /// <summary>Checks unavailable creation times do not connect unrelated process counters.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task ApplyRates_UnknownCreationTime_HasNoRates()
    {
        var previous = new ProcessInfo { ProcessId = 1, ReadBytes = 1 };
        var current = new ProcessInfo { ProcessId = 1, ReadBytes = InitialReadBytes };
        ProcessSampler.ApplyRates(current, previous, 1, 1);
        await Assert.That(current.ReadBytesPerSecond).IsNull();
    }

    /// <summary>Checks counters connect only samples of one process with known creation times.</summary>
    /// <param name="processId">The current process identifier.</param>
    /// <param name="hasPreviousStart">Whether the earlier creation time is known.</param>
    /// <param name="elapsedSeconds">The time between the samples.</param>
    /// <param name="processorCount">The number of processors.</param>
    /// <returns>The asynchronous test.</returns>
    [Test]
    [Arguments(2, true, 1D, 1)]
    [Arguments(1, false, 1D, 1)]
    [Arguments(1, true, 0D, 1)]
    [Arguments(1, true, 1D, 0)]
    public async Task ApplyRates_UnrelatedSamples_HasNoRates(int processId, bool hasPreviousStart, double elapsedSeconds, int processorCount)
    {
        var start = new DateTimeOffset(SampleYear, 1, 1, 0, 0, 0, TimeSpan.Zero);
        var previous = new ProcessInfo { ProcessId = 1, StartTimeUtc = hasPreviousStart ? start : null, TotalProcessorTime = TimeSpan.Zero, ReadBytes = 1 };
        var current = new ProcessInfo { ProcessId = processId, StartTimeUtc = start, TotalProcessorTime = TimeSpan.FromSeconds(1), ReadBytes = InitialReadBytes };
        ProcessSampler.ApplyRates(current, previous, elapsedSeconds, processorCount);

        await Assert.That(current.CpuUsagePercent).IsNull();
        await Assert.That(current.ReadBytesPerSecond).IsNull();
    }

    /// <summary>Checks a process identifier must be positive.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task Constructor_InvalidIdentifier_Throws()
    {
        await Assert.That(static () => new ProcessSampler(0)).Throws<ArgumentOutOfRangeException>();
        await Assert.That(static () => ProcessMonitoring.Capture(-1)).Throws<ArgumentOutOfRangeException>();
    }

    /// <summary>Checks counters that Windows denies stay unavailable and each records its error.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task ReadCounters_HandleWithoutQueryAccess_RecordsEachError()
    {
        using var current = Process.GetCurrentProcess();
        using var waitOnly = new SafeProcessHandle(Kernel32Api.OpenProcess(ProcessAccessRights.Synchronize, false, current.Id), ownsHandle: true);
        var sample = new ProcessInfo();
        var errors = new List<string>();
        ProcessSampler.ReadCounters(waitOnly, sample, errors);

        await Assert.That(waitOnly.IsInvalid).IsFalse();
        await Assert.That(string.Join("|", errors.ConvertAll(static error => error.Split(':')[0]))).IsEqualTo("I/O counters|Page faults|Architecture");
        await Assert.That(sample.ReadBytes).IsNull();
        await Assert.That(sample.WriteOperations).IsNull();
        await Assert.That(sample.PageFaultCount).IsNull();
        await Assert.That(sample.Architecture).IsNull();
    }

    /// <summary>Checks the account of a missing process reports the Windows error.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task ReadUser_MissingProcess_ReportsWindowsError()
    {
        const int invalidHandle = 6;
        using var missing = new SafeProcessHandle(IntPtr.Zero, ownsHandle: false);

        var error = await Assert.That(() => ProcessSampler.ReadUser(missing)).Throws<Win32Exception>();

        await Assert.That(error!.NativeErrorCode).IsEqualTo(invalidHandle);
    }

    /// <summary>Checks a second capture of a process has rates against the first.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task Capture_Twice_CalculatesRates()
    {
        const double fullUsage = 100D;
        using var current = Process.GetCurrentProcess();
        using var sampler = new ProcessSampler(current.Id);
        var first = sampler.Capture().Processes[0];
        var second = sampler.Capture().Processes[0];

        await Assert.That(first.ReadBytesPerSecond).IsNull();
        await Assert.That(second.StartTimeUtc).IsEqualTo(first.StartTimeUtc);
        await Assert.That(second.ReadBytesPerSecond >= 0).IsTrue();
        await Assert.That(second.WriteBytesPerSecond >= 0).IsTrue();
        await Assert.That(second.CpuUsagePercent is >= 0 and <= fullUsage).IsTrue();
    }

    /// <summary>Checks the inventory lists every process once, with protected ones that deny their details.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task Capture_EveryProcess_ListsCurrentAndIdleProcess()
    {
        using var current = Process.GetCurrentProcess();
        var snapshot = ProcessMonitoring.Capture();
        ProcessInfo[] processes = [.. snapshot.Processes];
        var identifiers = new HashSet<int>(Array.ConvertAll(processes, static process => process.ProcessId));
        var idle = Array.Find(processes, static process => process.ProcessId == 0);
        string[] errors = [.. idle!.Errors];

        await Assert.That(identifiers.Contains(current.Id)).IsTrue();
        await Assert.That(identifiers.Count).IsEqualTo(processes.Length);
        await Assert.That(Array.Exists(errors, static error => error.StartsWith("Native telemetry:", StringComparison.Ordinal))).IsTrue();
        await Assert.That(idle.UserName).IsNull();
        await Assert.That(snapshot.ExtendedIdentityResult).IsNull();
    }

    /// <summary>Checks extended identity adds the command line when the provider answers in time.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task Capture_ExtendedIdentity_ReportsProviderResult()
    {
        using var current = Process.GetCurrentProcess();
        var snapshot = ProcessMonitoring.Capture(current.Id, true);
        var sample = snapshot.Processes[0];
        var isAvailable = snapshot.ExtendedIdentityResult?.Status == WmiQueryStatus.Available;

        await Assert.That(snapshot.ExtendedIdentityResult).IsNotNull();
        await Assert.That(sample.ParentProcessId.HasValue || !isAvailable).IsTrue();
        await Assert.That(!string.IsNullOrEmpty(sample.CommandLine) || !isAvailable).IsTrue();
    }

    /// <summary>Checks streams start with the selected processes.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task Observe_Windows_EmitsSelectedProcesses()
    {
        using var current = Process.GetCurrentProcess();
        var every = await FirstSample.ReadAsync(ProcessMonitoring.Observe(TimeSpan.FromMinutes(1)));
        var single = await FirstSample.ReadAsync(ProcessMonitoring.Observe(TimeSpan.FromMinutes(1), current.Id));

        ProcessInfo[] processes = [.. every.Processes];
        await Assert.That(Array.Exists(processes, process => process.ProcessId == current.Id)).IsTrue();
        await Assert.That(single.Processes.Count).IsEqualTo(1);
        await Assert.That(single.Processes[0].ProcessId).IsEqualTo(current.Id);
        await Assert.That(single.Timestamp.Offset).IsEqualTo(TimeSpan.Zero);
    }

    /// <summary>Checks a read-only capture includes the current process without mutation.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task Capture_CurrentProcess_ReturnsIdentityAndMemory()
    {
        using var current = Process.GetCurrentProcess();
        var snapshot = ProcessMonitoring.Capture(current.Id);
        await Assert.That(snapshot.Processes.Count).IsEqualTo(1);
        var sample = snapshot.Processes[0];
        await Assert.That(sample.ProcessId).IsEqualTo(current.Id);
        await Assert.That(sample.StartTimeUtc.HasValue).IsTrue();
        await Assert.That(sample.WorkingSetBytes > 0).IsTrue();
        await Assert.That(sample.CpuUsagePercent).IsNull();
        await Assert.That(sample.ReadBytes).IsNotNull();
        await Assert.That(sample.WriteBytes).IsNotNull();
        await Assert.That(sample.PageFaultCount).IsNotNull();
        await Assert.That(sample.Architecture).IsNotNull();
        await Assert.That(sample.UserName).IsNotNull();
    }

    /// <summary>Checks provider identity is applied only to the same process lifetime.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task ApplyIdentity_MatchingLifetime_AddsParentAndCommandLine()
    {
        const uint matching = 1U;
        const uint recycled = 2U;
        const uint unknownStart = 3U;
        const uint missing = 4U;
        const string creation = "20260101000000.123456+000";
        const int creationTicks = 1_234_567;
        var start = new DateTimeOffset(SampleYear, 1, 1, 0, 0, 0, TimeSpan.Zero).AddTicks(creationTicks);
        var samples = new Dictionary<int, ProcessInfo>
        {
            [(int)matching] = new() { StartTimeUtc = start },
            [(int)recycled] = new() { StartTimeUtc = start.AddSeconds(1) },
            [(int)unknownStart] = new(),
        };
        WmiRow[] rows =
        [
            CreateIdentity(matching, creation),
            CreateIdentity(recycled, creation),
            CreateIdentity(unknownStart, creation),
            CreateIdentity(missing, creation),
            CreateIdentity(uint.MaxValue, creation),
            CreateIdentity(null, creation),
        ];
        ProcessSampler.ApplyIdentity(new(WmiQueryStatus.Available, rows), samples);

        await Assert.That(samples[(int)matching].ParentProcessId).IsEqualTo(uint.MaxValue);
        await Assert.That(samples[(int)matching].CommandLine).IsEqualTo("fixture.exe");
        await Assert.That(samples[(int)recycled].ParentProcessId).IsNull();
        await Assert.That(samples[(int)recycled].CommandLine).IsNull();
        await Assert.That(samples[(int)unknownStart].ParentProcessId).IsNull();
    }

    /// <summary>Checks an invalid creation date is recorded, and a missing date is not an error.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task ApplyIdentity_InvalidCreationDate_RecordsError()
    {
        const uint invalid = 1U;
        const uint missing = 2U;
        var start = new DateTimeOffset(SampleYear, 1, 1, 0, 0, 0, TimeSpan.Zero);
        var samples = new Dictionary<int, ProcessInfo> { [(int)invalid] = new() { StartTimeUtc = start }, [(int)missing] = new() { StartTimeUtc = start } };
        ProcessSampler.ApplyIdentity(new(WmiQueryStatus.Available, [CreateIdentity(invalid, "invalid"), CreateIdentity(missing, null)]), samples);

        await Assert.That(samples[(int)invalid].Errors.Count).IsEqualTo(1);
        await Assert.That(samples[(int)invalid].ParentProcessId).IsNull();
        await Assert.That(samples[(int)missing].Errors.Count).IsEqualTo(0);
        await Assert.That(samples[(int)missing].ParentProcessId).IsNull();
    }

    /// <summary>Creates a provider identity row.</summary>
    /// <param name="processId">The process identifier.</param>
    /// <param name="creation">The CIM creation date.</param>
    /// <returns>The row.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static WmiRow CreateIdentity(uint? processId, string? creation) =>
        FakeWmiConnection.CreateRow(("ProcessId", processId), ("ParentProcessId", uint.MaxValue), ("CommandLine", "fixture.exe"), ("CreationDate", creation));
}
