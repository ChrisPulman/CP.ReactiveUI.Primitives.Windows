// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files;
#endif

/// <summary>Names the kind of a progress report.</summary>
public enum ShellFileOperationProgressKind
{
    /// <summary>The operation starts.</summary>
    Started = 0,

    /// <summary>The amount of completed work changed.</summary>
    Progress = 1,

    /// <summary>One item was processed.</summary>
    ItemCompleted = 2,

    /// <summary>The operation ended. The stream completes after this report.</summary>
    Completed = 3,
}
