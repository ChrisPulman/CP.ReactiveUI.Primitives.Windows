// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using CP.ReactiveUI.Primitives.Windows.Native.Kernel.Enums;
using Windows.Win32.System.JobObjects;

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Processes;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Processes;
#endif

/// <summary>A group of processes that end together, share limits and report their starts and ends.</summary>
/// <remarks>
/// <para>
/// Only this process holds the job. When this process ends for any reason, also after a crash, Windows ends the processes of the job, unless
/// <see cref="ProcessJobLimits.KillOnDispose"/> is off. All members can be called from every thread and need no window.
/// </para>
/// <para>
/// Add a process at once after its start. The processes that it starts from then on join the job as well, but the ones that it started
/// before do not. A process that has more rights than this one, or that runs in another session, cannot be added.
/// </para>
/// </remarks>
[DebuggerDisplay("IsDisposed = {_isDisposed}, HasCpuLimit = {_hasCpuLimit}")]
public sealed class ProcessJob : IDisposable
{
    /// <summary>The Windows error for a buffer that is too small.</summary>
    private const int MoreData = 234;

    /// <summary>The number of process identifiers that the first buffer holds.</summary>
    private const int InitialCapacity = 64;

    /// <summary>The factor by which the buffer grows.</summary>
    private const int GrowthFactor = 2;

    /// <summary>The size of the two counters before the process identifiers.</summary>
    private const int CountersSize = sizeof(uint) + sizeof(uint);

    /// <summary>The native functions.</summary>
    private readonly IProcessJobApi _api;

    /// <summary>The job.</summary>
    private readonly SafeHandle _job;

    /// <summary>The events, which all observers share.</summary>
    private readonly RestartableShare<ProcessJobEvent> _events;

    /// <summary>Serializes the use of the job, so that it is never closed during a call.</summary>
    private readonly Lock _gate = new();

    /// <summary>The object that reads the events now, or <see langword="null"/>.</summary>
    private ProcessJobEventPump? _pump;

    /// <summary>A value indicating whether a limit for the processors is set.</summary>
    private bool _hasCpuLimit;

    /// <summary>A value indicating whether the job is closed.</summary>
    private bool _isDisposed;

    /// <summary>Initializes a new instance of the <see cref="ProcessJob"/> class.</summary>
    /// <param name="api">The native functions.</param>
    /// <param name="job">The job, which this object closes.</param>
    private ProcessJob(IProcessJobApi api, SafeHandle job)
    {
        _api = api;
        _job = job;
        _events = new(ReactiveSignal.Create<ProcessJobEvent>(Connect));
    }

    /// <summary>Creates a job whose processes end with this application.</summary>
    /// <returns>The job.</returns>
    /// <exception cref="Win32Exception">Windows cannot create the job.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ProcessJob Create() => Create(new());

    /// <summary>Creates a job with limits.</summary>
    /// <param name="limits">The limits.</param>
    /// <returns>The job.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="limits"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentOutOfRangeException">A limit is zero, negative or too large.</exception>
    /// <exception cref="Win32Exception">
    /// Windows cannot create the job or rejects a limit. <see cref="ProcessJobLimits.CpuPercent"/> fails on Windows 7, and on a Remote
    /// Desktop server that shares the processors between its users.
    /// </exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ProcessJob Create(ProcessJobLimits limits) => Create(limits, new ProcessJobApi());

    /// <summary>Adds a process. Processes that it starts from now on join the job as well. A process cannot leave a job.</summary>
    /// <param name="process">The process, which must have started.</param>
    /// <exception cref="ArgumentNullException"><paramref name="process"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException"><paramref name="process"/> has not started.</exception>
    /// <exception cref="ObjectDisposedException">The job is disposed.</exception>
    /// <exception cref="Win32Exception">
    /// The process ended, has more rights than this one, or runs in another session. On Windows 7 a process can be in one job only. The job can
    /// also have <see cref="ProcessJobLimits.ActiveProcessCount"/> processes already.
    /// </exception>
    /// <remarks>
    /// When this method throws, the process did not join the job. It can still run without the limits and does not end with the job, so decide
    /// whether to end it. The documentation of Windows says that a process above <see cref="ProcessJobLimits.ActiveProcessCount"/> ends, but Windows
    /// Server 2025 lets it run.
    /// </remarks>
    public void Add(Process process)
    {
        Throw.IfNull(process, nameof(process));
        Add(process.Id);

        // The object keeps the process identifier reserved.
        GC.KeepAlive(process);
    }

    /// <summary>Adds a process. Processes that it starts from now on join the job as well. A process cannot leave a job.</summary>
    /// <param name="processId">The process identifier. When you add this process, <see cref="Dispose"/> ends this application.</param>
    /// <exception cref="ObjectDisposedException">The job is disposed.</exception>
    /// <exception cref="Win32Exception">
    /// The process does not exist, has more rights than this one, or runs in another session. On Windows 7 a process can be in one job only. The
    /// job can also have <see cref="ProcessJobLimits.ActiveProcessCount"/> processes already.
    /// </exception>
    /// <remarks>
    /// When this method throws, the process did not join the job. It can still run without the limits and does not end with the job, so decide
    /// whether to end it. The documentation of Windows says that a process above <see cref="ProcessJobLimits.ActiveProcessCount"/> ends, but Windows
    /// Server 2025 lets it run.
    /// </remarks>
    public void Add(int processId)
    {
        lock (_gate)
        {
            Throw.IfDisposed(_isDisposed, this);
            using var process = _api.OpenProcess(processId, out var error);
            ThrowIfFailed(error);
            ThrowIfFailed(_api.Assign(_job, process));
        }
    }

    /// <summary>Replaces all limits. When it throws <see cref="Win32Exception"/>, some of the new limits can be in force.</summary>
    /// <param name="limits">The limits.</param>
    /// <exception cref="ArgumentNullException"><paramref name="limits"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentOutOfRangeException">A limit is zero, negative or too large.</exception>
    /// <exception cref="ObjectDisposedException">The job is disposed.</exception>
    /// <exception cref="Win32Exception">Windows rejects a limit.</exception>
    public void SetLimits(ProcessJobLimits limits)
    {
        Throw.IfNull(limits, nameof(limits));
        var extended = limits.ToNative();
        var cpuRate = limits.ToNativeCpuRate();
        lock (_gate)
        {
            Throw.IfDisposed(_isDisposed, this);
            ThrowIfFailed(Set(JOBOBJECTINFOCLASS.JobObjectExtendedLimitInformation, extended));
            if (_hasCpuLimit || limits.CpuPercent is not null)
            {
                ThrowIfFailed(Set(JOBOBJECTINFOCLASS.JobObjectCpuRateControlInformation, cpuRate));
                _hasCpuLimit = limits.CpuPercent is not null;
            }
        }
    }

    /// <summary>Gets the processes that run in the job.</summary>
    /// <returns>The process identifiers.</returns>
    /// <exception cref="ObjectDisposedException">The job is disposed.</exception>
    /// <exception cref="Win32Exception">Windows cannot read the list.</exception>
    public IReadOnlyList<int> GetProcessIds()
    {
        var capacity = InitialCapacity;
        while (true)
        {
            // The native list has two 32-bit counters and then one identifier of the size of a pointer for each process.
            var buffer = new nuint[(CountersSize / UIntPtr.Size) + capacity];
            var bytes = MemoryMarshal.AsBytes(buffer.AsSpan());
            var error = Query(JOBOBJECTINFOCLASS.JobObjectBasicProcessIdList, bytes);
            if (error is not (0 or MoreData))
            {
                throw new Win32Exception(error);
            }

            var assigned = MemoryMarshal.Read<int>(bytes);
            var listed = MemoryMarshal.Read<int>(bytes.Slice(sizeof(uint)));
            if (error == 0 && (listed < capacity || listed == assigned))
            {
                return Array.ConvertAll(buffer.AsSpan(CountersSize / UIntPtr.Size, listed).ToArray(), static id => unchecked((int)id));
            }

            capacity = checked(Math.Max(capacity, assigned) * GrowthFactor);
        }
    }

    /// <summary>Gets the resources that the job used.</summary>
    /// <returns>The resources.</returns>
    /// <exception cref="ObjectDisposedException">The job is disposed.</exception>
    /// <exception cref="Win32Exception">Windows cannot read the resources.</exception>
    public ProcessJobStatistics GetStatistics()
    {
        ThrowIfFailed(Query(JOBOBJECTINFOCLASS.JobObjectBasicAndIoAccountingInformation, out JOBOBJECT_BASIC_AND_IO_ACCOUNTING_INFORMATION usage));
        ThrowIfFailed(Query(JOBOBJECTINFOCLASS.JobObjectExtendedLimitInformation, out JOBOBJECT_EXTENDED_LIMIT_INFORMATION limits));
        return new(
            TimeSpan.FromTicks(usage.BasicInfo.TotalUserTime),
            TimeSpan.FromTicks(usage.BasicInfo.TotalKernelTime),
            checked((int)usage.BasicInfo.TotalProcesses),
            checked((int)usage.BasicInfo.ActiveProcesses),
            checked((int)usage.BasicInfo.TotalTerminatedProcesses),
            usage.IoInfo.ReadTransferCount,
            usage.IoInfo.WriteTransferCount,
            limits.PeakProcessMemoryUsed,
            limits.PeakJobMemoryUsed);
    }

    /// <summary>Ends all processes of the job, which stays usable.</summary>
    /// <param name="exitCode">The exit code of the processes.</param>
    /// <exception cref="ObjectDisposedException">The job is disposed.</exception>
    /// <exception cref="Win32Exception">Windows cannot end the processes.</exception>
    public void Terminate(int exitCode)
    {
        lock (_gate)
        {
            Throw.IfDisposed(_isDisposed, this);
            ThrowIfFailed(_api.Terminate(_job, unchecked((uint)exitCode)));
        }
    }

    /// <summary>Observes the events of the job. Processes that are in the job already arrive as started after the first subscription.</summary>
    /// <returns>
    /// A shared stream that completes when the job is disposed. It ends with <see cref="Win32Exception"/> when Windows cannot report events. On
    /// Windows 7 this happens when all observers left and a new one subscribes.
    /// </returns>
    /// <exception cref="ObjectDisposedException">The job is disposed.</exception>
    /// <remarks>
    /// The observers run on a background thread, one after another. Windows does not guarantee that each event arrives. After
    /// <see cref="Terminate"/> it can report only that all processes ended. Use <see cref="GetProcessIds"/> or
    /// <see cref="GetStatistics"/> when you must be certain.
    /// </remarks>
    public IObservable<ProcessJobEvent> ObserveEvents()
    {
        lock (_gate)
        {
            Throw.IfDisposed(_isDisposed, this);
            return _events;
        }
    }

    /// <summary>Closes the job, which ends its processes unless <see cref="ProcessJobLimits.KillOnDispose"/> is off, and completes its events.</summary>
    public void Dispose()
    {
        lock (_gate)
        {
            if (!_isDisposed)
            {
                Disconnect();
                _isDisposed = true;
                _job.Dispose();
            }
        }

        _events.Close();
    }

    /// <summary>Creates a job with limits.</summary>
    /// <param name="limits">The limits.</param>
    /// <param name="api">The native functions.</param>
    /// <returns>The job.</returns>
    /// <exception cref="Win32Exception">Windows cannot create the job or rejects a limit.</exception>
    internal static ProcessJob Create(ProcessJobLimits limits, IProcessJobApi api)
    {
        Throw.IfNull(limits, nameof(limits));
        var handle = api.CreateJob(out var error);
        ThrowIfFailed(error);
        ProcessJob job = new(api, handle);
        try
        {
            job.SetLimits(limits);
            return job;
        }
        catch
        {
            job.Dispose();
            throw;
        }
    }

    /// <summary>Ends all processes and closes the job, also when its limits would leave the processes running.</summary>
    internal void End()
    {
        lock (_gate)
        {
            _ = _api.Terminate(_job, ProcessTermination.ExitCode);
        }

        Dispose();
    }

    /// <summary>Closes the job and leaves its processes running with their limits.</summary>
    /// <param name="limits">The limits of the job.</param>
    internal void Leave(ProcessJobLimits limits)
    {
        lock (_gate)
        {
            _ = Set(JOBOBJECTINFOCLASS.JobObjectExtendedLimitInformation, limits.WithoutKill().ToNative());
        }

        Dispose();
    }

    /// <summary>Throws the exception of a Windows error.</summary>
    /// <param name="error">The Windows error, or zero.</param>
    /// <exception cref="Win32Exception">The error is not zero.</exception>
    private static void ThrowIfFailed(int error)
    {
        if (error != 0)
        {
            throw new Win32Exception(error);
        }
    }

    /// <summary>Changes the job. The caller holds the gate.</summary>
    /// <typeparam name="T">The type of the native structure.</typeparam>
    /// <param name="informationClass">The kind of the information.</param>
    /// <param name="value">The native structure.</param>
    /// <returns>The Windows error.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private unsafe int Set<T>(JOBOBJECTINFOCLASS informationClass, T value)
        where T : unmanaged => _api.Set(_job, informationClass, new(&value, sizeof(T)));

    /// <summary>Reads from the job.</summary>
    /// <typeparam name="T">The type of the native structure.</typeparam>
    /// <param name="informationClass">The kind of the information.</param>
    /// <param name="value">Receives the native structure.</param>
    /// <returns>The Windows error.</returns>
    private unsafe int Query<T>(JOBOBJECTINFOCLASS informationClass, out T value)
        where T : unmanaged
    {
        T native = default;
        var error = Query(informationClass, new(&native, sizeof(T)));
        value = native;
        return error;
    }

    /// <summary>Reads from the job.</summary>
    /// <param name="informationClass">The kind of the information.</param>
    /// <param name="value">Receives the native structure.</param>
    /// <returns>The Windows error.</returns>
    /// <exception cref="ObjectDisposedException">The job is disposed.</exception>
    private int Query(JOBOBJECTINFOCLASS informationClass, Span<byte> value)
    {
        lock (_gate)
        {
            Throw.IfDisposed(_isDisposed, this);
            return _api.Query(_job, informationClass, value);
        }
    }

    /// <summary>Starts to read the events for the first observer.</summary>
    /// <param name="observer">The observer.</param>
    /// <returns>The subscription.</returns>
    private IDisposable Connect(IObserver<ProcessJobEvent> observer)
    {
        int error;
        lock (_gate)
        {
            if (_isDisposed)
            {
                // Dispose completes the observer.
                return EmptyDisposable.Instance;
            }

            // An observer that subscribes again from its error handler arrives before the old connection was released.
            Disconnect();
            var port = _api.CreatePort(out error);
            error = error == 0 ? _api.Connect(_job, ProcessJobEventPump.JobKey, port) : error;
            if (error == 0)
            {
                ProcessJobEventPump pump = new(_api, port, observer);
                _pump = pump;
                pump.Start();
                return Scope.Create((Job: this, Pump: pump), static state => state.Job.Disconnect(state.Pump));
            }

            port.Dispose();
        }

        observer.OnError(new Win32Exception(error));
        return EmptyDisposable.Instance;
    }

    /// <summary>Stops reading the events for the last observer.</summary>
    /// <param name="pump">The object that read them. The job can have a newer one.</param>
    private void Disconnect(ProcessJobEventPump pump)
    {
        lock (_gate)
        {
            if (ReferenceEquals(_pump, pump))
            {
                Disconnect();
            }
        }

        pump.Stop();
    }

    /// <summary>Disconnects the job from its completion port, when it has one. The caller holds the gate.</summary>
    private void Disconnect()
    {
        if (_pump is null)
        {
            return;
        }

        // Windows 7 cannot disconnect a job. The messages then stay in the port until the job ends.
        _ = _api.Disconnect(_job);
        _pump = null;
    }
}
