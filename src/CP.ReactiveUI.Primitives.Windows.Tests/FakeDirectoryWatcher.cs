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

/// <summary>A watcher whose events come from the test.</summary>
/// <param name="sink">Receives the events.</param>
/// <param name="start">Runs when the watcher starts, or null.</param>
internal sealed class FakeDirectoryWatcher(IDirectoryWatcherSink sink, Action<IDirectoryWatcherSink>? start) : IDirectoryWatcher
{
    /// <summary>Gets the receiver of the events.</summary>
    internal IDirectoryWatcherSink Sink { get; } = sink;

    /// <summary>Gets a value indicating whether the watcher was started.</summary>
    internal bool IsStarted { get; private set; }

    /// <summary>Gets a value indicating whether the watcher was released.</summary>
    internal bool IsDisposed { get; private set; }

    /// <inheritdoc />
    public void Dispose() => IsDisposed = true;

    /// <inheritdoc />
    public void Start()
    {
        IsStarted = true;
        start?.Invoke(Sink);
    }
}
