// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Processes;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Processes;
#endif

/// <summary>Describes what happened in a job.</summary>
public enum ProcessJobEventKind
{
    /// <summary>No event.</summary>
    None = 0,

    /// <summary>A process was not started or added because the job has <see cref="ProcessJobLimits.ActiveProcessCount"/> processes.</summary>
    ActiveProcessLimitReached = 3,

    /// <summary>The last process ended.</summary>
    AllProcessesExited = 4,

    /// <summary>A process started or was added.</summary>
    ProcessStarted = 6,

    /// <summary>A process ended.</summary>
    ProcessExited = 7,

    /// <summary>A process ended with an exit code that means an unhandled exception or a similar failure.</summary>
    ProcessFailed = 8,

    /// <summary>A process reached <see cref="ProcessJobLimits.ProcessMemoryBytes"/>.</summary>
    ProcessMemoryLimitReached = 9,

    /// <summary>A process made the job reach <see cref="ProcessJobLimits.JobMemoryBytes"/>.</summary>
    JobMemoryLimitReached = 10,
}
