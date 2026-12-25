// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Printing;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Printing;
#endif

/// <summary>The conditions of a print job.</summary>
[Flags]
public enum PrintJobConditions
{
    /// <summary>No condition is reported. The job waits.</summary>
    None = 0,

    /// <summary>The job is paused.</summary>
    Paused = 1 << 0,

    /// <summary>The job has an error.</summary>
    Error = 1 << 1,

    /// <summary>The job is being removed.</summary>
    Deleting = 1 << 2,

    /// <summary>The application still writes the job.</summary>
    Spooling = 1 << 3,

    /// <summary>The job prints.</summary>
    Printing = 1 << 4,

    /// <summary>The printer is offline.</summary>
    Offline = 1 << 5,

    /// <summary>The printer has no paper.</summary>
    PaperOut = 1 << 6,

    /// <summary>The job has printed.</summary>
    Printed = 1 << 7,

    /// <summary>The job was removed.</summary>
    Deleted = 1 << 8,

    /// <summary>The driver cannot print the job.</summary>
    Blocked = 1 << 9,

    /// <summary>The printer needs attention.</summary>
    UserIntervention = 1 << 10,

    /// <summary>The job was restarted.</summary>
    Restarted = 1 << 11,

    /// <summary>The job was sent to the printer.</summary>
    Complete = 1 << 12,

    /// <summary>The job stays in the queue after printing.</summary>
    Retained = 1 << 13,

    /// <summary>The job is rendered on this computer.</summary>
    RenderingLocally = 1 << 14,
}
