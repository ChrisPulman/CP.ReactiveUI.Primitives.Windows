// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Records the log entries of the library until it is disposed.</summary>
internal sealed class RecordedLog : IDisposable
{
    /// <summary>The event id for an exception of an observer of Windows events.</summary>
    private const int ObserverFailedEventId = 2300;

    /// <summary>Synchronizes the entries, because the library also logs on other threads.</summary>
    private readonly Lock _gate = new();

    /// <summary>The logged entries.</summary>
    private readonly List<LoggedEntry> _entries = [];

    /// <summary>The logger factory that records the entries.</summary>
    private readonly RecordingLoggerFactory _factory;

    /// <summary>Initializes a new instance of the <see cref="RecordedLog"/> class and connects it to the library.</summary>
    internal RecordedLog()
    {
        _factory = new(Add);
        WindowsLogging.LoggerFactory = _factory;
    }

    /// <summary>Gets a copy of the logged entries.</summary>
    internal List<LoggedEntry> Entries
    {
        get
        {
            lock (_gate)
            {
                return [.. _entries];
            }
        }
    }

    /// <summary>Gets the logged exceptions of observers.</summary>
    internal List<Exception> ObserverFailures => Entries
        .FindAll(static entry => entry is { EventId: ObserverFailedEventId, Level: LogLevel.Error })
        .ConvertAll(static entry => entry.Exception);

    /// <inheritdoc />
    public void Dispose()
    {
        TestLogging.UseConsoleLogger();
        _factory.Dispose();
    }

    /// <summary>Records an entry.</summary>
    /// <param name="entry">The entry.</param>
    private void Add(LoggedEntry entry)
    {
        lock (_gate)
        {
            _entries.Add(entry);
        }
    }
}
