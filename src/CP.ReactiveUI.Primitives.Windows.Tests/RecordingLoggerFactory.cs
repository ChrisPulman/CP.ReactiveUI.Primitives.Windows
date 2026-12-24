// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Creates loggers that pass every entry to one callback.</summary>
/// <param name="write">Receives the logged entries.</param>
internal sealed class RecordingLoggerFactory(Action<LoggedEntry> write) : ILoggerFactory
{
    /// <summary>Gets the number of loggers created by the factory.</summary>
    internal int CreatedLoggers { get; private set; }

    /// <summary>Gets the exception that the loggers throw when they are asked for their level, or <see langword="null" /> for none.</summary>
    internal Exception LevelFailure { get; init; }

    /// <summary>Gets a value indicating whether the factory was disposed.</summary>
    internal bool IsDisposed { get; private set; }

    /// <inheritdoc />
    /// <exception cref="NotSupportedException">Providers are never added to this factory.</exception>
    public void AddProvider(ILoggerProvider provider) => throw new NotSupportedException();

    /// <inheritdoc />
    /// <exception cref="ObjectDisposedException">The factory was disposed.</exception>
    public ILogger CreateLogger(string categoryName)
    {
        Throw.IfDisposed(IsDisposed, this);
        CreatedLoggers++;
        return new RecordingLogger(categoryName, write, LevelFailure);
    }

    /// <inheritdoc />
    public void Dispose() => IsDisposed = true;

    /// <summary>Passes every entry of one category to the callback.</summary>
    /// <param name="category">The log category.</param>
    /// <param name="write">Receives the logged entries.</param>
    /// <param name="levelFailure">The exception for the level, or <see langword="null" /> for none.</param>
    private sealed class RecordingLogger(string category, Action<LoggedEntry> write, Exception levelFailure) : ILogger
    {
        /// <inheritdoc />
        public IDisposable BeginScope<TState>(TState state)
        {
            write(new(category, LogLevel.None, 0, state.ToString(), null));
            return null;
        }

        /// <inheritdoc />
        public bool IsEnabled(LogLevel logLevel) => levelFailure is null ? logLevel != LogLevel.None : throw levelFailure;

        /// <inheritdoc />
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception exception, Func<TState, Exception, string> formatter) =>
            write(new(category, logLevel, eventId.Id, formatter(state, exception), exception));
    }
}
