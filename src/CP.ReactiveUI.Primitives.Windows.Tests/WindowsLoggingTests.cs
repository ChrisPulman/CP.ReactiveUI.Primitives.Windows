// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using Microsoft.Extensions.Logging.Abstractions;

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies how the library connects to the logging of the host application.</summary>
[NotInParallel]
public sealed class WindowsLoggingTests
{
    /// <summary>Defines the logged message.</summary>
    private const string Message = "message";

    /// <summary>Defines the number of messages which a failing provider receives.</summary>
    private const int Two = 2;

    /// <summary>Restores the logger factory of the test process.</summary>
    [After(Test)]
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void RestoreLogging() => TestLogging.UseConsoleLogger();

    /// <summary>Verifies that removing the factory turns logging off.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task LoggerFactory_SetToNull_TurnsLoggingOffAsync()
    {
        WindowsLogging.LoggerFactory = null;

        await Assert.That(WindowsLogging.LoggerFactory).IsSameReferenceAs(NullLoggerFactory.Instance);
        await Assert.That(new HostLogger(typeof(WindowsLoggingTests)).IsEnabled(LogLevel.Critical)).IsFalse();
    }

    /// <summary>Verifies that a logger created before the factory writes to the factory that is current when it logs.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task HostLogger_FollowsTheCurrentFactoryAsync()
    {
        List<LoggedEntry> firstEntries = [];
        List<LoggedEntry> secondEntries = [];
        using var first = new RecordingLoggerFactory(firstEntries.Add);
        using var second = new RecordingLoggerFactory(secondEntries.Add);
        var failure = new InvalidOperationException(Message);
        WindowsLogging.LoggerFactory = null;
        var logger = new HostLogger(typeof(WindowsLoggingTests));

        logger.DesktopOpenFailed(failure);
        WindowsLogging.LoggerFactory = first;
        logger.DesktopOpenFailed(failure);
        logger.DesktopSwitched(new(1));
        WindowsLogging.LoggerFactory = second;
        using (logger.BeginScope(Message))
        {
            logger.DesktopSwitched(new(1));
        }

        await Assert.That(first.CreatedLoggers).IsEqualTo(1);
        await Assert.That(firstEntries[0].Category).IsEqualTo(typeof(WindowsLoggingTests).FullName);
        await Assert.That(firstEntries[0].Level).IsEqualTo(LogLevel.Error);
        await Assert.That(firstEntries[0].Exception).IsSameReferenceAs(failure);
        await Assert.That(firstEntries[1].Message).IsEqualTo("Switched to desktop 1");
        await Assert.That(secondEntries[0].Message).IsEqualTo(Message);
        await Assert.That(secondEntries[1].Message).IsEqualTo("Switched to desktop 1");
    }

    /// <summary>Verifies that library calls keep working after the host disposed its factory.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task HostLogger_WhenTheFactoryIsDisposed_StopsLoggingAsync()
    {
        List<LoggedEntry> entries = [];
        var factory = new RecordingLoggerFactory(entries.Add);
        factory.Dispose();
        WindowsLogging.LoggerFactory = factory;
        var logger = new HostLogger(typeof(WindowsLoggingTests));

        logger.DesktopSwitched(new(1));

        await Assert.That(logger.IsEnabled(LogLevel.Error)).IsFalse();
        await Assert.That(entries).IsEmpty();
    }

    /// <summary>Verifies that a library call goes on when a provider cannot write its message, for example after the host disposed the provider.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task HostLogger_WhenAProviderFails_DoesNotThrowAsync()
    {
        var attempts = 0;
        using var factory = new RecordingLoggerFactory(_ =>
        {
            attempts++;
            throw new AggregateException(new ObjectDisposedException(Message));
        });
        WindowsLogging.LoggerFactory = factory;
        var logger = new HostLogger(typeof(WindowsLoggingTests));

        logger.DesktopSwitched(new(1));
        logger.DesktopSwitched(new(1));

        await Assert.That(attempts).IsEqualTo(Two);
    }
}
