// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring;
#endif

/// <summary>Defines the messages logged while the system is monitored.</summary>
internal static partial class MonitoringLog
{
    /// <summary>Logs a connected network that is left out of the list.</summary>
    /// <param name="logger">The logger to write to.</param>
    /// <param name="network">The identifier of the network.</param>
    /// <param name="status">The native status.</param>
    [LoggerMessage(EventId = 3300, Level = LogLevel.Debug, Message = "Network {Network} was left out, because Windows returned 0x{Status:X8} for its values")]
    internal static partial void NetworkSkipped(this ILogger logger, Guid network, int status);
}
