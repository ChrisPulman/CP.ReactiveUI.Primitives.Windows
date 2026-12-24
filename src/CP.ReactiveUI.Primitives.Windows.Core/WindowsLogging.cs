// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using Microsoft.Extensions.Logging.Abstractions;

namespace CP.ReactiveUI.Primitives.Windows;

/// <summary>Connects the diagnostics written by the library to the logging of the host application.</summary>
public static class WindowsLogging
{
    /// <summary>Stores the logger factory supplied by the host.</summary>
    private static ILoggerFactory _loggerFactory = NullLoggerFactory.Instance;

    /// <summary>
    /// Gets or sets the factory that creates the library loggers. Nothing is logged until a factory is assigned, and
    /// assigning <see langword="null" /> turns logging off again.
    /// </summary>
    public static ILoggerFactory LoggerFactory
    {
        get => Volatile.Read(ref _loggerFactory);
        set => Volatile.Write(ref _loggerFactory, value ?? NullLoggerFactory.Instance);
    }
}
