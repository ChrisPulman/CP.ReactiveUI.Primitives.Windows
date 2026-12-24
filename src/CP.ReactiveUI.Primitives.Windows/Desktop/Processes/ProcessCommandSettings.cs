// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Processes;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Processes;
#endif

/// <summary>The surroundings of a running command, which a test can replace.</summary>
/// <param name="QuietTime">
/// The time without a new line after which a run ends, although another program keeps the pipes of the ended process open. A process that
/// cannot join its job, because it ends just now, gets the same time to end.
/// </param>
/// <param name="CreateJob">Creates the job of the process.</param>
/// <param name="Clock">The clock for the quiet time.</param>
internal sealed record ProcessCommandSettings(TimeSpan QuietTime, Func<ProcessJobLimits, ProcessJob> CreateJob, TimeProvider Clock)
{
    /// <summary>The quiet time of the public members in seconds.</summary>
    private const int QuietSeconds = 5;

    /// <summary>Gets the settings of the public members.</summary>
    internal static ProcessCommandSettings Default { get; } = new(TimeSpan.FromSeconds(QuietSeconds), ProcessJob.Create, TimeProvider.System);
}
