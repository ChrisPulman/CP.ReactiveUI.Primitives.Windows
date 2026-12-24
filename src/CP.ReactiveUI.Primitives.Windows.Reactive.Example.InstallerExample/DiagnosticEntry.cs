// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System;
using System.Diagnostics;

namespace CPDeploymentStudio.Reactive.Example;

/// <summary>Represents one item in the structured diagnostic log.</summary>
[DebuggerDisplay("{Severity}: {Message,nq}")]
public sealed class DiagnosticEntry
{
    /// <summary>Initializes a new instance of the <see cref="DiagnosticEntry"/> class.</summary>
    /// <param name="timestamp">When the entry was recorded.</param>
    /// <param name="severity">Diagnostic severity.</param>
    /// <param name="source">Source component.</param>
    /// <param name="message">Diagnostic message.</param>
    public DiagnosticEntry(DateTimeOffset timestamp, DiagnosticSeverity severity, string source, string message) =>
        (Timestamp, Severity, Source, Message) = (timestamp, severity, source, message);

    /// <summary>Gets the timestamp.</summary>
    public DateTimeOffset Timestamp { get; }

    /// <summary>Gets the diagnostic severity.</summary>
    public DiagnosticSeverity Severity { get; }

    /// <summary>Gets the source component.</summary>
    public string Source { get; }

    /// <summary>Gets the message.</summary>
    public string Message { get; }
}
