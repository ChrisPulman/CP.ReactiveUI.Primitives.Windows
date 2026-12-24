// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using CP.ReactiveUI.Primitives.Windows.Native.Kernel.Enums;
using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.System.JobObjects;

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Processes;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Processes;
#endif

/// <summary>Calls the job functions of Windows.</summary>
internal sealed class ProcessJobApi : IProcessJobApi
{
    /// <summary>The rights that a job needs for a process.</summary>
    private const ProcessAccessRights JobRights = ProcessAccessRights.SetQuota | ProcessAccessRights.Terminate;

    /// <summary>The number of milliseconds that stands for no time limit.</summary>
    private const uint InfiniteTime = uint.MaxValue;

    /// <inheritdoc />
    public SafeHandle CreateJob(out int error)
    {
        var job = PInvoke.CreateJobObject(null, null);
        error = ToError(!job.IsInvalid);
        return job;
    }

    /// <inheritdoc />
    public ProcessJobPort CreatePort(out int error)
    {
        ProcessJobPort port = new(PInvoke.CreateIoCompletionPort(new(new IntPtr(-1)), HANDLE.Null, 0, 1), ownsHandle: true);
        error = ToError(!port.IsInvalid);
        return port;
    }

    /// <inheritdoc />
    public SafeHandle OpenProcess(int processId, out int error)
    {
        SafeProcessHandle process = new(Kernel32Api.OpenProcess(JobRights, false, processId), ownsHandle: true);
        error = ToError(!process.IsInvalid);
        return process;
    }

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int Assign(SafeHandle job, SafeHandle process) => ToError(PInvoke.AssignProcessToJobObject(job, process));

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int Terminate(SafeHandle job, uint exitCode) => ToError(PInvoke.TerminateJobObject(job, exitCode));

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int Set(SafeHandle job, JOBOBJECTINFOCLASS informationClass, ReadOnlySpan<byte> value) =>
        ToError(PInvoke.SetInformationJobObject(job, informationClass, value));

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int Query(SafeHandle job, JOBOBJECTINFOCLASS informationClass, Span<byte> value) =>
        ToError(PInvoke.QueryInformationJobObject(job, informationClass, value));

    /// <inheritdoc />
    public unsafe int Connect(SafeHandle job, ulong key, ProcessJobPort port)
    {
        var connection = port.CreateConnection(key);
        var error = Set(job, JOBOBJECTINFOCLASS.JobObjectAssociateCompletionPortInformation, new(&connection, sizeof(JOBOBJECT_ASSOCIATE_COMPLETION_PORT)));
        GC.KeepAlive(port);
        return error;
    }

    /// <inheritdoc />
    public unsafe int Disconnect(SafeHandle job)
    {
        JOBOBJECT_ASSOCIATE_COMPLETION_PORT connection = default;
        return Set(job, JOBOBJECTINFOCLASS.JobObjectAssociateCompletionPortInformation, new(&connection, sizeof(JOBOBJECT_ASSOCIATE_COMPLETION_PORT)));
    }

    /// <inheritdoc />
    public unsafe int Wait(SafeHandle port, out ProcessJobMessage message)
    {
        // The three values are the ones of the job: the number of the message, the key of the connection and the process identifier.
        var error = ToError(PInvoke.GetQueuedCompletionStatus(port, out var number, out var key, out NativeOverlapped* process, InfiniteTime));
        message = new(key, number, unchecked((int)process));
        return error;
    }

    /// <inheritdoc />
    public unsafe int Post(SafeHandle port, ulong key)
    {
        NativeOverlapped* none = null;
        return ToError(PInvoke.PostQueuedCompletionStatus(port, 0, checked((nuint)key), none));
    }

    /// <summary>Gets the error of the last native function.</summary>
    /// <param name="succeeded">Whether the function succeeded.</param>
    /// <returns>The Windows error, or zero after a success.</returns>
    private static int ToError(bool succeeded) => succeeded ? 0 : Marshal.GetLastWin32Error();
}
