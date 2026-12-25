// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Printing;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Printing;
#endif

/// <summary>A command for one print job.</summary>
public enum PrintJobCommand
{
    /// <summary>No command. It is not accepted.</summary>
    None = 0,

    /// <summary>Pauses the job.</summary>
    Pause = 1,

    /// <summary>Continues a paused job.</summary>
    Resume = 2,

    /// <summary>Prints the job again from the start. Windows accepts this only for a job that was printing.</summary>
    Restart = 3,

    /// <summary>Removes the job from the queue.</summary>
    Delete = 4,
}
