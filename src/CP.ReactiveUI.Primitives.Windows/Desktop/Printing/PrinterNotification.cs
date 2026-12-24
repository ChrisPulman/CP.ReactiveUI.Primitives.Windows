// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Printing;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Printing;
#endif

/// <summary>Owns one change notification of the spooler.</summary>
internal sealed class PrinterNotification : IPrinterNotification
{
    /// <summary>The printer or the print server. It must stay open until the notification is closed.</summary>
    private readonly PrinterHandle _printer;

    /// <summary>The notification.</summary>
    private readonly PrinterChangeHandle _change;

    /// <summary>Waits for the notification.</summary>
    private readonly AutoResetEvent _event = new(false);

    /// <summary>Initializes a new instance of the <see cref="PrinterNotification"/> class.</summary>
    /// <param name="printerName">The printer name, or null for the local print server.</param>
    /// <param name="filter">The PRINTER_CHANGE values.</param>
    /// <exception cref="NativeWin32Exception">The spooler rejects the printer or the filter.</exception>
    internal PrinterNotification(string? printerName, uint filter)
    {
        _printer = WindowsPrinterApi.Open(printerName);
        _change = PrinterNativeMethods.NativeMethods.FindFirstPrinterChangeNotification(_printer, filter, 0, 0);
        if (_change.IsInvalid)
        {
            var error = Marshal.GetLastWin32Error();
            Dispose();
            throw new NativeWin32Exception(error);
        }

        _event.SafeWaitHandle.Dispose();
        _event.SafeWaitHandle = _change.CreateWaitHandle();
    }

    /// <inheritdoc />
    public WaitHandle Changed => _event;

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Reset() => PrinterNativeMethods.Check(PrinterNativeMethods.NativeMethods.FindNextPrinterChangeNotification(_change, out _, 0, 0));

    /// <summary>Releases the wait handle, the notification and the printer in this order.</summary>
    public void Dispose()
    {
        _event.Dispose();
        _change.Dispose();
        _printer.Dispose();
    }
}
