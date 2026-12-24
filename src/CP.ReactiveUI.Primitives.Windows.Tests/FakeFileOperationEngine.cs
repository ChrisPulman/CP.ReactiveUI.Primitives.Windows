// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
#if REACTIVE_TEST_SHIM
using CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files;
#else
using CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files;
#endif

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>A file operation that changes no files.</summary>
/// <param name="run">Runs the operation.</param>
internal sealed class FakeFileOperationEngine(Func<IFileOperationMonitor?, ShellFileOperationResult> run) : IShellFileOperationEngine
{
    /// <summary>Gets the operations that were started.</summary>
    internal List<ShellFileOperationRequest> Requests { get; } = [];

    /// <summary>Gets the apartment of the last operation.</summary>
    internal ApartmentState Apartment { get; private set; }

    /// <inheritdoc />
    public ShellFileOperationResult Run(ShellFileOperationRequest request, IFileOperationMonitor? monitor)
    {
        Requests.Add(request);
        Apartment = Thread.CurrentThread.GetApartmentState();
        return run(monitor);
    }
}
