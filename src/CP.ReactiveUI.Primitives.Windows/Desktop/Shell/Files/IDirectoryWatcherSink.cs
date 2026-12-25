// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files;
#endif

/// <summary>Receives the changes of a watched folder. The calls come from the thread that reads them, so they must return quickly.</summary>
internal interface IDirectoryWatcherSink
{
    /// <summary>Reports a new, changed or deleted file or folder.</summary>
    /// <param name="kind">What happened.</param>
    /// <param name="name">The path below the watched folder.</param>
    void OnChanged(FileSystemChangeKind kind, string? name);

    /// <summary>Reports a renamed file or folder. Windows can lose one of the two names.</summary>
    /// <param name="previousName">The path below the watched folder before the change, or null or an empty text.</param>
    /// <param name="name">The path below the watched folder, or null or an empty text.</param>
    void OnRenamed(string? previousName, string? name);

    /// <summary>Reports that changes were lost, because too many arrived at once. The watcher continues.</summary>
    void OnOverflow();

    /// <summary>Reports that the watcher ended.</summary>
    /// <param name="error">The reason.</param>
    void OnFailed(Exception error);
}
