// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Security.Principal;

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring;
#endif

/// <summary>Owns process rate baselines for one polling subscription.</summary>
internal sealed class ProcessSampler : ISystemSampler<ProcessSnapshot>
{
    /// <summary>The percentage scale.</summary>
    private const int PercentScale = 100;

    /// <summary>The Arm64 image machine type.</summary>
    private const ushort Arm64Machine = 0xAA64;

    /// <summary>The information class that returns the machine type of a process.</summary>
    private const int ProcessMachineTypeInfo = 9;

    /// <summary>The bounded identity query timeout.</summary>
    private static readonly TimeSpan IdentityTimeout = TimeSpan.FromSeconds(2);

    /// <summary>The optional process selection.</summary>
    private readonly int? _processId;

    /// <summary>Whether optional WMI identity is requested.</summary>
    private readonly bool _includeExtendedIdentity;

    /// <summary>The previous samples keyed by identifier.</summary>
    private Dictionary<int, ProcessInfo> _previous = new();

    /// <summary>The previous monotonic capture time.</summary>
    private long _previousTicks;

    /// <summary>Initializes a new instance of the <see cref="ProcessSampler"/> class.</summary>
    /// <param name="processId">The optional process selection.</param>
    /// <param name="includeExtendedIdentity">Whether to query extended WMI identity.</param>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when <c>processId is &lt;= 0</c>.</exception>
    internal ProcessSampler(int? processId = null, bool includeExtendedIdentity = false)
    {
        if (processId is <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(processId));
        }

        _processId = processId;
        _includeExtendedIdentity = includeExtendedIdentity;
    }

    /// <summary>Captures selected processes while retaining independent per-field errors.</summary>
    /// <returns>The current inventory.</returns>
    public ProcessSnapshot Capture()
    {
        var ticks = Stopwatch.GetTimestamp();
        var elapsed = _previousTicks == 0 ? 0 : (ticks - _previousTicks) / (double)Stopwatch.Frequency;
        var result = new List<ProcessInfo>();
        var next = new Dictionary<int, ProcessInfo>();
        var processes = Process.GetProcesses();
        var processorCount = checked((int)ProcessNative.NativeMethods.GetActiveProcessorCount(ushort.MaxValue));
        foreach (var process in processes)
        {
            using (process)
            {
                var id = process.Id;
                if (_processId.HasValue && id != _processId.Value)
                {
                    continue;
                }

                var sample = Read(process);
                if (_previous.TryGetValue(id, out var previous))
                {
                    ApplyRates(sample, previous, elapsed, processorCount);
                }

                result.Add(sample);
                next[id] = sample;
            }
        }

        var identity = _includeExtendedIdentity ? EnrichIdentity(next) : null;
        _previous = next;
        _previousTicks = ticks;
        return new() { Timestamp = TimeProvider.System.GetUtcNow(), Processes = result.AsReadOnly(), ExtendedIdentityResult = identity };
    }

    /// <summary>Releases the retained managed baselines.</summary>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    public void Dispose() => _previous.Clear();

    /// <summary>Calculates valid deltas only for the same process lifetime.</summary>
    /// <param name="current">The destination sample.</param>
    /// <param name="previous">The previous sample.</param>
    /// <param name="elapsedSeconds">The positive monotonic elapsed time.</param>
    /// <param name="processorCount">The active processor count across all groups.</param>
    internal static void ApplyRates(ProcessInfo current, ProcessInfo previous, double elapsedSeconds, int processorCount)
    {
        if (!IsSameLifetime(current, previous) || elapsedSeconds <= 0 || processorCount <= 0)
        {
            return;
        }

        if (current.TotalProcessorTime.HasValue && previous.TotalProcessorTime.HasValue)
        {
            var delta = (current.TotalProcessorTime.Value - previous.TotalProcessorTime.Value).TotalSeconds;
            if (delta >= 0)
            {
                current.CpuUsagePercent = Math.Min(PercentScale, delta * PercentScale / elapsedSeconds / processorCount);
            }
        }

        current.ReadBytesPerSecond = Rate(current.ReadBytes, previous.ReadBytes, elapsedSeconds);
        current.WriteBytesPerSecond = Rate(current.WriteBytes, previous.WriteBytes, elapsedSeconds);
    }

    /// <summary>Reads one field while retaining access and process-exit errors.</summary>
    /// <typeparam name="T">The field value type.</typeparam>
    /// <param name="read">The field getter.</param>
    /// <param name="field">The field name.</param>
    /// <param name="errors">The error destination.</param>
    /// <returns>The field or its default when unavailable.</returns>
    internal static T? ReadField<T>(Func<T> read, string field, List<string> errors)
    {
        try
        {
            return read();
        }
        catch (Exception exception) when (exception is Win32Exception or InvalidOperationException or NotSupportedException or EntryPointNotFoundException
            or UnauthorizedAccessException or System.Security.SecurityException or ArgumentException or IdentityNotMappedException)
        {
            errors.Add($"{field}: {exception.Message}");
            return default;
        }
    }

    /// <summary>Reads an account name, which Windows cannot resolve for a deleted account or an unreachable domain.</summary>
    /// <typeparam name="T">The identity type.</typeparam>
    /// <param name="user">The account security identifier, or null for an anonymous account.</param>
    /// <param name="identity">The identity to read.</param>
    /// <param name="readName">Reads the account name.</param>
    /// <returns>The account name, or the security identifier when it has no name.</returns>
    internal static string? ReadAccountName<T>(object? user, T identity, Func<T, string> readName)
    {
        try
        {
            return readName(identity);
        }
        catch (IdentityNotMappedException)
        {
            return user?.ToString();
        }
    }

    /// <summary>Names the architecture a process runs as.</summary>
    /// <param name="process">The process query handle.</param>
    /// <param name="processMachine">The WOW64 machine type, or zero for a process outside WOW64.</param>
    /// <param name="nativeMachine">The machine type of Windows.</param>
    /// <param name="queryMachine">Reads the machine type of a process, or null when Windows does not support the query.</param>
    /// <returns>The architecture name.</returns>
    internal static string ReadArchitecture(
        SafeProcessHandle process,
        ushort processMachine,
        ushort nativeMachine,
        Func<SafeProcessHandle, ushort?> queryMachine)
    {
        var machine = processMachine;
        if (machine == 0)
        {
            // An emulated x64 process on Arm64 runs outside WOW64, so only the direct query tells it apart.
            machine = (nativeMachine == Arm64Machine ? queryMachine(process) : null) ?? nativeMachine;
        }

        return machine switch
        {
            0x014C => "x86",
            0x8664 => "x64",
            Arm64Machine => "arm64",
            0x01C4 => "arm",
            _ => "unknown",
        };
    }

    /// <summary>Reads the machine type of a process on Windows 11 or later.</summary>
    /// <param name="process">The process query handle.</param>
    /// <returns>The machine type, or null when the query fails.</returns>
    internal static ushort? QueryMachine(SafeProcessHandle process) =>
        ProcessNative.NativeMethods.GetProcessInformation(
            process,
            ProcessMachineTypeInfo,
            out var information,
            checked((uint)Marshal.SizeOf<ProcessNative.MachineInformation>())) != 0
            ? information.ProcessMachine
            : null;

    /// <summary>Adds optional WMI parent and command-line identity without crossing process lifetimes.</summary>
    /// <param name="identity">The provider result.</param>
    /// <param name="samples">The samples to enrich.</param>
    internal static void ApplyIdentity(WmiQueryResult identity, Dictionary<int, ProcessInfo> samples)
    {
        foreach (var row in identity.Rows)
        {
            var id = row.UInt32("ProcessId");
            if (!id.HasValue || id.Value > int.MaxValue || !samples.TryGetValue((int)id.Value, out var sample) || !sample.StartTimeUtc.HasValue)
            {
                continue;
            }

            var creation = row.String("CreationDate");
            var created = WmiProjection.Date(creation);
            if (creation is not null && !created.HasValue)
            {
                sample.Errors = new List<string>(sample.Errors) { $"{nameof(ProcessInfo.StartTimeUtc)}: The provider returned an invalid creation date." }.AsReadOnly();
            }

            // WMI DMTF timestamps preserve microseconds; native creation times preserve 100 ns ticks.
            const int TicksPerMicrosecond = 10;
            if (!created.HasValue || created.Value.UtcDateTime.Ticks / TicksPerMicrosecond != sample.StartTimeUtc.Value.UtcDateTime.Ticks / TicksPerMicrosecond)
            {
                continue;
            }

            sample.ParentProcessId = row.UInt32("ParentProcessId");
            sample.CommandLine = row.String("CommandLine");
        }
    }

    /// <summary>Reads the documented I/O, memory, and architecture counters.</summary>
    /// <param name="process">The process query handle.</param>
    /// <param name="sample">The destination sample.</param>
    /// <param name="errors">The field error destination.</param>
    internal static void ReadCounters(SafeProcessHandle process, ProcessInfo sample, List<string> errors)
    {
        if (ProcessNative.NativeMethods.GetProcessIoCounters(process, out var io) != 0)
        {
            sample.ReadBytes = io.ReadBytes;
            sample.WriteBytes = io.WriteBytes;
            sample.ReadOperations = io.ReadOperations;
            sample.WriteOperations = io.WriteOperations;
        }
        else
        {
            errors.Add($"I/O counters: {new Win32Exception(Marshal.GetLastWin32Error()).Message}");
        }

        if (ProcessNative.NativeMethods.GetProcessMemoryInfo(process, out var memory, checked((uint)Marshal.SizeOf<ProcessNative.MemoryCounters>())) != 0)
        {
            sample.PageFaultCount = memory.PageFaultCount;
        }
        else
        {
            errors.Add($"Page faults: {new Win32Exception(Marshal.GetLastWin32Error()).Message}");
        }

        if (ProcessNative.NativeMethods.IsWow64Process2(process, out var machine, out var native) != 0)
        {
            sample.Architecture = ReadArchitecture(process, machine, native, QueryMachine);
        }
        else
        {
            errors.Add($"Architecture: {new Win32Exception(Marshal.GetLastWin32Error()).Message}");
        }
    }

    /// <summary>Reads the process account through a query-only access token.</summary>
    /// <param name="process">The process query handle.</param>
    /// <returns>The account name, or its security identifier when the account has no name.</returns>
    /// <exception cref="Win32Exception">Windows cannot open the access token.</exception>
    internal static string? ReadUser(SafeProcessHandle process)
    {
        const uint TokenQuery = 0x0008;
        if (ProcessNative.NativeMethods.OpenProcessToken(process, TokenQuery, out var token) == 0)
        {
            throw new Win32Exception(Marshal.GetLastWin32Error());
        }

        try
        {
            using var identity = new WindowsIdentity(token);
            return ReadAccountName(identity.User, identity, static account => account.Name);
        }
        finally
        {
            _ = ProcessNative.NativeMethods.CloseHandle(token);
        }
    }

    /// <summary>Checks whether two samples describe one process rather than a reused identifier.</summary>
    /// <param name="current">The current sample.</param>
    /// <param name="previous">The previous sample.</param>
    /// <returns><see langword="true"/> when both samples have the same identifier and a known, equal creation time.</returns>
    private static bool IsSameLifetime(ProcessInfo current, ProcessInfo previous) =>
        current.ProcessId == previous.ProcessId && current.StartTimeUtc is { } start && previous.StartTimeUtc is { } previousStart && start == previousStart;

    /// <summary>Queries extended identity and applies it to the current samples.</summary>
    /// <param name="samples">The samples to enrich.</param>
    /// <returns>The provider result.</returns>
    private static WmiQueryResult EnrichIdentity(Dictionary<int, ProcessInfo> samples)
    {
        var identity = WindowsManagement.Query(WindowsManagement.CimNamespace, "SELECT ProcessId, ParentProcessId, CommandLine, CreationDate FROM Win32_Process", IdentityTimeout);
        ApplyIdentity(identity, samples);
        return identity;
    }

    /// <summary>Computes a monotonic counter rate.</summary>
    /// <param name="current">The current counter.</param>
    /// <param name="previous">The previous counter.</param>
    /// <param name="elapsed">Elapsed seconds.</param>
    /// <returns>The rate or null for an unavailable or reset counter.</returns>
    private static double? Rate(ulong? current, ulong? previous, double elapsed) =>
        current.HasValue && previous.HasValue && current.Value >= previous.Value ? (current.Value - previous.Value) / elapsed : null;

    /// <summary>Reads process fields without making one denied field fail the inventory.</summary>
    /// <param name="process">The process to inspect.</param>
    /// <returns>The typed process sample.</returns>
    private static ProcessInfo Read(Process process)
    {
        var errors = new List<string>();
        var sample = new ProcessInfo
        {
            ProcessId = process.Id,
            Name = ReadField(() => process.ProcessName, nameof(ProcessInfo.Name), errors),
            ExecutablePath = ReadField(() => process.MainModule?.FileName, nameof(ProcessInfo.ExecutablePath), errors),
            StartTimeUtc = ReadField<DateTimeOffset?>(() => process.StartTime.ToUniversalTime(), nameof(ProcessInfo.StartTimeUtc), errors),
            SessionId = ReadField<int?>(() => process.SessionId, nameof(ProcessInfo.SessionId), errors),
            TotalProcessorTime = ReadField<TimeSpan?>(() => process.TotalProcessorTime, nameof(ProcessInfo.TotalProcessorTime), errors),
            WorkingSetBytes = ReadField<long?>(() => process.WorkingSet64, nameof(ProcessInfo.WorkingSetBytes), errors),
            PrivateMemoryBytes = ReadField<long?>(() => process.PrivateMemorySize64, nameof(ProcessInfo.PrivateMemoryBytes), errors),
            PeakWorkingSetBytes = ReadField<long?>(() => process.PeakWorkingSet64, nameof(ProcessInfo.PeakWorkingSetBytes), errors),
            ThreadCount = ReadField<int?>(() => process.Threads.Count, nameof(ProcessInfo.ThreadCount), errors),
            HandleCount = ReadField<int?>(() => process.HandleCount, nameof(ProcessInfo.HandleCount), errors),
            Priority = ReadField<ProcessPriorityClass?>(() => process.PriorityClass, nameof(ProcessInfo.Priority), errors),
        };

        _ = ReadField(
            () =>
            {
                using var handle = ProcessQueryHandle.Open(process.Id);
                ReadCounters(handle, sample, errors);
                return true;
            },
            "Native telemetry",
            errors);
        sample.UserName = ReadField(
            () =>
            {
                using var handle = ProcessQueryHandle.Open(process.Id);
                return ReadUser(handle);
            },
            nameof(ProcessInfo.UserName),
            errors);

        sample.Errors = errors.AsReadOnly();
        return sample;
    }
}
