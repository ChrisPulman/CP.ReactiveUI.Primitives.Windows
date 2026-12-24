// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace CP.ReactiveUI.Primitives.Windows.Reactive.Example.ConsoleDemo;

/// <summary>Represents a timestamped dashboard event.</summary>
internal sealed class DiagnosticLogEntry
{
    /// <summary>Gets or sets the timestamp.</summary>
    public DateTimeOffset Timestamp { get; set; }

    /// <summary>Gets or sets the severity.</summary>
    public string Level { get; set; }

    /// <summary>Gets or sets the message.</summary>
    public string Message { get; set; }
}
