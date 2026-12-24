// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Software;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Software;
#endif

/// <summary>Defines the messages logged while the installed software is read.</summary>
internal static partial class SoftwareLog
{
    /// <summary>Logs a registry key that cannot be read.</summary>
    /// <param name="logger">The logger to write to.</param>
    /// <param name="exception">The registry failure.</param>
    /// <param name="name">The registry key name.</param>
    [LoggerMessage(EventId = 2005, Level = LogLevel.Warning, Message = "The installed software in registry key {Name} couldn't be read")]
    internal static partial void RegistryKeySkipped(this ILogger logger, Exception exception, string name);
}
