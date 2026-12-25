// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using System.Runtime.ExceptionServices;
using CP.ReactiveUI.Primitives.Windows.Native.Kernel.Enums;

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Lifecycle;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Lifecycle;
#endif

/// <summary>Writes crash dumps, which Visual Studio, WinDbg and dotnet-dump open.</summary>
/// <remarks>
/// A dump contains the memory of a process, so it can contain passwords and personal data. The library only writes the file and sends
/// it nowhere. Microsoft advises to write a dump from another process, because a damaged process can hang while it writes its own
/// dump. Use <see cref="Write(int, string, CrashDumpKind)" /> for this. Windows writes one dump at a time, so the calls of a process
/// wait for each other. A process can only read a process with the same number of bits, and not one with more rights.
/// </remarks>
public static class CrashDump
{
    /// <summary>The flags for the stacks: data segments, handles and thread information.</summary>
    private const uint MiniFlags = 0x1 | 0x4 | 0x1000;

    /// <summary>The flags for the writable memory: unloaded modules, private writable memory, memory information and tokens.</summary>
    private const uint HeapFlags = MiniFlags | 0x20 | 0x200 | 0x800 | 0x40000;

    /// <summary>The flags for all memory: full memory, unloaded modules, memory information and tokens.</summary>
    private const uint FullFlags = MiniFlags | 0x2 | 0x20 | 0x800 | 0x40000;

    /// <summary>The longest time that the end of a process waits for its dump.</summary>
    private static readonly TimeSpan CrashTimeLimit = TimeSpan.FromMinutes(1);

    /// <summary>Allows one native call at a time, because the native library is not thread-safe.</summary>
    private static readonly Lock WriteGate = new();

    /// <summary>Writes a dump to an open file.</summary>
    private static Func<SafeProcessHandle, SafeFileHandle, CrashDumpRequest, bool> _write = CrashDumpNative.Write;

    /// <summary>Writes a dump of this process.</summary>
    /// <param name="path">The path of the new file. A missing directory is created, and an existing file is replaced.</param>
    /// <param name="kind">How much memory the dump contains.</param>
    /// <exception cref="ArgumentNullException">The path is <see langword="null" />.</exception>
    /// <exception cref="ArgumentException">The path is empty or not allowed.</exception>
    /// <exception cref="ArgumentOutOfRangeException">The kind is unknown.</exception>
    /// <exception cref="IOException">The file cannot be created.</exception>
    /// <exception cref="UnauthorizedAccessException">The access to the file is denied.</exception>
    /// <exception cref="NativeWin32Exception">Windows could not write the dump.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void Write(string path, CrashDumpKind kind) => Write(Kernel32Api.GetCurrentProcessId(), path, kind);

    /// <summary>Writes a dump of a process, which stops during the call.</summary>
    /// <param name="processId">The process identifier.</param>
    /// <param name="path">The path of the new file. A missing directory is created, and an existing file is replaced.</param>
    /// <param name="kind">How much memory the dump contains.</param>
    /// <exception cref="ArgumentNullException">The path is <see langword="null" />.</exception>
    /// <exception cref="ArgumentException">The path is empty or not allowed.</exception>
    /// <exception cref="ArgumentOutOfRangeException">The kind is unknown.</exception>
    /// <exception cref="IOException">The file cannot be created.</exception>
    /// <exception cref="UnauthorizedAccessException">The access to the file is denied.</exception>
    /// <exception cref="NativeWin32Exception">The process does not exist, this process may not read it, or Windows could not write the dump.</exception>
    public static void Write(int processId, string path, CrashDumpKind kind)
    {
        Throw.IfNullOrWhiteSpace(path, nameof(path));
        var request = new CrashDumpRequest(processId, Path.GetFullPath(path), GetFlags(kind), 0, 0);
        Run(() => Write(request), Timeout.InfiniteTimeSpan);
    }

    /// <summary>Writes a dump when an unhandled exception ends this process.</summary>
    /// <param name="directory">The directory of the dumps. It is created when it does not exist.</param>
    /// <param name="kind">How much memory the dumps contain.</param>
    /// <param name="maximumFileCount">The number of dumps of this program to keep in the directory. The oldest ones are deleted.</param>
    /// <returns>An object that stops it. Keep it until the process ends, and do not hold it with <c>using</c> in an asynchronous <c>Main</c>.</returns>
    /// <exception cref="ArgumentNullException">The directory is <see langword="null" />.</exception>
    /// <exception cref="ArgumentException">The directory is empty or not allowed.</exception>
    /// <exception cref="ArgumentOutOfRangeException">The kind is unknown, or the number of dumps is less than one.</exception>
    /// <exception cref="IOException">The directory cannot be created.</exception>
    /// <exception cref="UnauthorizedAccessException">The access to the directory is denied.</exception>
    /// <remarks>
    /// <para>
    /// The files have the name of the process, the time in UTC and the process identifier. The end of the process waits up to one minute
    /// for the dump. It can take longer, because Windows stops all other threads of the process while it writes. A failure is logged and
    /// does not change how the process ends. A stack overflow and <see cref="Environment.FailFast(string)" /> do not cause a dump. Windows
    /// Forms shows its own dialog for an exception on the UI thread, unless the application sets <c>UnhandledExceptionMode.ThrowException</c>.
    /// </para>
    /// <para>
    /// An asynchronous <c>Main</c>, which includes top-level statements with <c>await</c>, disposes its <c>using</c> variables before .NET
    /// reports the exception as unhandled. Then there is no dump. Store the returned object there in a variable without <c>using</c>.
    /// </para>
    /// </remarks>
    public static IDisposable WriteOnUnhandledException(string directory, CrashDumpKind kind, int maximumFileCount)
    {
        Throw.IfNullOrWhiteSpace(directory, nameof(directory));
        Throw.IfNegativeOrZero(maximumFileCount, nameof(maximumFileCount));
        var flags = GetFlags(kind);
        return new UnhandledExceptionDump(Directory.CreateDirectory(directory), flags, maximumFileCount, TimeProvider.System, CrashTimeLimit);
    }

    /// <summary>Replaces the native call for a test.</summary>
    /// <param name="write">Writes a dump to an open file.</param>
    /// <returns>An object that restores the previous call.</returns>
    internal static IDisposable OverrideOperationsForTesting(Func<SafeProcessHandle, SafeFileHandle, CrashDumpRequest, bool> write)
    {
        var previous = _write;
        _write = write;
        return Scope.Create(previous, static operation => _write = operation);
    }

    /// <summary>Runs an action on its own thread and waits for it. Microsoft advises this, so that the stack has enough space.</summary>
    /// <param name="action">The action, which passes its exceptions on to the caller.</param>
    /// <param name="timeLimit">The longest time to wait. The action goes on after it.</param>
    /// <exception cref="TimeoutException">The action did not end in time.</exception>
    internal static void Run(Action action, TimeSpan timeLimit)
    {
        Action finish = static () => { };
        var thread = new Thread(() =>
        {
            try
            {
                action();
            }
            catch (Exception exception)
            {
                finish = ExceptionDispatchInfo.Capture(exception).Throw;
            }
        }) { IsBackground = true, Name = "Crash dump" };
        thread.Start();
        if (!thread.Join(timeLimit))
        {
            throw new TimeoutException("The dump was not complete in time.");
        }

        finish();
    }

    /// <summary>Writes a dump on the current thread. An incomplete file is deleted.</summary>
    /// <param name="request">The dump.</param>
    /// <exception cref="NativeWin32Exception">The process cannot be opened, or Windows could not write the dump.</exception>
    internal static void Write(CrashDumpRequest request)
    {
        using var process = new SafeProcessHandle(
            Kernel32Api.OpenProcess(
                ProcessAccessRights.QueryInformation | ProcessAccessRights.VirtualMemoryRead | ProcessAccessRights.DuplicateHandle,
                inheritHandle: false,
                request.ProcessId),
            ownsHandle: true);
        if (process.IsInvalid)
        {
            throw new NativeWin32Exception(Marshal.GetLastWin32Error());
        }

        _ = Directory.CreateDirectory(Path.Combine(request.Path, ".."));
        bool isWritten;
        int error;
        lock (WriteGate)
        {
            using var file = new FileStream(request.Path, FileMode.Create, FileAccess.ReadWrite, FileShare.None);
            isWritten = _write(process, file.SafeFileHandle, request);
            error = Marshal.GetLastWin32Error();
        }

        if (isWritten)
        {
            return;
        }

        File.Delete(request.Path);
        throw new NativeWin32Exception(NativeError.ToErrorCode(error));
    }

    /// <summary>Gets the native flags, which are the ones that the .NET tool <c>createdump</c> uses.</summary>
    /// <param name="kind">The kind of the dump.</param>
    /// <returns>The flags.</returns>
    /// <exception cref="ArgumentOutOfRangeException">The kind is unknown.</exception>
    private static uint GetFlags(CrashDumpKind kind) => kind switch
    {
        CrashDumpKind.Mini => MiniFlags,
        CrashDumpKind.Heap => HeapFlags,
        CrashDumpKind.Full => FullFlags,
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "The kind is unknown."),
    };
}
