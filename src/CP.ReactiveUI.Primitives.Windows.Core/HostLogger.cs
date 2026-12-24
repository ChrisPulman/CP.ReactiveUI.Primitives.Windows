// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using Microsoft.Extensions.Logging.Abstractions;

namespace CP.ReactiveUI.Primitives.Windows;

/// <summary>Forwards to the logger that the current <see cref="WindowsLogging.LoggerFactory" /> creates for a category.</summary>
/// <param name="category">The type that names the log category.</param>
/// <remarks>
/// Static fields can hold this logger before the host assigns its factory, because the target is resolved when a message is written.
/// A message that a provider cannot write is lost, because messages are also written on finalizer threads and in native callbacks.
/// </remarks>
[System.Diagnostics.DebuggerDisplay("HostLogger: {_category}")]
internal sealed class HostLogger(Type category) : ILogger
{
    /// <summary>The type that names the log category.</summary>
    private readonly Type _category = category;

    /// <summary>The logger created by the most recently seen factory.</summary>
    private Target _target;

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IDisposable BeginScope<TState>(TState state) => Resolve().BeginScope(state);

    /// <inheritdoc />
    public bool IsEnabled(LogLevel logLevel)
    {
        try
        {
            return Resolve().IsEnabled(logLevel);
        }
        catch (Exception failure) when (IsProviderFailure(failure))
        {
            return false;
        }
    }

    /// <inheritdoc />
    public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception exception, Func<TState, Exception, string> formatter)
    {
        try
        {
            Resolve().Log(logLevel, eventId, state, exception, formatter);
        }
        catch (Exception failure) when (IsProviderFailure(failure))
        {
            // The message is lost, because the caller cannot do anything about a failing provider.
        }
    }

    /// <summary>Checks whether a log provider failed, for example after the host disposed it.</summary>
    /// <param name="failure">The exception. Microsoft.Extensions.Logging collects the failures of its providers in an <see cref="AggregateException" />.</param>
    /// <returns><see langword="true" /> when a provider failed.</returns>
    private static bool IsProviderFailure(Exception failure) => failure is AggregateException or ObjectDisposedException;

    /// <summary>Creates the category logger, tolerating a host that already disposed its factory.</summary>
    /// <param name="factory">The factory supplied by the host.</param>
    /// <param name="category">The type that names the log category.</param>
    /// <returns>The logger to forward to.</returns>
    private static ILogger CreateLogger(ILoggerFactory factory, Type category)
    {
        try
        {
            return factory.CreateLogger(category.FullName);
        }
        catch (ObjectDisposedException)
        {
            return NullLogger.Instance;
        }
    }

    /// <summary>Gets the logger for the current factory.</summary>
    /// <returns>The logger to forward to.</returns>
    private ILogger Resolve()
    {
        var factory = WindowsLogging.LoggerFactory;
        var target = Volatile.Read(ref _target);
        if (target is not null && ReferenceEquals(target.Factory, factory))
        {
            return target.Logger;
        }

        target = new(factory, CreateLogger(factory, _category));
        Volatile.Write(ref _target, target);
        return target.Logger;
    }

    /// <summary>Pairs a logger with the factory that created it.</summary>
    /// <param name="Factory">The factory supplied by the host.</param>
    /// <param name="Logger">The logger created by the factory.</param>
    private sealed record Target(ILoggerFactory Factory, ILogger Logger);
}
