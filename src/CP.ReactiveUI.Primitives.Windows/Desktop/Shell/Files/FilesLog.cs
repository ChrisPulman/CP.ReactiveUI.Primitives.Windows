// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files;
#endif

/// <summary>Defines the messages logged by the features for files and folders.</summary>
internal static partial class FilesLog
{
    /// <summary>Logs why a folder can no longer be watched, because the stream reports only that it happened.</summary>
    /// <param name="logger">The logger to write to.</param>
    /// <param name="exception">The reason.</param>
    /// <param name="directory">The folder.</param>
    [LoggerMessage(EventId = 3100, Level = LogLevel.Warning, Message = "The folder {Directory} can no longer be watched. The monitor tries again")]
    internal static partial void FolderUnavailable(this ILogger logger, Exception exception, string directory);
}
