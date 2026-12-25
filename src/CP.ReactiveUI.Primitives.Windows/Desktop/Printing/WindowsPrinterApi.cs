// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Printing;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Printing;
#endif

/// <summary>Calls the print spooler.</summary>
internal sealed unsafe class WindowsPrinterApi : IPrinterApi
{
    /// <summary>The code of ERROR_FILE_NOT_FOUND, which means that there is no default printer.</summary>
    private const int ErrorFileNotFound = 2;

    /// <summary>The code of ERROR_INSUFFICIENT_BUFFER.</summary>
    private const int ErrorInsufficientBuffer = 122;

    /// <summary>The flags PRINTER_ENUM_LOCAL and PRINTER_ENUM_CONNECTIONS.</summary>
    private const uint LocalAndConnections = 0x6;

    /// <summary>The information level of PRINTER_INFO_4W, which Windows reads from the registry without the print server.</summary>
    private const uint ListLevel = 4;

    /// <summary>The information level of PRINTER_INFO_2W.</summary>
    private const uint StateLevel = 2;

    /// <summary>The information level of JOB_INFO_1W.</summary>
    private const uint JobLevel = 1;

    /// <summary>The attribute PRINTER_ATTRIBUTE_NETWORK.</summary>
    private const int NetworkAttribute = 0x10;

    /// <summary>The attribute PRINTER_ATTRIBUTE_WORK_OFFLINE.</summary>
    private const int WorkOfflineAttribute = 0x400;

    /// <summary>The number of fields of pointer size in PRINTER_INFO_4W: the printer and the server.</summary>
    private const int ListSlots = 2;

    /// <summary>The number of 32-bit fields in PRINTER_INFO_4W: the attributes.</summary>
    private const int ListNumbers = 1;

    /// <summary>The number of fields of pointer size in PRINTER_INFO_2W, which start with the server and the printer.</summary>
    private const int StateSlots = 13;

    /// <summary>The number field Status in PRINTER_INFO_2W, after Attributes, Priority, DefaultPriority, StartTime and UntilTime.</summary>
    private const int StatusNumber = 5;

    /// <summary>The number field cJobs in PRINTER_INFO_2W.</summary>
    private const int JobCountNumber = 6;

    /// <summary>The number of fields of pointer size in JOB_INFO_1W: the job, and the texts for printer, computer, user, document, data type and status.</summary>
    private const int JobSlots = 7;

    /// <summary>The number of 32-bit fields in JOB_INFO_1W: status, priority, position, pages and printed pages, and a time with the size of four.</summary>
    private const int JobNumbers = 9;

    /// <summary>The field pMachineName in JOB_INFO_1W.</summary>
    private const int MachineSlot = 2;

    /// <summary>The field pUserName in JOB_INFO_1W.</summary>
    private const int UserSlot = 3;

    /// <summary>The field pDocument in JOB_INFO_1W.</summary>
    private const int DocumentSlot = 4;

    /// <summary>The field pStatus in JOB_INFO_1W.</summary>
    private const int StatusTextSlot = 6;

    /// <summary>The number field Position in JOB_INFO_1W.</summary>
    private const int PositionNumber = 2;

    /// <summary>The number field TotalPages in JOB_INFO_1W.</summary>
    private const int TotalPagesNumber = 3;

    /// <summary>The number field PagesPrinted in JOB_INFO_1W.</summary>
    private const int PagesPrintedNumber = 4;

    /// <summary>The number field where Submitted starts in JOB_INFO_1W.</summary>
    private const int SubmittedNumber = 5;

    /// <inheritdoc />
    public IReadOnlyList<PrinterInfo> GetPrinters()
    {
        var defaultPrinter = GetDefaultPrinter();
        return Read(
            static (byte* buffer, uint size, out uint needed, out uint count) => PrinterNativeMethods.ToError(
                PrinterNativeMethods.NativeMethods.EnumPrinters(LocalAndConnections, null, ListLevel, buffer, size, out needed, out count)),
            (buffer, count) => CreatePrinters(buffer, count, defaultPrinter));
    }

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public string? GetDefaultPrinter() => ReadName(static (char* buffer, ref uint length) =>
        PrinterNativeMethods.ToError(PrinterNativeMethods.NativeMethods.GetDefaultPrinter(buffer, ref length)));

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int SetDefaultPrinter(string printerName) => PrinterNativeMethods.ToError(PrinterNativeMethods.NativeMethods.SetDefaultPrinter(printerName));

    /// <inheritdoc />
    public PrintQueueSnapshot GetQueue(string printerName)
    {
        using var printer = Open(printerName);
        var state = Read(
            (byte* buffer, uint size, out uint needed, out uint count) =>
            {
                count = 1;
                return PrinterNativeMethods.ToError(PrinterNativeMethods.NativeMethods.GetPrinter(printer, StateLevel, buffer, size, out needed));
            },
            static (buffer, _) => CreateState(buffer));
        var jobs = Read(
            (byte* buffer, uint size, out uint needed, out uint count) => PrinterNativeMethods.ToError(
                PrinterNativeMethods.NativeMethods.EnumJobs(printer, 0, Math.Max(1, state.JobCount), JobLevel, buffer, size, out needed, out count)),
            CreateJobs);
        return new(printerName, state.Conditions, state.WorksOffline, jobs);
    }

    /// <inheritdoc />
    public int ControlJob(string printerName, uint jobId, uint command)
    {
        using var printer = Open(printerName);
        return PrinterNativeMethods.ToError(PrinterNativeMethods.NativeMethods.SetJob(printer, jobId, 0, 0, command));
    }

    /// <inheritdoc />
    public IDisposable Watch(string? printerName, uint filter, Action changed, Action<Exception> failed)
    {
        PrinterWatchLoop loop = new(() => new PrinterNotification(printerName, filter), changed, failed);
        loop.Start();
        return loop;
    }

    /// <summary>Opens a printer or the local print server.</summary>
    /// <param name="printerName">The printer name, or null for the local print server.</param>
    /// <returns>The handle.</returns>
    /// <exception cref="NativeWin32Exception">Windows does not know the printer, or the spooler does not run.</exception>
    internal static PrinterHandle Open(string? printerName)
    {
        PrinterNativeMethods.Check(PrinterNativeMethods.NativeMethods.OpenPrinter(printerName, out var printer, 0));
        return printer;
    }

    /// <summary>Calls a spooler function until the buffer is large enough. The list can grow between two calls.</summary>
    /// <typeparam name="T">The result type.</typeparam>
    /// <param name="call">Calls the function.</param>
    /// <param name="parse">Copies the entries while the buffer cannot move, because they contain pointers into it.</param>
    /// <returns>The copy.</returns>
    /// <exception cref="NativeWin32Exception">The spooler reports an error.</exception>
    internal static T Read<T>(SpoolerBufferCall call, SpoolerBufferParser<T> parse)
    {
        byte[] data = [];
        while (true)
        {
            fixed (byte* buffer = data)
            {
                var error = call(buffer, (uint)data.Length, out var needed, out var count);
                switch (error)
                {
                    case 0:
                        return parse(buffer, count);
                    case ErrorInsufficientBuffer:
                    {
                        data = new byte[needed];
                        break;
                    }

                    default:
                        throw new NativeWin32Exception(error);
                }
            }
        }
    }

    /// <summary>Reads a printer name. The default printer can change between two calls, so a longer name causes another call.</summary>
    /// <param name="call">Calls the function.</param>
    /// <returns>The name, or null when there is no default printer.</returns>
    /// <exception cref="NativeWin32Exception">The spooler reports an error.</exception>
    internal static string? ReadName(SpoolerNameCall call)
    {
        char[] text = [];
        while (true)
        {
            fixed (char* buffer = text)
            {
                var length = (uint)text.Length;
                var error = call(buffer, ref length);
                switch (error)
                {
                    case 0:
                        return new(buffer);
                    case ErrorFileNotFound:
                        return null;
                    case ErrorInsufficientBuffer:
                    {
                        text = new char[length];
                        break;
                    }

                    default:
                        throw new NativeWin32Exception(error);
                }
            }
        }
    }

    /// <summary>Copies a printer list.</summary>
    /// <param name="buffer">The PRINTER_INFO_4W structures.</param>
    /// <param name="count">The number of printers.</param>
    /// <param name="defaultPrinter">The name of the default printer, or null.</param>
    /// <returns>The printers.</returns>
    internal static PrinterInfo[] CreatePrinters(byte* buffer, uint count, string? defaultPrinter)
    {
        var printers = new PrinterInfo[count];
        for (var index = 0; index < printers.Length; index++)
        {
            SpoolerRecord native = new(buffer + (index * SpoolerRecord.GetSize(ListSlots, ListNumbers)), ListSlots);
            var name = native.GetText(0)!;
            printers[index] = new(name, string.Equals(name, defaultPrinter, StringComparison.OrdinalIgnoreCase), (native.GetNumber(0) & NetworkAttribute) != 0);
        }

        return printers;
    }

    /// <summary>Copies the state of a printer.</summary>
    /// <param name="buffer">The PRINTER_INFO_2W structure.</param>
    /// <returns>The conditions, whether the user selected offline work, and the number of jobs.</returns>
    internal static (PrinterConditions Conditions, bool WorksOffline, uint JobCount) CreateState(byte* buffer)
    {
        SpoolerRecord native = new(buffer, StateSlots);
        return ((PrinterConditions)native.GetNumber(StatusNumber), (native.GetNumber(0) & WorkOfflineAttribute) != 0, unchecked((uint)native.GetNumber(JobCountNumber)));
    }

    /// <summary>Copies a job list.</summary>
    /// <param name="buffer">The JOB_INFO_1W structures.</param>
    /// <param name="count">The number of jobs.</param>
    /// <returns>The jobs.</returns>
    internal static PrintJobInfo[] CreateJobs(byte* buffer, uint count)
    {
        var jobs = new PrintJobInfo[count];
        for (var index = 0; index < jobs.Length; index++)
        {
            SpoolerRecord native = new(buffer + (index * SpoolerRecord.GetSize(JobSlots, JobNumbers)), JobSlots);
            jobs[index] = new(
                native.Identifier,
                native.GetText(DocumentSlot),
                native.GetText(UserSlot),
                native.GetText(MachineSlot),
                (PrintJobConditions)native.GetNumber(0),
                native.GetText(StatusTextSlot),
                native.GetNumber(PositionNumber),
                native.GetNumber(TotalPagesNumber),
                native.GetNumber(PagesPrintedNumber),
                native.GetTime(SubmittedNumber));
        }

        return jobs;
    }
}
