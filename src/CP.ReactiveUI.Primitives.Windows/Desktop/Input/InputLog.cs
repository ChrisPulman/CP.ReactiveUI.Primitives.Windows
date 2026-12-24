// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Input;
#endif
/// <summary>Defines the messages logged by the input features.</summary>
internal static partial class InputLog
{
    /// <summary>Logs a failure to remove raw input registrations.</summary>
    /// <param name="logger">The logger to write to.</param>
    /// <param name="exception">The native failure.</param>
    [LoggerMessage(EventId = 2200, Level = LogLevel.Warning, Message = "The raw input registrations could not be released")]
    internal static partial void RawInputReleaseFailed(this ILogger logger, Exception exception);

    /// <summary>Logs a raw input record that cannot be read.</summary>
    /// <param name="logger">The logger to write to.</param>
    /// <param name="exception">The native error.</param>
    [LoggerMessage(EventId = 2202, Level = LogLevel.Warning, Message = "Windows did not return a raw input record, and the event is skipped")]
    internal static partial void RawInputReadFailed(this ILogger logger, Exception exception);
}
