// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using System.Drawing.Printing;
using TUnit.Assertions.Enums;
#if REACTIVE_TEST_SHIM
using CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Printing;
#else
using CP.ReactiveUI.Primitives.Windows.Desktop.Printing;
#endif

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies the calls of the print spooler, the conversion of its structures and the wait for changes.</summary>
public sealed class PrinterSpoolerTests
{
    /// <summary>The Windows error for a printer that does not exist.</summary>
    private const int InvalidPrinterName = 1801;

    /// <summary>The Windows error for a spooler that does not run.</summary>
    private const int SpoolerStopped = 1722;

    /// <summary>The Windows error for a refused access.</summary>
    private const int AccessDenied = 5;

    /// <summary>The Windows error for a missing file, which means that there is no default printer.</summary>
    private const int FileNotFound = 2;

    /// <summary>The Windows error for a buffer that is too small.</summary>
    private const int InsufficientBuffer = 122;

    /// <summary>The value PRINTER_CHANGE_JOB.</summary>
    private const uint JobChanges = 0xFF00;

    /// <summary>The printer that each Windows installation has by default.</summary>
    private const string PdfPrinter = "Microsoft Print to PDF";

    /// <summary>The other name in the native memory.</summary>
    private const string Second = "second";

    /// <summary>A name in the native memory.</summary>
    private const string First = "first";

    /// <summary>The longest wait.</summary>
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(60);

    /// <summary>Verifies the list has names and at most one default printer.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task GetPrinters_Computer_HaveNamesAndOneDefaultAsync()
    {
        var defaultPrinter = PrinterMonitoring.GetDefaultPrinter();
        var defaults = 0;
        foreach (var printer in PrinterMonitoring.GetPrinters())
        {
            await Assert.That(printer.Name).IsNotEmpty();
            await Assert.That(printer.IsDefault).IsEqualTo(string.Equals(printer.Name, defaultPrinter, StringComparison.OrdinalIgnoreCase));
            defaults += printer.IsDefault ? 1 : 0;
        }

        await Assert.That(defaults).IsLessThanOrEqualTo(1);
    }

    /// <summary>Verifies an installed printer has a queue. A computer without a printer or without a running spooler is accepted.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task GetQueue_InstalledPrinter_HasNameAsync()
    {
        foreach (var printer in PrinterMonitoring.GetPrinters())
        {
            if (printer.IsNetwork)
            {
                continue;
            }

            try
            {
                var queue = PrinterMonitoring.GetQueue(printer.Name);
                await Assert.That(queue.PrinterName).IsEqualTo(printer.Name);
                await Assert.That(queue.Jobs).IsNotNull();
            }
            catch (Win32Exception exception)
            {
                await Assert.That(exception.NativeErrorCode).IsEqualTo(SpoolerStopped);
            }
        }
    }

    /// <summary>Verifies the calls for a printer that does not exist fail, and that the default printer stays.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Calls_UnknownPrinter_ReportErrorAsync()
    {
        var name = CreateUnknownName();
        var defaultPrinter = PrinterMonitoring.GetDefaultPrinter();

        var failure = await Assert.That(() => PrinterMonitoring.GetQueue(name)).ThrowsExactly<Win32Exception>();
        await Assert.That(failure!.NativeErrorCode is InvalidPrinterName or SpoolerStopped).IsTrue();
        await Assert.That(() => PrinterMonitoring.ControlJob(name, 1, PrintJobCommand.Pause)).ThrowsExactly<Win32Exception>();
        await Assert.That(() => PrinterMonitoring.SetDefaultPrinter(name)).ThrowsExactly<Win32Exception>();
        await Assert.That(PrinterMonitoring.GetDefaultPrinter()).IsEqualTo(defaultPrinter);
    }

    /// <summary>Verifies a job that does not exist is reported.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ControlJob_MissingJob_ReportsErrorAsync()
    {
        foreach (var printer in PrinterMonitoring.GetPrinters())
        {
            if (!printer.IsNetwork)
            {
                await Assert.That(() => PrinterMonitoring.ControlJob(printer.Name, int.MaxValue, PrintJobCommand.Pause)).ThrowsExactly<Win32Exception>();
            }
        }
    }

    /// <summary>Verifies the stream of a printer that does not exist ends with the error of the spooler.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ObserveQueue_UnknownPrinter_EndsWithErrorAsync()
    {
        var recorder = new SnapshotRecorder<PrintQueueSnapshot>();
        using var subscription = PrinterMonitoring.ObserveQueue(CreateUnknownName()).Subscribe(recorder);
        await recorder.WaitForEndAsync();
        await Assert.That((recorder.Error as Win32Exception)?.NativeErrorCode is InvalidPrinterName or SpoolerStopped).IsTrue();
        await Assert.That(recorder.Values.Length).IsEqualTo(0);
    }

    /// <summary>Verifies the printer list comes first, or an error when the spooler does not run.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ObservePrinters_Computer_StartsWithListAsync()
    {
        var recorder = new SnapshotRecorder<IReadOnlyList<PrinterInfo>>();
        using (PrinterMonitoring.ObservePrinters().Subscribe(recorder))
        {
            await recorder.WaitForAsync(static record => record.Error is not null || record.Values.Length > 0);
        }

        await Assert.That(recorder.Values.Length > 0 || recorder.Error is Win32Exception).IsTrue();
    }

    /// <summary>Verifies the spooler signals a print job. A computer without the PDF printer or without a running spooler is accepted.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Watch_PrintJob_SignalsAsync()
    {
        var file = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.pdf");
        var registered = new TaskCompletionSource<Exception?>(TaskCreationOptions.RunContinuationsAsynchronously);
        var signaled = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        using var registration = new WindowsPrinterApi().Watch(
            PdfPrinter,
            JobChanges,
            () => _ = registered.TrySetResult(null) || signaled.TrySetResult(true),
            exception => _ = registered.TrySetResult(exception) || signaled.TrySetException(exception));
        await TaskTimeout.WithinAsync(registered.Task, Timeout);
        if (await registered.Task is Win32Exception error)
        {
            await Assert.That(error.NativeErrorCode is InvalidPrinterName or SpoolerStopped).IsTrue();
            return;
        }

        try
        {
            using var document = new PrintDocument { PrintController = new StandardPrintController() };
            document.PrinterSettings.PrinterName = PdfPrinter;
            document.PrinterSettings.PrintToFile = true;
            document.PrinterSettings.PrintFileName = file;
            document.PrintPage += static (_, page) => page.HasMorePages = false;
            document.Print();
            await TaskTimeout.WithinAsync(signaled.Task, Timeout);
            await Assert.That(await signaled.Task).IsTrue();
        }
        finally
        {
            // The spooler writes the file after Print returned.
            _ = SpinWait.SpinUntil(() => TryDeleteOutput(file), TimeSpan.FromSeconds(Thirty));
        }
    }

    /// <summary>Verifies the spooler rejects a notification without a filter.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Notification_EmptyFilter_ReportsErrorAsync() =>
        await Assert.That(static () => new PrinterNotification(null, 0)).ThrowsExactly<Win32Exception>();

    /// <summary>Verifies a list that grows between two calls is read again, and that an error is reported.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Read_GrowingList_IsReadAgainAsync()
    {
        List<uint> sizes = [];
        await Assert.That(ReadSize(sizes, [InsufficientBuffer, InsufficientBuffer, 0])).IsEqualTo(Two);
        await Assert.That(string.Join(",", sizes)).IsEqualTo("0,1,2");
        await Assert.That(ReadSize([], [0])).IsEqualTo(0);
        var failure = await Assert.That(static () => ReadSize([], [InsufficientBuffer, AccessDenied])).ThrowsExactly<Win32Exception>();
        await Assert.That(failure!.NativeErrorCode).IsEqualTo(AccessDenied);
    }

    /// <summary>Verifies a longer name is read again, a missing name is null, and an error is reported.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ReadName_Results_AreConvertedAsync()
    {
        await Assert.That(ReadName([InsufficientBuffer, InsufficientBuffer, 0])).IsEqualTo("A");
        await Assert.That(ReadName([FileNotFound])).IsNull();
        var failure = await Assert.That(static () => ReadName([AccessDenied])).ThrowsExactly<Win32Exception>();
        await Assert.That(failure!.NativeErrorCode).IsEqualTo(AccessDenied);
    }

    /// <summary>Verifies the native printers are copied.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task CreatePrinters_NativeMemory_IsCopiedAsync()
    {
        const uint NetworkAttribute = 0x10;
        NativePrinter[] native = [new(First, null, 0), new(Second, null, NetworkAttribute)];
        var printers = ReadPrinters(native, "FIRST");
        await Assert.That(printers).IsEquivalentTo([new PrinterInfo(First, true, false), new PrinterInfo(Second, false, true)], CollectionOrdering.Matching);
        printers = ReadPrinters(native, null);
        await Assert.That(printers[0].IsDefault).IsFalse();
    }

    /// <summary>Verifies the native state of a printer is copied.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task CreateState_NativeMemory_IsCopiedAsync()
    {
        const uint WorksOffline = 0x400;
        var native = default(NativeState) with
        {
            Parameters = First,
            Attributes = WorksOffline,
            Priority = One,
            UntilTime = Two,
            Status = (uint)PrinterConditions.PaperJam,
            JobCount = Six,
            AveragePagesPerMinute = Three,
        };
        var state = ReadState(native);
        await Assert.That(state).IsEqualTo((PrinterConditions.PaperJam, true, (uint)Six));
        state = ReadState(default);
        await Assert.That(state).IsEqualTo((PrinterConditions.None, false, 0U));
    }

    /// <summary>Verifies the native jobs are copied, also without texts and without a time.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task CreateJobs_NativeMemory_IsCopiedAsync()
    {
        const ushort Year = 2026;
        var submitted = new PrinterSystemTime(Year, Month: Two, DayOfWeek: One, Day: Three, Hour: Four, Minute: Six, Second: Twelve, Milliseconds: Sixteen);
        NativeJob[] native =
        [
            new(One, "printer", "machine", "user", "document", "data", "status", (uint)PrintJobConditions.Paused, Six, Two, Three, Four, submitted),
            new(Two, null, null, null, null, null, null, 0, 0, 0, 0, 0, default),
        ];
        var jobs = ReadJobs(native);

        var expected = new DateTimeOffset(Year, Two, Three, Four, Six, Twelve, Sixteen, TimeSpan.Zero);
        await Assert.That(jobs.Length).IsEqualTo(Two);
        await Assert.That(jobs[0]).IsEqualTo(new(One, "document", "user", "machine", PrintJobConditions.Paused, "status", Two, Three, Four, expected));
        await Assert.That(jobs[1]).IsEqualTo(new(Two, null, null, null, PrintJobConditions.None, null, 0, 0, 0, null));
    }

    /// <summary>Verifies the sizes of the native structures.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task NativeStructures_Sizes_MatchWindowsAsync()
    {
        var is64Bit = Environment.Is64BitProcess;
        await Assert.That(Marshal.SizeOf<NativePrinter>()).IsEqualTo(is64Bit ? 0x18 : 0xC);
        await Assert.That(Marshal.SizeOf<NativeState>()).IsEqualTo(is64Bit ? 0x88 : 0x54);
        await Assert.That(Marshal.SizeOf<NativeJob>()).IsEqualTo(is64Bit ? 0x60 : 0x40);
        await Assert.That(Marshal.SizeOf<PrinterSystemTime>()).IsEqualTo(Sixteen);
    }

    /// <summary>Verifies the loop reports the registration and each change, and releases the registration after its end.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Loop_Changes_AreReportedUntilDisposalAsync()
    {
        using var changed = new SemaphoreSlim(0);
        using var notification = new FakeNotification();
        var loop = new PrinterWatchLoop(() => notification, () => changed.Release(), static _ => { });
        loop.Start();
        await Assert.That(await changed.WaitAsync(Timeout)).IsTrue();
        notification.Signal();
        await Assert.That(await changed.WaitAsync(Timeout)).IsTrue();
        notification.Signal();
        await Assert.That(await changed.WaitAsync(Timeout)).IsTrue();
        await Assert.That(notification.Resets).IsEqualTo(Two);

        loop.Dispose();
        await TaskTimeout.WithinAsync(notification.Released, Timeout);
        await Assert.That(changed.CurrentCount).IsEqualTo(0);
    }

    /// <summary>Verifies the loop reports a failed registration and a failed reset, and releases what it opened.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Loop_Failures_AreReportedAsync()
    {
        List<Exception> failures = [];
        using (var rejected = new PrinterWatchLoop(static () => throw new Win32Exception(AccessDenied), static () => { }, failures.Add))
        {
            rejected.Run();
        }

        using var notification = new FakeNotification { ResetFails = true };
        notification.Signal();
        using (var broken = new PrinterWatchLoop(() => notification, static () => { }, failures.Add))
        {
            broken.Run();
        }

        await Assert.That(failures.Count).IsEqualTo(Two);
        await Assert.That(failures[0]).IsTypeOf<Win32Exception>();
        await Assert.That(failures[1]).IsTypeOf<InvalidOperationException>();
        await Assert.That(notification.Released.IsCompleted).IsTrue();
    }

    /// <summary>Creates the name of a printer that does not exist.</summary>
    /// <returns>The name.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static string CreateUnknownName() => Guid.NewGuid().ToString("N");

    /// <summary>Deletes the output of a print job. The spooler creates, writes and closes it on its own threads.</summary>
    /// <param name="path">The path of the output.</param>
    /// <returns>Whether the file is deleted. The answer is <see langword="false"/> while the file is missing, empty or in use.</returns>
    private static bool TryDeleteOutput(string path)
    {
        try
        {
            if (new FileInfo(path) is not { Exists: true, Length: > 0 })
            {
                return false;
            }

            File.Delete(path);
            return true;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    /// <summary>Reads a list whose needed size grows by one byte with each call.</summary>
    /// <param name="sizes">Receives the sizes of the buffers.</param>
    /// <param name="results">The results of the calls.</param>
    /// <returns>The number of entries, which is the size of the last buffer.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static unsafe uint ReadSize(List<uint> sizes, int[] results) => WindowsPrinterApi.Read(
        (byte* _, uint size, out uint needed, out uint count) =>
        {
            sizes.Add(size);
            needed = size + 1;
            count = size;
            return results[sizes.Count - 1];
        },
        static (_, count) => count);

    /// <summary>Reads a name whose needed length grows by one character with each call.</summary>
    /// <param name="results">The results of the calls.</param>
    /// <returns>The name.</returns>
    private static unsafe string? ReadName(int[] results)
    {
        var call = 0;
        return WindowsPrinterApi.ReadName((char* buffer, ref uint length) =>
        {
            if (buffer is not null)
            {
                *buffer = 'A';
            }

            length++;
            call++;
            return results[call - 1];
        });
    }

    /// <summary>Copies native printers.</summary>
    /// <param name="printers">The native printers.</param>
    /// <param name="defaultPrinter">The default printer.</param>
    /// <returns>The printers.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static unsafe PrinterInfo[] ReadPrinters(NativePrinter[] printers, string? defaultPrinter) =>
        Read(printers, (address, count) => WindowsPrinterApi.CreatePrinters((byte*)address, count, defaultPrinter));

    /// <summary>Copies the native state of a printer.</summary>
    /// <param name="state">The native state.</param>
    /// <returns>The conditions, whether the user selected offline work, and the number of jobs.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static unsafe (PrinterConditions Conditions, bool WorksOffline, uint JobCount) ReadState(in NativeState state) =>
        Read([state], static (address, _) => WindowsPrinterApi.CreateState((byte*)address));

    /// <summary>Copies native jobs.</summary>
    /// <param name="jobs">The native jobs.</param>
    /// <returns>The jobs.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static unsafe PrintJobInfo[] ReadJobs(NativeJob[] jobs) =>
        Read(jobs, static (address, count) => WindowsPrinterApi.CreateJobs((byte*)address, count));

    /// <summary>Lets Windows marshalling write structures into native memory, and reads them.</summary>
    /// <typeparam name="TNative">The structure type.</typeparam>
    /// <typeparam name="T">The result type.</typeparam>
    /// <param name="values">The structures.</param>
    /// <param name="read">Reads the structures from their address.</param>
    /// <returns>The result.</returns>
    private static T Read<TNative, T>(TNative[] values, Func<nint, uint, T> read)
        where TNative : struct
    {
        var size = Marshal.SizeOf<TNative>();
        var address = Marshal.AllocCoTaskMem(size * values.Length);
        try
        {
            for (var index = 0; index < values.Length; index++)
            {
                Marshal.StructureToPtr(values[index], address + (index * size), false);
            }

            return read(address, (uint)values.Length);
        }
        finally
        {
            for (var index = 0; index < values.Length; index++)
            {
                Marshal.DestroyStructure<TNative>(address + (index * size));
            }

            Marshal.FreeCoTaskMem(address);
        }
    }

    /// <summary>The structure PRINTER_INFO_4W.</summary>
    /// <param name="PrinterName">The printer name.</param>
    /// <param name="ServerName">The server name.</param>
    /// <param name="Attributes">The attributes.</param>
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private readonly record struct NativePrinter(string? PrinterName, string? ServerName, uint Attributes);

    /// <summary>The structure PRINTER_INFO_2W. The device settings and the security descriptor are pointers too, and stay null here.</summary>
    /// <param name="ServerName">The server name.</param>
    /// <param name="PrinterName">The printer name.</param>
    /// <param name="ShareName">The share name.</param>
    /// <param name="PortName">The port names.</param>
    /// <param name="DriverName">The driver name.</param>
    /// <param name="Comment">The comment.</param>
    /// <param name="Location">The location.</param>
    /// <param name="DevMode">The device settings.</param>
    /// <param name="SeparatorFile">The file of the separator page.</param>
    /// <param name="PrintProcessor">The print processor.</param>
    /// <param name="DataType">The data type.</param>
    /// <param name="Parameters">The parameters of the print processor.</param>
    /// <param name="SecurityDescriptor">The security descriptor.</param>
    /// <param name="Attributes">The attributes.</param>
    /// <param name="Priority">The priority of the printer.</param>
    /// <param name="DefaultPriority">The priority of a new job.</param>
    /// <param name="StartTime">The start of the working time.</param>
    /// <param name="UntilTime">The end of the working time.</param>
    /// <param name="Status">The conditions.</param>
    /// <param name="JobCount">The number of jobs.</param>
    /// <param name="AveragePagesPerMinute">The average speed.</param>
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private readonly record struct NativeState(
        string? ServerName,
        string? PrinterName,
        string? ShareName,
        string? PortName,
        string? DriverName,
        string? Comment,
        string? Location,
        string? DevMode,
        string? SeparatorFile,
        string? PrintProcessor,
        string? DataType,
        string? Parameters,
        string? SecurityDescriptor,
        uint Attributes,
        uint Priority,
        uint DefaultPriority,
        uint StartTime,
        uint UntilTime,
        uint Status,
        uint JobCount,
        uint AveragePagesPerMinute);

    /// <summary>The structure JOB_INFO_1W.</summary>
    /// <param name="JobId">The job.</param>
    /// <param name="PrinterName">The printer name.</param>
    /// <param name="MachineName">The computer.</param>
    /// <param name="UserName">The user.</param>
    /// <param name="Document">The document name.</param>
    /// <param name="DataType">The data type.</param>
    /// <param name="StatusText">The status text.</param>
    /// <param name="Status">The conditions.</param>
    /// <param name="Priority">The priority.</param>
    /// <param name="Position">The position.</param>
    /// <param name="TotalPages">The number of pages.</param>
    /// <param name="PagesPrinted">The number of printed pages.</param>
    /// <param name="Submitted">The creation time.</param>
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private readonly record struct NativeJob(
        uint JobId,
        string? PrinterName,
        string? MachineName,
        string? UserName,
        string? Document,
        string? DataType,
        string? StatusText,
        uint Status,
        uint Priority,
        uint Position,
        uint TotalPages,
        uint PagesPrinted,
        PrinterSystemTime Submitted);

    /// <summary>Reports changes without a spooler.</summary>
    private sealed class FakeNotification : IPrinterNotification
    {
        /// <summary>The change signal.</summary>
        private readonly AutoResetEvent _changed = new(false);

        /// <summary>Completes with the release.</summary>
        private readonly TaskCompletionSource<bool> _released = new(TaskCreationOptions.RunContinuationsAsynchronously);

        /// <inheritdoc />
        public WaitHandle Changed => _changed;

        /// <summary>Gets a value indicating whether a reset fails.</summary>
        internal bool ResetFails { get; init; }

        /// <summary>Gets the number of resets.</summary>
        internal int Resets { get; private set; }

        /// <summary>Gets a task that ends when the loop released the notification.</summary>
        internal Task Released => _released.Task;

        /// <inheritdoc />
        public void Reset()
        {
            Resets++;
            if (ResetFails)
            {
                throw new InvalidOperationException("reset");
            }
        }

        /// <inheritdoc />
        public void Dispose()
        {
            _changed.Dispose();
            _ = _released.TrySetResult(true);
        }

        /// <summary>Signals a change.</summary>
        internal void Signal() => _ = _changed.Set();
    }
}
