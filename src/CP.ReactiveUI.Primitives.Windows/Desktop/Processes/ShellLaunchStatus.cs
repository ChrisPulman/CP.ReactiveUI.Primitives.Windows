// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Processes;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Processes;
#endif

/// <summary>Names the outcome of a launch.</summary>
public enum ShellLaunchStatus
{
    /// <summary>The target was opened, or Windows asks the user which application opens a file of an unknown type.</summary>
    Started = 0,

    /// <summary>The user cancelled, for example in the elevation prompt.</summary>
    Cancelled = 1,

    /// <summary>The file or folder does not exist, or no file can have the name.</summary>
    NotFound = 2,

    /// <summary>No application is registered for the file type or address.</summary>
    NoAssociation = 3,

    /// <summary>Access to the target was denied.</summary>
    AccessDenied = 4,

    /// <summary>Another error occurred. See <see cref="ShellLaunchResult.ErrorCode"/>.</summary>
    Failed = 5,
}
