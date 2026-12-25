// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring;
#endif

/// <summary>Opens readers and watchers of an event log.</summary>
internal interface IEventLogSource
{
    /// <summary>Opens a reader for existing events.</summary>
    /// <param name="filter">The events to select.</param>
    /// <param name="bookmark">The position after which the reader starts, or null for the first event.</param>
    /// <param name="newestFirst">Whether the newest event comes first.</param>
    /// <returns>The reader.</returns>
    IEventLogItemReader OpenReader(EventLogFilter filter, string? bookmark, bool newestFirst);

    /// <summary>Opens a watcher for new events.</summary>
    /// <param name="filter">The events to select.</param>
    /// <param name="bookmark">The position after which the watcher starts, or null.</param>
    /// <param name="readsExisting">Whether the watcher starts with the oldest event. Only valid without a bookmark.</param>
    /// <param name="next">Receives each event. Calls do not overlap.</param>
    /// <param name="failed">Receives the error that ends the watcher.</param>
    /// <returns>The watcher, which does not run yet.</returns>
    IEventLogItemWatcher OpenWatcher(EventLogFilter filter, string? bookmark, bool readsExisting, Action<EventLogItem> next, Action<Exception> failed);
}
