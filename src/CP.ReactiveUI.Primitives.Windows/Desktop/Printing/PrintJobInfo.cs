// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Printing;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Printing;
#endif

/// <summary>A job in a print queue.</summary>
/// <param name="JobId">The identifier of the job in its queue.</param>
/// <param name="DocumentName">The document name, or null.</param>
/// <param name="UserName">The user who printed the job, or null.</param>
/// <param name="MachineName">The computer that created the job, or null.</param>
/// <param name="Conditions">The conditions of the job.</param>
/// <param name="StatusText">A status text of the driver, or null. When present, it replaces <paramref name="Conditions"/>.</param>
/// <param name="Position">The position in the queue, starting with 1.</param>
/// <param name="TotalPages">The number of pages, or zero when it is not known.</param>
/// <param name="PagesPrinted">The number of pages printed so far, or zero when it is not known.</param>
/// <param name="Submitted">When the job was created, or null.</param>
[DebuggerDisplay("{JobId}: {DocumentName}, {Conditions}")]
public sealed record PrintJobInfo(
    int JobId,
    string? DocumentName,
    string? UserName,
    string? MachineName,
    PrintJobConditions Conditions,
    string? StatusText,
    int Position,
    int TotalPages,
    int PagesPrinted,
    DateTimeOffset? Submitted);
