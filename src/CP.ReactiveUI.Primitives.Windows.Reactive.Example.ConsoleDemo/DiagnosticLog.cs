// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Reactive.Linq;
using System.Reactive.Subjects;

namespace CP.ReactiveUI.Primitives.Windows.Reactive.Example.ConsoleDemo;

/// <summary>Provides a bounded, observable, in-memory event log.</summary>
internal sealed class DiagnosticLog : IDisposable
{
    /// <summary>The number of events kept in memory.</summary>
    private const int Capacity = 200;

    /// <summary>Guards the history.</summary>
    private readonly Lock _syncRoot = new();

    /// <summary>The retained events, oldest first.</summary>
    private readonly Queue<DiagnosticLogEntry> _history = new();

    /// <summary>Publishes events to live subscribers.</summary>
    private readonly ISubject<DiagnosticLogEntry> _entries = Subject.Synchronize(new Subject<DiagnosticLogEntry>());

    /// <summary>Non-zero once the log has been disposed.</summary>
    private int _disposed;

    /// <summary>Gets the live event stream.</summary>
    public IObservable<DiagnosticLogEntry> Entries => _entries.AsObservable();

    /// <inheritdoc />
    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0)
        {
            return;
        }

        _entries.OnCompleted();
        (_entries as IDisposable)?.Dispose();
    }

    /// <summary>Adds an informational event.</summary>
    /// <param name="message">The message.</param>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    internal void Info(string message) => Write("INFO", message);

    /// <summary>Adds a warning event.</summary>
    /// <param name="message">The message.</param>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    internal void Warning(string message) => Write("WARN", message);

    /// <summary>Adds an error event.</summary>
    /// <param name="message">The message.</param>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    internal void Error(string message) => Write("ERROR", message);

    /// <summary>Returns the newest log entries.</summary>
    /// <param name="count">The maximum number of entries.</param>
    /// <returns>A stable snapshot ordered from oldest to newest.</returns>
    internal IReadOnlyList<DiagnosticLogEntry> Snapshot(int count)
    {
        lock (_syncRoot)
        {
            var retained = _history.ToArray();
            var newest = new DiagnosticLogEntry[Math.Min(retained.Length, Math.Max(1, count))];
            Array.Copy(retained, retained.Length - newest.Length, newest, 0, newest.Length);
            return newest;
        }
    }

    /// <summary>Records an event and publishes it to subscribers.</summary>
    /// <param name="level">The severity.</param>
    /// <param name="message">The message.</param>
    private void Write(string level, string message)
    {
        if (Volatile.Read(ref _disposed) != 0)
        {
            return;
        }

        var entry = new DiagnosticLogEntry { Timestamp = TimeProvider.System.GetLocalNow(), Level = level, Message = message };
        lock (_syncRoot)
        {
            _history.Enqueue(entry);
            while (_history.Count > Capacity)
            {
                _ = _history.Dequeue();
            }
        }

        _entries.OnNext(entry);
    }
}
