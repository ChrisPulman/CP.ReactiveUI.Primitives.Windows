// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.ComponentModel;
using CP.ReactiveUI.Primitives.Windows.Desktop.Printing;
using CP.ReactiveUI.Primitives.Windows.Desktop.Security;
using CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring;
using ReactiveUI.Primitives;
using static CP.ReactiveUI.Primitives.Windows.Tests.NativeAot.AotAssert;

namespace CP.ReactiveUI.Primitives.Windows.Tests.NativeAot;

/// <summary>Checks the features for credentials, sessions, printers, services, event logs and Security Center.</summary>
internal static class SystemSecurityAotChecks
{
    /// <summary>The Windows error of an account that has no credential store.</summary>
    private const int NoSuchLogonSession = 1312;

    /// <summary>The service that runs on every computer.</summary>
    private const string EventLogService = "EventLog";

    /// <summary>Gets the checks. Each one uses a real operation and throws when it does not work.</summary>
    internal static IReadOnlyList<AotCheck> All { get; } =
    [
        new("Service status", static () => Expect(nameof(ServiceState.Running), $"{ServiceMonitoring.GetStatus(EventLogService)?.State}")),
        new("Service status stream", static () => Expect(nameof(ServiceState.Running), $"{ReadFirst(ServiceMonitoring.ObserveStatus(EventLogService)).State}")),
        new("Event log", static () => $"{Positive((ulong)EventLogMonitoring.Read(new("System"), 1).Count)} event"),
        new("Event log stream", SubscribeToEvents),
        new("Credentials", RoundTripCredential),
        new("Sessions", ReadSessions),
        new("Session stream", static () => Expect($"{SessionMonitoring.CurrentSessionId}", $"{ReadFirst(SessionMonitoring.ObserveCurrentSession()).SessionId}")),
        new("Printers", ReadPrinters),
        new("Security Center", static () => $"available: {ReadFirst(SecurityCenter.Observe()).IsAvailable}"),
    ];

    /// <summary>Waits for the first value of a stream, and ends the subscription.</summary>
    /// <typeparam name="T">The value type.</typeparam>
    /// <param name="stream">The stream.</param>
    /// <returns>The value.</returns>
    private static T ReadFirst<T>(IObservable<T> stream)
    {
        using var received = new ManualResetEventSlim();
        T[] values = [];
        Exception failure = null;
        using (stream.Subscribe(
            value =>
            {
                values = [value];
                received.Set();
            },
            error =>
            {
                failure = error;
                received.Set();
            }))
        {
            Wait(received, typeof(T).Name);
        }

        return failure is null ? values[0] : throw failure;
    }

    /// <summary>Starts and ends the delivery of new events.</summary>
    /// <returns>The result.</returns>
    private static string SubscribeToEvents()
    {
        Exception failure = null;
        EventLogMonitoring.Observe(new("System")).Subscribe(static _ => { }, error => failure = error).Dispose();
        return failure is null ? "subscribed" : throw failure;
    }

    /// <summary>Stores, reads and deletes a credential with a unique name.</summary>
    /// <returns>The result.</returns>
    private static string RoundTripCredential()
    {
        const string Secret = "secret";
        var target = $"CP.ReactiveUI.Primitives.Windows.Tests.NativeAot/{Guid.NewGuid():N}";
        try
        {
            CredentialStore.Write(new(target, "user", Secret));
            return Expect(Secret, CredentialStore.Read(target)?.GetPassword()).Length > 0 ? "stored and read" : string.Empty;
        }
        catch (Win32Exception exception) when (exception.NativeErrorCode == NoSuchLogonSession)
        {
            return "the account has no credential store";
        }
        finally
        {
            DeleteCredential(target);
        }
    }

    /// <summary>Deletes a credential, also when the account has no store.</summary>
    /// <param name="target">The unique name.</param>
    private static void DeleteCredential(string target)
    {
        try
        {
            _ = CredentialStore.Delete(target);
        }
        catch (Win32Exception exception) when (exception.NativeErrorCode == NoSuchLogonSession)
        {
            // Nothing was stored.
        }
    }

    /// <summary>Lists the sessions, which contain the session of this process.</summary>
    /// <returns>The result.</returns>
    /// <exception cref="InvalidOperationException">The session of this process is missing.</exception>
    private static string ReadSessions()
    {
        var current = SessionMonitoring.GetCurrentSession() ?? throw new InvalidOperationException("The session of this process is missing.");
        return $"{Positive((ulong)SessionMonitoring.GetSessions().Count)} sessions, this one: {current.State}";
    }

    /// <summary>Lists the printers and watches the print server. A computer without a running spooler is accepted.</summary>
    /// <returns>The result.</returns>
    private static string ReadPrinters()
    {
        try
        {
            return $"{PrinterMonitoring.GetPrinters().Count} printers, {ReadFirst(PrinterMonitoring.ObservePrinters()).Count} observed";
        }
        catch (Win32Exception exception)
        {
            return $"the spooler does not answer: {exception.Message}";
        }
    }
}
