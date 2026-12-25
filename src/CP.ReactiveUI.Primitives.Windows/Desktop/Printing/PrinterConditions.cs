// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Printing;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Printing;
#endif

/// <summary>The conditions that a printer reports.</summary>
[Flags]
public enum PrinterConditions
{
    /// <summary>The printer is ready. It reports no condition.</summary>
    None = 0,

    /// <summary>The printer is paused.</summary>
    Paused = 1 << 0,

    /// <summary>The printer reports an error.</summary>
    Error = 1 << 1,

    /// <summary>The printer is being removed.</summary>
    PendingDeletion = 1 << 2,

    /// <summary>Paper is jammed.</summary>
    PaperJam = 1 << 3,

    /// <summary>The printer has no paper.</summary>
    PaperOut = 1 << 4,

    /// <summary>The printer waits for manually fed paper.</summary>
    ManualFeed = 1 << 5,

    /// <summary>The printer has a paper problem.</summary>
    PaperProblem = 1 << 6,

    /// <summary>The printer is offline.</summary>
    Offline = 1 << 7,

    /// <summary>The printer exchanges data.</summary>
    IoActive = 1 << 8,

    /// <summary>The printer is busy.</summary>
    Busy = 1 << 9,

    /// <summary>The printer prints.</summary>
    Printing = 1 << 10,

    /// <summary>The output bin is full.</summary>
    OutputBinFull = 1 << 11,

    /// <summary>The printer is not available.</summary>
    NotAvailable = 1 << 12,

    /// <summary>The printer waits.</summary>
    Waiting = 1 << 13,

    /// <summary>The printer processes a job.</summary>
    Processing = 1 << 14,

    /// <summary>The printer initializes.</summary>
    Initializing = 1 << 15,

    /// <summary>The printer warms up.</summary>
    WarmingUp = 1 << 16,

    /// <summary>The toner is low.</summary>
    TonerLow = 1 << 17,

    /// <summary>The printer has no toner.</summary>
    NoToner = 1 << 18,

    /// <summary>The printer cannot print the current page.</summary>
    PagePunt = 1 << 19,

    /// <summary>The printer needs attention.</summary>
    UserIntervention = 1 << 20,

    /// <summary>The printer has no free memory.</summary>
    OutOfMemory = 1 << 21,

    /// <summary>A door of the printer is open.</summary>
    DoorOpen = 1 << 22,

    /// <summary>The state of the print server is not known.</summary>
    ServerUnknown = 1 << 23,

    /// <summary>The printer saves power.</summary>
    PowerSave = 1 << 24,

    /// <summary>The print server is offline.</summary>
    ServerOffline = 1 << 25,

    /// <summary>The printer driver needs an update.</summary>
    DriverUpdateNeeded = 1 << 26,
}
