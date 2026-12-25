// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files;
#endif

/// <summary>Receives the reports of a running file operation and can cancel it.</summary>
internal interface IFileOperationMonitor
{
    /// <summary>Gets a value indicating whether the operation must stop.</summary>
    bool IsCancelled { get; }

    /// <summary>Receives a report. An exception must not leave this method, because native code calls it.</summary>
    /// <param name="progress">The report.</param>
    void Report(ShellFileOperationProgress progress);
}
