// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using System.Diagnostics.Eventing.Reader;

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring;
#endif

/// <summary>Uses the event log types of .NET.</summary>
internal sealed class EventLogSource : IEventLogSource
{
    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IEventLogItemReader OpenReader(EventLogFilter filter, string? bookmark, bool newestFirst) =>
        new Reader(new(CreateQuery(filter, newestFirst), EventLogBookmark.Create(bookmark)), filter.IncludesMessages);

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IEventLogItemWatcher OpenWatcher(EventLogFilter filter, string? bookmark, bool readsExisting, Action<EventLogItem> next, Action<Exception> failed) =>
        new Watcher(new(CreateQuery(filter, false), EventLogBookmark.Create(bookmark), readsExisting), filter.IncludesMessages, next, failed);

    /// <summary>Copies an event and releases it.</summary>
    /// <param name="record">The event.</param>
    /// <param name="includesMessage">Whether to load the message text.</param>
    /// <returns>The copy.</returns>
    internal static EventLogItem Take(EventRecord record, bool includesMessage)
    {
        using (record)
        {
            var values = new object?[record.Properties.Count];
            for (var index = 0; index < values.Length; index++)
            {
                values[index] = record.Properties[index].Value;
            }

            return new()
            {
                EventId = record.Id,
                RecordId = record.RecordId,
                Severity = record.Level is { } level and <= (byte)EventLogSeverity.Verbose ? (EventLogSeverity)level : EventLogSeverity.None,
                ProviderName = record.ProviderName,
                LogName = record.LogName,
                MachineName = record.MachineName,
                TimeCreated = record.TimeCreated,
                ProcessId = record.ProcessId,
                ThreadId = record.ThreadId,
                UserSid = record.UserId?.Value,
                Message = includesMessage ? Format(record) : null,
                Properties = values,
                Bookmark = EventLogBookmark.GetText(record.Bookmark),
            };
        }
    }

    /// <summary>Forwards one result of the watcher. An exception that left this method would end the process.</summary>
    /// <param name="record">The event, or null when the watcher failed.</param>
    /// <param name="error">The error of the watcher, or null.</param>
    /// <param name="includesMessages">Whether to load the message text.</param>
    /// <param name="next">Receives the event.</param>
    /// <param name="failed">Receives the error.</param>
    internal static void Forward(EventRecord? record, Exception? error, bool includesMessages, Action<EventLogItem> next, Action<Exception> failed)
    {
        if (record is null)
        {
            failed(error!);
            return;
        }

        EventLogItem item;
        try
        {
            item = Take(record, includesMessages);
        }
        catch (Exception exception)
        {
            failed(exception);
            return;
        }

        next(item);
    }

    /// <summary>Creates the query of a filter.</summary>
    /// <param name="filter">The events to select.</param>
    /// <param name="newestFirst">Whether the newest event comes first.</param>
    /// <returns>The query.</returns>
    private static EventLogQuery CreateQuery(EventLogFilter filter, bool newestFirst) =>
        new(filter.LogName, PathType.LogName, filter.Query) { ReverseDirection = newestFirst };

    /// <summary>Formats the message.</summary>
    /// <param name="record">The event.</param>
    /// <returns>The text, or null when the message file of the provider is missing or cannot be read.</returns>
    private static string? Format(EventRecord record)
    {
        try
        {
            return record.FormatDescription();
        }
        catch (Exception exception) when (exception is EventLogException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    /// <summary>Reads existing events.</summary>
    /// <param name="reader">The reader of .NET, which this instance owns.</param>
    /// <param name="includesMessages">Whether to load the message text.</param>
    private sealed class Reader(EventLogReader reader, bool includesMessages) : IEventLogItemReader
    {
        /// <inheritdoc />
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Dispose() => reader.Dispose();

        /// <inheritdoc />
        public EventLogItem? Read() => reader.ReadEvent() is { } record ? Take(record, includesMessages) : null;
    }

    /// <summary>Delivers new events.</summary>
    private sealed class Watcher : IEventLogItemWatcher
    {
        /// <summary>The watcher of .NET.</summary>
        private readonly EventLogWatcher _watcher;

        /// <summary>Initializes a new instance of the <see cref="Watcher"/> class.</summary>
        /// <param name="watcher">The watcher of .NET, which this instance owns.</param>
        /// <param name="includesMessages">Whether to load the message text.</param>
        /// <param name="next">Receives each event.</param>
        /// <param name="failed">Receives the error.</param>
        internal Watcher(EventLogWatcher watcher, bool includesMessages, Action<EventLogItem> next, Action<Exception> failed)
        {
            _watcher = watcher;
            _watcher.EventRecordWritten += (_, args) => Forward(args.EventRecord, args.EventException, includesMessages, next, failed);
        }

        /// <inheritdoc />
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Dispose() => _watcher.Dispose();

        /// <inheritdoc />
        public void Start() => _watcher.Enabled = true;
    }
}
