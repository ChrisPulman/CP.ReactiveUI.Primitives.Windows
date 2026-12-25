// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Printing;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Printing;
#endif

/// <summary>The state of a print queue at one moment.</summary>
[DebuggerDisplay("{PrinterName}: {Conditions}, {Jobs.Count} jobs")]
public sealed class PrintQueueSnapshot
{
    /// <summary>Initializes a new instance of the <see cref="PrintQueueSnapshot"/> class.</summary>
    /// <param name="printerName">The printer name.</param>
    /// <param name="conditions">The conditions of the printer.</param>
    /// <param name="worksOffline">Whether the user selected offline work.</param>
    /// <param name="jobs">The jobs in queue order.</param>
    internal PrintQueueSnapshot(string printerName, PrinterConditions conditions, bool worksOffline, IReadOnlyList<PrintJobInfo> jobs)
    {
        PrinterName = printerName;
        Conditions = conditions;
        WorksOffline = worksOffline;
        Jobs = jobs;
    }

    /// <summary>Gets the printer name.</summary>
    public string PrinterName { get; }

    /// <summary>Gets the conditions that the printer reports.</summary>
    public PrinterConditions Conditions { get; }

    /// <summary>Gets a value indicating whether the user selected "Use Printer Offline". Windows often shows a printer that is switched off only here.</summary>
    public bool WorksOffline { get; }

    /// <summary>Gets the jobs in queue order.</summary>
    public IReadOnlyList<PrintJobInfo> Jobs { get; }
}
