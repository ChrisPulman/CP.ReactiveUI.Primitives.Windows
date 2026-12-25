// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using Windows.Win32.System.JobObjects;

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Processes;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Processes;
#endif

/// <summary>Limits of the processes in a <see cref="ProcessJob"/>. A property that is <see langword="null"/> sets no limit.</summary>
[DebuggerDisplay("KillOnDispose = {KillOnDispose}, ActiveProcessCount = {ActiveProcessCount}, JobMemoryBytes = {JobMemoryBytes}, CpuPercent = {CpuPercent}")]
public sealed class ProcessJobLimits
{
    /// <summary>The smallest share of the processors in percent.</summary>
    private const double MinimumCpuPercent = 0.01;

    /// <summary>The largest share of the processors in percent.</summary>
    private const double MaximumCpuPercent = 100;

    /// <summary>The native unit is one hundredth of a percent.</summary>
    private const double CpuRateScale = 100;

    /// <summary>
    /// Gets a value indicating whether the processes end when the job is disposed or when this application ends, also after a crash. The default
    /// is <see langword="true"/>.
    /// </summary>
    public bool KillOnDispose { get; init; } = true;

    /// <summary>
    /// Gets a value indicating whether a process in the job can start a process outside the job. The program must ask for it with the
    /// native flag <c>CREATE_BREAKAWAY_FROM_JOB</c>.
    /// </summary>
    public bool AllowBreakaway { get; init; }

    /// <summary>
    /// Gets the largest number of processes that run at the same time. When it is reached, a process in the job cannot start another one,
    /// and <see cref="ProcessJob.Add(int)"/> throws. The console host that Windows starts for a console program can count too, so do not set the
    /// limit too low for such a program.
    /// </summary>
    public int? ActiveProcessCount { get; init; }

    /// <summary>Gets the largest committed memory of each process in bytes.</summary>
    public long? ProcessMemoryBytes { get; init; }

    /// <summary>Gets the largest committed memory of all processes together in bytes.</summary>
    public long? JobMemoryBytes { get; init; }

    /// <summary>Gets the largest share of all processors together in percent, from 0.01 to 100. It needs Windows 8.</summary>
    public double? CpuPercent { get; init; }

    /// <summary>Copies the limits for a job that must leave its processes running.</summary>
    /// <returns>The same limits, except that the processes outlive the job.</returns>
    internal ProcessJobLimits WithoutKill() => new()
    {
        KillOnDispose = false,
        AllowBreakaway = AllowBreakaway,
        ActiveProcessCount = ActiveProcessCount,
        ProcessMemoryBytes = ProcessMemoryBytes,
        JobMemoryBytes = JobMemoryBytes,
        CpuPercent = CpuPercent,
    };

    /// <summary>Checks all limits.</summary>
    /// <exception cref="ArgumentOutOfRangeException">A limit is zero, negative or too large.</exception>
    internal void Check()
    {
        _ = ToNative();
        _ = ToNativeCpuRate();
    }

    /// <summary>Checks and converts the limits, except the one for the processors.</summary>
    /// <returns>The native limits.</returns>
    /// <exception cref="ArgumentOutOfRangeException">A limit is zero, negative or too large.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal JOBOBJECT_EXTENDED_LIMIT_INFORMATION ToNative() => ToNative(unchecked((nuint)ulong.MaxValue));

    /// <summary>Checks and converts the limits, except the one for the processors.</summary>
    /// <param name="addressSpace">The largest number of bytes that the native type can hold.</param>
    /// <returns>The native limits.</returns>
    /// <exception cref="ArgumentOutOfRangeException">A limit is zero or negative, or a number of bytes is larger than the native type can hold.</exception>
    internal JOBOBJECT_EXTENDED_LIMIT_INFORMATION ToNative(ulong addressSpace)
    {
        JOBOBJECT_EXTENDED_LIMIT_INFORMATION native = default;
        var flags = default(JOB_OBJECT_LIMIT);
        if (KillOnDispose)
        {
            flags |= JOB_OBJECT_LIMIT.JOB_OBJECT_LIMIT_KILL_ON_JOB_CLOSE;
        }

        if (AllowBreakaway)
        {
            flags |= JOB_OBJECT_LIMIT.JOB_OBJECT_LIMIT_BREAKAWAY_OK;
        }

        if (ActiveProcessCount is { } count)
        {
            flags |= JOB_OBJECT_LIMIT.JOB_OBJECT_LIMIT_ACTIVE_PROCESS;
            native.BasicLimitInformation.ActiveProcessLimit = (uint)ToUnsigned(count, int.MaxValue, nameof(ActiveProcessCount));
        }

        if (ProcessMemoryBytes is { } processMemory)
        {
            flags |= JOB_OBJECT_LIMIT.JOB_OBJECT_LIMIT_PROCESS_MEMORY;
            native.ProcessMemoryLimit = (nuint)ToUnsigned(processMemory, addressSpace, nameof(ProcessMemoryBytes));
        }

        if (JobMemoryBytes is { } jobMemory)
        {
            flags |= JOB_OBJECT_LIMIT.JOB_OBJECT_LIMIT_JOB_MEMORY;
            native.JobMemoryLimit = (nuint)ToUnsigned(jobMemory, addressSpace, nameof(JobMemoryBytes));
        }

        native.BasicLimitInformation.LimitFlags = flags;
        return native;
    }

    /// <summary>Checks and converts the limit for the processors.</summary>
    /// <returns>The native limit. Without a limit it turns off the one that is set.</returns>
    /// <exception cref="ArgumentOutOfRangeException">The limit is not a number from 0.01 to 100.</exception>
    internal JOBOBJECT_CPU_RATE_CONTROL_INFORMATION ToNativeCpuRate()
    {
        JOBOBJECT_CPU_RATE_CONTROL_INFORMATION native = default;
        if (CpuPercent is { } percent)
        {
            // NaN fails both comparisons.
            if (!(percent >= MinimumCpuPercent && percent <= MaximumCpuPercent))
            {
                throw new ArgumentOutOfRangeException(nameof(CpuPercent), percent, "The share must be from 0.01 to 100 percent.");
            }

            native.ControlFlags = JOB_OBJECT_CPU_RATE_CONTROL.JOB_OBJECT_CPU_RATE_CONTROL_ENABLE | JOB_OBJECT_CPU_RATE_CONTROL.JOB_OBJECT_CPU_RATE_CONTROL_HARD_CAP;
            native.Anonymous.CpuRate = (uint)Math.Round(percent * CpuRateScale);
        }

        return native;
    }

    /// <summary>Checks a number of processes or bytes.</summary>
    /// <param name="value">The number.</param>
    /// <param name="maximum">The largest number that the native type can hold.</param>
    /// <param name="name">The name of the property.</param>
    /// <returns>The same number without a sign.</returns>
    /// <exception cref="ArgumentOutOfRangeException">The number is zero, negative or too large.</exception>
    private static ulong ToUnsigned(long value, ulong maximum, string name) => value > 0 && (ulong)value <= maximum
        ? (ulong)value
        : throw new ArgumentOutOfRangeException(name, value, "The limit must be positive and must fit in the memory of a process.");
}
