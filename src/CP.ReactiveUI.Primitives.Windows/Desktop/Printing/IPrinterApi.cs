// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Printing;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Printing;
#endif

/// <summary>Provides the functions of the print spooler.</summary>
internal interface IPrinterApi
{
    /// <summary>Lists the printers of the user.</summary>
    /// <returns>The printers.</returns>
    IReadOnlyList<PrinterInfo> GetPrinters();

    /// <summary>Gets the default printer of the user.</summary>
    /// <returns>The printer name, or null.</returns>
    string? GetDefaultPrinter();

    /// <summary>Changes the default printer of the user.</summary>
    /// <param name="printerName">The printer name.</param>
    /// <returns>The Windows error, or zero.</returns>
    int SetDefaultPrinter(string printerName);

    /// <summary>Reads the state and the jobs of a printer.</summary>
    /// <param name="printerName">The printer name.</param>
    /// <returns>The state of the queue.</returns>
    PrintQueueSnapshot GetQueue(string printerName);

    /// <summary>Sends a command to a print job.</summary>
    /// <param name="printerName">The printer name.</param>
    /// <param name="jobId">The job.</param>
    /// <param name="command">The JOB_CONTROL value.</param>
    /// <returns>The Windows error, or zero.</returns>
    int ControlJob(string printerName, uint jobId, uint command);

    /// <summary>Watches a printer or the local print server.</summary>
    /// <param name="printerName">The printer name, or null for the local print server.</param>
    /// <param name="filter">The PRINTER_CHANGE values.</param>
    /// <param name="changed">Called once after the registration, and after each change.</param>
    /// <param name="failed">Called when the spooler ends the registration.</param>
    /// <returns>The registration.</returns>
    IDisposable Watch(string? printerName, uint filter, Action changed, Action<Exception> failed);
}
