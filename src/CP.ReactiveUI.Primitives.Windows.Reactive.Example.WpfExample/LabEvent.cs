// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;

namespace CP.ReactiveUI.Primitives.Windows.Reactive.Example.WpfExample;

/// <summary>One timestamped item displayed by the reactive event console.</summary>
[System.Diagnostics.DebuggerDisplay("{Source,nq}: {Message,nq}")]
public sealed class LabEvent
{
    /// <summary>Initializes a new instance of the <see cref="LabEvent"/> class.</summary>
    /// <param name="source">Short event source.</param>
    /// <param name="message">Human-readable event details.</param>
    public LabEvent(string source, string message)
    {
        Timestamp = TimeProvider.System.GetLocalNow();
        Source = source;
        Message = message;
    }

    /// <summary>Gets the event timestamp.</summary>
    public DateTimeOffset Timestamp { get; }

    /// <summary>Gets the timestamp formatted for the dashboard.</summary>
    public string Time => Timestamp.ToString("HH:mm:ss.fff", CultureInfo.InvariantCulture);

    /// <summary>Gets the event source.</summary>
    public string Source { get; }

    /// <summary>Gets the event details.</summary>
    public string Message { get; }
}
