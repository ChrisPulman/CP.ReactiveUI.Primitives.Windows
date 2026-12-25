// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using System.Diagnostics;
using Microsoft.Win32.SafeHandles;

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies crash dumps. Only a child process is read for real, because a dump of the test process could stop the test run.</summary>
public sealed class CrashDumpTests
{
    /// <summary>The Windows error for a process that does not exist.</summary>
    private const int InvalidParameter = 87;

    /// <summary>The event id of a dump that failed.</summary>
    private const int FailedEventId = 2510;

    /// <summary>The first bytes of a dump.</summary>
    private const string Signature = "MDMP";

    /// <summary>The flags of each kind, which the .NET tool createdump uses too.</summary>
    private const uint MiniFlags = 0x1005;

    /// <summary>The flags for the writable memory.</summary>
    private const uint HeapFlags = 0x41A25;

    /// <summary>The flags for all memory.</summary>
    private const uint FullFlags = 0x41827;

    /// <summary>The longest wait for a dump.</summary>
    private static readonly TimeSpan WaitTime = TimeSpan.FromSeconds(30);

    /// <summary>Verifies real dumps of a child process, also in a directory that does not exist and over an older file.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Write_ChildProcess_WritesDumpAsync()
    {
        using var directory = new TemporaryDirectory();
        using var child = new ChildProcess();
        var path = Path.Combine(directory.Path, "new", "child.dmp");

        CrashDump.Write(child.Process.Id, path, CrashDumpKind.Mini);
        await Assert.That(ReadSignature(path)).IsEqualTo(Signature);

        CrashDump.Write(child.Process.Id, path, CrashDumpKind.Heap);
        await Assert.That(ReadSignature(path)).IsEqualTo(Signature);
        await Assert.That(child.Process.HasExited).IsFalse();
    }

    /// <summary>Verifies a real dump with an exception, which the native function reads from the memory of this process.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Write_WithException_WritesDumpAsync()
    {
        // An EXCEPTION_POINTERS structure, with space for its EXCEPTION_RECORD, which starts with the code, and its CONTEXT.
        const int Code = 0x12345678;
        const int RecordOffset = 64;
        const int ContextOffset = 512;
        const int Size = 8192;
        using var directory = new TemporaryDirectory();
        using var child = new ChildProcess();
        var path = Path.Combine(directory.Path, "child.dmp");
        var threadId = child.Process.Threads[0].Id;
        var memory = Marshal.AllocHGlobal(Size);
        try
        {
            Marshal.Copy(new byte[Size], 0, memory, Size);
            Marshal.WriteIntPtr(memory, memory + RecordOffset);
            Marshal.WriteIntPtr(memory, IntPtr.Size, memory + ContextOffset);
            Marshal.WriteInt32(memory, RecordOffset, Code);
            CrashDump.Write(new(child.Process.Id, path, MiniFlags, (uint)threadId, memory.ToInt64()));
        }
        finally
        {
            Marshal.FreeHGlobal(memory);
        }

        await Assert.That(ReadSignature(path)).IsEqualTo(Signature);
        await Assert.That(ReadException(path)).IsEqualTo((threadId, Code));
    }

    /// <summary>Verifies a process that does not exist and a path that cannot be a file are reported.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Write_WrongTarget_ReportsErrorAsync()
    {
        using var directory = new TemporaryDirectory();
        var path = Path.Combine(directory.Path, "none.dmp");
        var failure = await Assert.That(() => CrashDump.Write(0, path, CrashDumpKind.Mini)).ThrowsExactly<NativeWin32Exception>();
        await Assert.That(failure!.NativeErrorCode).IsEqualTo(InvalidParameter);
        await Assert.That(File.Exists(path)).IsFalse();

        await Assert.That(() => CrashDump.Write(directory.Path, CrashDumpKind.Mini)).ThrowsExactly<UnauthorizedAccessException>();
        await Assert.That(static () => CrashDump.Write(null!, CrashDumpKind.Mini)).ThrowsExactly<ArgumentNullException>();
        await Assert.That(static () => CrashDump.Write(" ", CrashDumpKind.Mini)).ThrowsExactly<ArgumentException>();
        await Assert.That(() => CrashDump.Write(path, (CrashDumpKind)Three)).ThrowsExactly<ArgumentOutOfRangeException>();
    }

    /// <summary>Verifies this process is read on another thread with the flags of the kind.</summary>
    /// <param name="kind">The kind.</param>
    /// <param name="flags">The expected flags.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(CrashDumpKind.Mini, MiniFlags)]
    [Arguments(CrashDumpKind.Heap, HeapFlags)]
    [Arguments(CrashDumpKind.Full, FullFlags)]
    public async Task Write_ThisProcess_UsesOtherThreadAsync(CrashDumpKind kind, uint flags)
    {
        using var directory = new TemporaryDirectory();
        using var writer = new FakeWriter();
        var path = Path.Combine(directory.Path, "own.dmp");

        CrashDump.Write(path, kind);

        await Assert.That(writer.Request).IsEqualTo(new(Kernel32Api.GetCurrentProcessId(), path, flags, 0, 0));
        await Assert.That(writer.ThreadId).IsNotEqualTo(Environment.CurrentManagedThreadId);
        await Assert.That(File.Exists(path)).IsTrue();
    }

    /// <summary>Verifies an incomplete file is deleted and the Windows error is reported.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Write_Fails_DeletesFileAsync()
    {
        using var directory = new TemporaryDirectory();
        using var writer = new FakeWriter { IsFailing = true };
        var path = Path.Combine(directory.Path, "own.dmp");

        var failure = await Assert.That(() => CrashDump.Write(path, CrashDumpKind.Mini)).ThrowsExactly<NativeWin32Exception>();

        await Assert.That(failure!.NativeErrorCode).IsEqualTo(InvalidParameter);
        await Assert.That(File.Exists(path)).IsFalse();
    }

    /// <summary>Verifies an unhandled exception causes a dump with the name of the process and the time, and the oldest dumps are deleted.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task UnhandledException_WritesDumpAndDeletesOldestAsync()
    {
        using var directory = new TemporaryDirectory();
        using var writer = new FakeWriter();
        using var process = Process.GetCurrentProcess();
        string[] renamed = [$"{process.ProcessName}-20250101-000000-9.dmp_old", $"{process.ProcessName}-20250101-000000.dmp", $"{process.ProcessName}-report.dmp"];
        string[] kept = [$"{process.ProcessName}-20251231-235959-7.dmp", $"{process.ProcessName}-99999999-999999-1.dmp", "Other-20200101-000000-1.dmp", "notes.txt", .. renamed];
        string[] old = [$"{process.ProcessName}-20250101-000000-9.dmp", $"{process.ProcessName}-20250101-000001-1.dmp"];
        CreateFiles(directory.Path, [.. kept, .. old]);
        using var log = new RecordedLog();
        using var dumps = new UnhandledExceptionDump(new(directory.Path), HeapFlags, Two, new ManualClock(), WaitTime);
        dumps.OnUnhandledException(this, new(new InvalidOperationException(), isTerminating: true));

        var expected = $"{process.ProcessName}-20260102-030405-{Kernel32Api.GetCurrentProcessId()}.dmp";
        await Assert.That(Array.ConvertAll(new DirectoryInfo(directory.Path).GetFiles(), static file => file.Name)).IsEquivalentTo([.. kept, expected]);
        await Assert.That(writer.Request!.Flags).IsEqualTo(HeapFlags);
        await Assert.That(writer.Request.ThreadId).IsEqualTo((uint)Kernel32Api.GetCurrentThreadId());
        await Assert.That(log.Entries).IsEmpty();
    }

    /// <summary>Verifies failures of the dump and of the deletion are logged and do not reach the runtime.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task UnhandledException_Failures_AreLoggedAsync()
    {
        using var directory = new TemporaryDirectory();
        using var writer = new FakeWriter();
        using var process = Process.GetCurrentProcess();
        var old = Path.Combine(directory.Path, $"{process.ProcessName}-20250101-000000-9.dmp");
        using var log = new RecordedLog();
        using var dumps = new UnhandledExceptionDump(new(directory.Path), MiniFlags, 1, new ManualClock(), WaitTime);
        RunWithOpenFile(old, () => dumps.OnUnhandledException(this, new(new InvalidOperationException(), isTerminating: true)));

        await Assert.That(File.Exists(old)).IsTrue();
        await Assert.That(File.Exists(writer.Request!.Path)).IsTrue();
        await Assert.That(log.Entries.Count).IsEqualTo(1);

        writer.IsFailing = true;
        dumps.OnUnhandledException(this, new(new InvalidOperationException(), isTerminating: true));
        await Assert.That(log.Entries.Count).IsEqualTo(Two);
        await Assert.That((log.Entries[1].Exception as NativeWin32Exception)?.NativeErrorCode).IsEqualTo(InvalidParameter);
        await Assert.That(log.Entries.TrueForAll(static entry => entry is { EventId: FailedEventId, Level: LogLevel.Error })).IsTrue();
    }

    /// <summary>Verifies the end of the process does not wait longer than the limit.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task UnhandledException_DumpHangs_StopsWaitingAsync()
    {
        using var directory = new TemporaryDirectory();
        using var writer = new FakeWriter();
        using var log = new RecordedLog();
        using (writer.Block())
        using (var dumps = new UnhandledExceptionDump(new(directory.Path), MiniFlags, 1, new ManualClock(), TimeSpan.FromMilliseconds(1)))
        {
            dumps.OnUnhandledException(this, new(new InvalidOperationException(), isTerminating: true));
        }

        await Assert.That(log.Entries[0].Exception is TimeoutException).IsTrue();

        // The next dump waits until the first one has closed its file, so the directory can be deleted.
        _ = await TaskTimeout.WithinAsync(writer.Completed, WaitTime);
        CrashDump.Write(Path.Combine(directory.Path, "next.dmp"), CrashDumpKind.Mini);
    }

    /// <summary>Verifies a runtime without native exceptions still gets a dump.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ReadExceptionAddress_NotSupported_IsZeroAsync()
    {
        await Assert.That(UnhandledExceptionDump.ReadExceptionAddress(static () => throw new PlatformNotSupportedException())).IsEqualTo(0L);
        await Assert.That(UnhandledExceptionDump.ReadExceptionAddress(static () => new(One))).IsEqualTo((long)One);
    }

    /// <summary>Verifies the public method creates the directory and checks its arguments.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task WriteOnUnhandledException_ChecksArgumentsAsync()
    {
        using var directory = new TemporaryDirectory();
        var path = Path.Combine(directory.Path, "Dumps");
        CrashDump.WriteOnUnhandledException(path, CrashDumpKind.Mini, 1).Dispose();

        await Assert.That(Directory.Exists(path)).IsTrue();
        await Assert.That(static () => CrashDump.WriteOnUnhandledException(null!, CrashDumpKind.Mini, 1)).ThrowsExactly<ArgumentNullException>();
        await Assert.That(() => CrashDump.WriteOnUnhandledException(path, CrashDumpKind.Mini, 0)).ThrowsExactly<ArgumentOutOfRangeException>();
        await Assert.That(() => CrashDump.WriteOnUnhandledException(path, (CrashDumpKind)Three, 1)).ThrowsExactly<ArgumentOutOfRangeException>();
    }

    /// <summary>Creates files.</summary>
    /// <param name="directory">The directory.</param>
    /// <param name="names">The names.</param>
    private static void CreateFiles(string directory, string[] names)
    {
        foreach (var name in names)
        {
            File.WriteAllText(Path.Combine(directory, name), name);
        }
    }

    /// <summary>Runs an action while a new file is in use.</summary>
    /// <param name="path">The path of the file.</param>
    /// <param name="action">The action.</param>
    private static void RunWithOpenFile(string path, Action action)
    {
        using var file = new FileStream(path, FileMode.Create, FileAccess.ReadWrite, FileShare.None);
        action();
    }

    /// <summary>Reads the first four characters of a file.</summary>
    /// <param name="path">The path.</param>
    /// <returns>The characters.</returns>
    private static string ReadSignature(string path)
    {
        using var reader = new BinaryReader(File.OpenRead(path));
        return Encoding.ASCII.GetString(reader.ReadBytes(Signature.Length));
    }

    /// <summary>Reads the exception of a dump.</summary>
    /// <param name="path">The path of the file.</param>
    /// <returns>The thread and the code of the exception.</returns>
    /// <exception cref="InvalidDataException">The dump has no exception.</exception>
    private static (int ThreadId, int Code) ReadException(string path)
    {
        // The offsets in MINIDUMP_HEADER, MINIDUMP_DIRECTORY and MINIDUMP_EXCEPTION_STREAM.
        const int StreamCount = 8;
        const int EntrySize = 12;
        const int Position = 8;
        const int ExceptionCode = 8;
        const int ExceptionStream = 6;
        var data = File.ReadAllBytes(path);
        var entry = BitConverter.ToInt32(data, StreamCount + sizeof(int));
        for (var remaining = BitConverter.ToInt32(data, StreamCount); remaining > 0; remaining--)
        {
            if (BitConverter.ToInt32(data, entry) == ExceptionStream)
            {
                var stream = BitConverter.ToInt32(data, entry + Position);
                return (BitConverter.ToInt32(data, stream), BitConverter.ToInt32(data, stream + ExceptionCode));
            }

            entry += EntrySize;
        }

        throw new InvalidDataException("The dump has no exception.");
    }

    /// <summary>Takes the place of the native function.</summary>
    private sealed class FakeWriter : IDisposable
    {
        /// <summary>The replaced call.</summary>
        private readonly IDisposable _operations;

        /// <summary>Lets a call go on.</summary>
        private readonly ManualResetEventSlim _gate = new(initialState: true);

        /// <summary>Ends with the first call.</summary>
        private readonly TaskCompletionSource<bool> _completed = new(TaskCreationOptions.RunContinuationsAsynchronously);

        /// <summary>Initializes a new instance of the <see cref="FakeWriter"/> class.</summary>
        internal FakeWriter() => _operations = CrashDump.OverrideOperationsForTesting(Write);

        /// <summary>Gets or sets a value indicating whether each call fails.</summary>
        internal bool IsFailing { get; set; }

        /// <summary>Gets the last dump.</summary>
        internal CrashDumpRequest? Request { get; private set; }

        /// <summary>Gets the managed identifier of the thread of the last call.</summary>
        internal int ThreadId { get; private set; }

        /// <summary>Gets the end of the first call.</summary>
        internal Task<bool> Completed => _completed.Task;

        /// <inheritdoc />
        public void Dispose()
        {
            _operations.Dispose();
            _gate.Dispose();
        }

        /// <summary>Lets the calls wait.</summary>
        /// <returns>An object that lets them go on.</returns>
        internal IDisposable Block()
        {
            _gate.Reset();
            return Scope.Create(_gate, static gate => gate.Set());
        }

        /// <summary>Records a call.</summary>
        /// <param name="process">The process.</param>
        /// <param name="file">The file.</param>
        /// <param name="request">The dump.</param>
        /// <returns><see langword="true"/> on success.</returns>
        private bool Write(SafeProcessHandle process, SafeFileHandle file, CrashDumpRequest request)
        {
            Request = request;
            ThreadId = Environment.CurrentManagedThreadId;
            _gate.Wait();
            _ = _completed.TrySetResult(true);

#if NETFRAMEWORK
            // The process does not exist, so this call sets the Windows error.
            _ = Kernel32Api.OpenProcess(ProcessAccessRights.QueryInformation, inheritHandle: false, 0);
#else
            // The native function reports its error as an HRESULT, which contains the Windows error.
            const int InvalidParameterResult = unchecked((int)0x80070057);
            Marshal.SetLastPInvokeError(InvalidParameterResult);
#endif
            return !IsFailing && !process.IsInvalid && !file.IsInvalid;
        }
    }

    /// <summary>A directory of one test.</summary>
    private sealed class TemporaryDirectory : IDisposable
    {
        /// <summary>Initializes a new instance of the <see cref="TemporaryDirectory"/> class.</summary>
        internal TemporaryDirectory() => Directory.CreateDirectory(Path);

        /// <summary>Gets the path.</summary>
        internal string Path { get; } = System.IO.Path.Combine(System.IO.Path.GetTempPath(), $"CP.CrashDumpTests.{Guid.NewGuid():N}");

        /// <inheritdoc />
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Dispose() => Directory.Delete(Path, recursive: true);
    }

    /// <summary>Runs a command interpreter that waits for input without a window.</summary>
    private sealed class ChildProcess : IDisposable
    {
        /// <summary>The longest wait for the process to exit, in milliseconds.</summary>
        private const int ExitTimeoutMilliseconds = 30_000;

        /// <summary>Initializes a new instance of the <see cref="ChildProcess"/> class, which waits until the process has its first thread.</summary>
        internal ChildProcess()
        {
            Process = Process.Start(new ProcessStartInfo
            {
                FileName = Path.Combine(Environment.SystemDirectory, "cmd.exe"),
                CreateNoWindow = true,
                RedirectStandardInput = true,
                RedirectStandardOutput = true,
                UseShellExecute = false,
            })!;

            // The first output shows that the process has loaded its modules. A process that starts cannot be read yet.
            _ = Process.StandardOutput.Read();
        }

        /// <summary>Gets the process.</summary>
        internal Process Process { get; }

        /// <summary>Ends the process.</summary>
        public void Dispose()
        {
            Process.Kill();
            _ = Process.WaitForExit(ExitTimeoutMilliseconds);
            Process.Dispose();
        }
    }
}
