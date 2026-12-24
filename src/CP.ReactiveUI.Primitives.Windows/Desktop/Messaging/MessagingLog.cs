// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Messaging;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Messaging;
#endif
/// <summary>Defines the messages logged by the messaging features.</summary>
internal static partial class MessagingLog
{
    /// <summary>Logs an exception that an observer threw, or an error of its stream that it did not handle.</summary>
    /// <param name="logger">The logger to write to.</param>
    /// <param name="exception">The exception or the error.</param>
    [LoggerMessage(EventId = 2300, Level = LogLevel.Error, Message = "An observer of Windows events threw an exception or did not handle an error of its stream")]
    internal static partial void ObserverFailed(this ILogger logger, Exception exception);
}
