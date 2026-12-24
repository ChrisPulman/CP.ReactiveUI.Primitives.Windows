// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using System.Globalization;

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring;
#endif

/// <summary>Selects events of one log.</summary>
/// <param name="LogName">The Admin or Operational channel, for example <c>Application</c>.</param>
/// <param name="Query">The XPath expression, or a structured XML query. <c>*</c> selects every event.</param>
/// <remarks>
/// Windows supports a part of XPath 1.0, and an expression can have about 20 terms. A longer one needs a structured XML query. Such
/// a query names its own logs, and Windows then ignores <paramref name="LogName"/>.
/// </remarks>
[DebuggerDisplay("{LogName}: {Query}")]
public sealed record EventLogFilter(string LogName, string Query)
{
    /// <summary>Initializes a new instance of the <see cref="EventLogFilter"/> class that selects every event of a log.</summary>
    /// <param name="logName">The Admin or Operational channel, for example <c>Application</c>.</param>
    public EventLogFilter(string logName)
        : this(logName, "*")
    {
    }

    /// <summary>Gets a value indicating whether to load the message text. Formatting needs the message file of the provider and takes longer.</summary>
    public bool IncludesMessages { get; init; } = true;

    /// <summary>Creates a filter for a severity and everything that is more severe.</summary>
    /// <param name="logName">The channel name.</param>
    /// <param name="leastSevere">The least severe level to include.</param>
    /// <returns>The filter. From <see cref="EventLogSeverity.Information"/> on it also selects events without a level.</returns>
    /// <exception cref="ArgumentException">The channel name is null, empty or white space.</exception>
    /// <exception cref="ArgumentOutOfRangeException">The level is <see cref="EventLogSeverity.None"/> or not defined.</exception>
    public static EventLogFilter ForSeverity(string logName, EventLogSeverity leastSevere)
    {
        Throw.IfNullOrWhiteSpace(logName, nameof(logName));
        if (leastSevere is < EventLogSeverity.Critical or > EventLogSeverity.Verbose)
        {
            throw new ArgumentOutOfRangeException(nameof(leastSevere));
        }

        var level = ((int)leastSevere).ToString(CultureInfo.InvariantCulture);
        return new(logName, leastSevere < EventLogSeverity.Information ? $"*[System[Level >= 1 and Level <= {level}]]" : $"*[System[Level <= {level}]]");
    }

    /// <summary>Creates a filter for the events of one provider.</summary>
    /// <param name="logName">The channel name.</param>
    /// <param name="providerName">The provider or event source name.</param>
    /// <returns>The filter.</returns>
    /// <exception cref="ArgumentException">A name is null, empty or white space, or the provider name contains a double quote.</exception>
    public static EventLogFilter ForProvider(string logName, string providerName)
    {
        Throw.IfNullOrWhiteSpace(logName, nameof(logName));
        Throw.IfNullOrWhiteSpace(providerName, nameof(providerName));
        return providerName.IndexOf('"') < 0
            ? new(logName, $"*[System[Provider[@Name=\"{providerName}\"]]]")
            : throw new ArgumentException("A provider name cannot contain a double quote.", nameof(providerName));
    }
}
