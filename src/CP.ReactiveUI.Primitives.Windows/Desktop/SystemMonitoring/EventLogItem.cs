// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring;
#endif

/// <summary>A copy of one event. It holds no native resources.</summary>
[DebuggerDisplay("{ProviderName} {EventId}: {Severity}")]
public sealed class EventLogItem
{
    /// <summary>Gets the event identifier that the provider defined.</summary>
    public int EventId { get; internal init; }

    /// <summary>Gets the record number in the log, or null when it is not known.</summary>
    public long? RecordId { get; internal init; }

    /// <summary>Gets the severity.</summary>
    public EventLogSeverity Severity { get; internal init; }

    /// <summary>Gets the provider or event source name.</summary>
    public string? ProviderName { get; internal init; }

    /// <summary>Gets the log name.</summary>
    public string? LogName { get; internal init; }

    /// <summary>Gets the computer name.</summary>
    public string? MachineName { get; internal init; }

    /// <summary>Gets the time at which the event was raised.</summary>
    public DateTimeOffset? TimeCreated { get; internal init; }

    /// <summary>Gets the process that raised the event, or null when it is not known.</summary>
    public int? ProcessId { get; internal init; }

    /// <summary>Gets the thread that raised the event, or null when it is not known.</summary>
    public int? ThreadId { get; internal init; }

    /// <summary>Gets the security identifier of the user, for example <c>S-1-5-18</c>, or null.</summary>
    public string? UserSid { get; internal init; }

    /// <summary>Gets the message text, or null when it was not requested or this computer has no text for the event.</summary>
    public string? Message { get; internal init; }

    /// <summary>Gets the values that the provider attached to the event.</summary>
    public IReadOnlyList<object?> Properties { get; internal init; } = [];

    /// <summary>Gets the position of this event. Store it, and pass it to <see cref="EventLogMonitoring.ObserveAfter(EventLogFilter, string?)"/> later.</summary>
    public string Bookmark { get; internal init; } = string.Empty;
}
