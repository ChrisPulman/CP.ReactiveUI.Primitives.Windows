// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace CP.ReactiveUI.Primitives.Windows.Integrations;

/// <summary>Defines the messages logged by the Integrations package.</summary>
internal static partial class IntegrationsLog
{
    /// <summary>Logs that the Citrix API is unavailable, which is expected outside a Citrix session.</summary>
    /// <param name="logger">The logger to write to.</param>
    /// <param name="exception">The load failure.</param>
    [LoggerMessage(EventId = 3000, Level = LogLevel.Warning, Message = "WFAPI.DLL couldn't be loaded, which is expected when the process does not run on Citrix")]
    internal static partial void CitrixUnavailable(this ILogger logger, Exception exception);
}
