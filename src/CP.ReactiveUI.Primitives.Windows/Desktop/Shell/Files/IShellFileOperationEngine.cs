// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files;
#endif

/// <summary>Runs file operations.</summary>
internal interface IShellFileOperationEngine
{
    /// <summary>Runs an operation and waits for its end. Call it on a single-threaded apartment thread that initialized COM.</summary>
    /// <param name="request">The actions and rules.</param>
    /// <param name="monitor">Receives the reports while the operation runs, or null when nobody observes it.</param>
    /// <returns>The outcome.</returns>
    /// <exception cref="NativeWin32Exception">The operation cannot start, for example because a file is missing. Nothing was changed.</exception>
    ShellFileOperationResult Run(ShellFileOperationRequest request, IFileOperationMonitor? monitor);
}
