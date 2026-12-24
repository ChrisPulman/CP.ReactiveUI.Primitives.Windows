// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Clipboard;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Clipboard;
#endif

/// <summary>Defines the messages logged by the clipboard features.</summary>
internal static partial class ClipboardLog
{
    /// <summary>Logs a clipboard update that is not published because the clipboard is in use.</summary>
    /// <param name="logger">The logger to write to.</param>
    /// <param name="exception">The reason why the clipboard could not be opened.</param>
    [LoggerMessage(EventId = 2200, Level = LogLevel.Warning, Message = "A clipboard update is skipped because the clipboard is in use")]
    internal static partial void ClipboardUpdateSkipped(this ILogger logger, Exception exception);
}
