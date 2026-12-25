// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files;
#endif

/// <summary>Watches a folder with a <see cref="FileSystemWatcher"/>, which calls <c>ReadDirectoryChangesW</c>.</summary>
internal sealed class DirectoryWatcher : IDirectoryWatcher
{
    /// <summary>The full path of the folder.</summary>
    private readonly string _directory;

    /// <summary>Receives the changes.</summary>
    private readonly IDirectoryWatcherSink _sink;

    /// <summary>The .NET watcher. It has no filter, because .NET Framework supports only one and because its rule for renamed files differs.</summary>
    private readonly FileSystemWatcher _watcher;

    /// <summary>Initializes a new instance of the <see cref="DirectoryWatcher"/> class.</summary>
    /// <param name="options">The folder and the kinds of changes.</param>
    /// <param name="sink">Receives the changes on thread pool threads.</param>
    internal DirectoryWatcher(FileSystemMonitorOptions options, IDirectoryWatcherSink sink)
    {
        _directory = options.Directory;
        _sink = sink;
        _watcher = CreateWatcher(options);
        _watcher.Created += (_, change) => sink.OnChanged(FileSystemChangeKind.Created, change.Name);
        _watcher.Changed += (_, change) => sink.OnChanged(FileSystemChangeKind.Changed, change.Name);
        _watcher.Deleted += (_, change) => sink.OnChanged(FileSystemChangeKind.Deleted, change.Name);
        _watcher.Renamed += (_, change) => sink.OnRenamed(change.OldName, change.Name);
        _watcher.Error += OnError;
    }

    /// <inheritdoc />
    /// <exception cref="DirectoryNotFoundException">The folder does not exist.</exception>
    public void Start()
    {
        if (!Directory.Exists(_directory))
        {
            throw new DirectoryNotFoundException($"The folder '{_directory}' does not exist.");
        }

        _watcher.Path = _directory;
        _watcher.EnableRaisingEvents = true;
    }

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Dispose() => _watcher.Dispose();

    /// <summary>Creates a .NET watcher that does not watch yet.</summary>
    /// <param name="options">The kinds of changes and the size of the buffer.</param>
    /// <returns>The .NET watcher.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static FileSystemWatcher CreateWatcher(FileSystemMonitorOptions options) =>
        new() { IncludeSubdirectories = options.IncludesSubdirectories, InternalBufferSize = options.BufferSize, NotifyFilter = options.NotifyFilters };

    /// <summary>Tells an overflow, after which the .NET watcher continues, from every other failure, which ends it.</summary>
    /// <param name="sender">The .NET watcher.</param>
    /// <param name="failure">The failure.</param>
    internal void OnError(object? sender, ErrorEventArgs failure)
    {
        var error = failure.GetException();
        if (error is InternalBufferOverflowException)
        {
            _sink.OnOverflow();
            return;
        }

        _sink.OnFailed(error);
    }
}
