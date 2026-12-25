// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring;
#endif

/// <summary>Runs read-only WQL queries against local Windows management providers.</summary>
public static class WindowsManagement
{
    /// <summary>The namespace that holds the Win32 provider classes.</summary>
    internal const string CimNamespace = @"root\cimv2";

    /// <summary>The default completion timeout in seconds.</summary>
    private const int DefaultTimeoutSeconds = 10;

    /// <summary>The longest accepted completion timeout in minutes.</summary>
    private const int MaximumTimeoutMinutes = 5;

    /// <summary>Opens a namespace of this computer.</summary>
    private static readonly Func<string, IWmiConnection> OpenNamespace = WmiConnection.Open;

    /// <summary>Runs a query with a ten second completion timeout.</summary>
    /// <param name="namespacePath">A local WMI root namespace.</param>
    /// <param name="wql">The read-only SELECT query.</param>
    /// <returns>The detached rows and provider availability.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static WmiQueryResult Query(string namespacePath, string wql) =>
        Query(namespacePath, wql, TimeSpan.FromSeconds(DefaultTimeoutSeconds));

    /// <summary>Runs a query and cancels its enumeration when its completion timeout expires.</summary>
    /// <param name="namespacePath">A local WMI namespace, such as root\\cimv2.</param>
    /// <param name="wql">The SELECT query. Methods and provider writes are not invoked.</param>
    /// <param name="timeout">A positive completion timeout of at most five minutes.</param>
    /// <returns>The rows and availability. WMI connection establishment uses the provider's own connection timeout.</returns>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when <c>timeout &lt;= TimeSpan.Zero || timeout &gt; TimeSpan.FromMinutes(MaximumTimeoutMinutes)</c>.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static WmiQueryResult Query(string namespacePath, string wql, TimeSpan timeout) =>
        Query(namespacePath, wql, timeout, OpenNamespace);

    /// <summary>Observes provider events such as process, service, or device lifecycle changes using an event WQL query.</summary>
    /// <param name="namespacePath">The local provider namespace.</param>
    /// <param name="wql">An event SELECT query, including WITHIN when required by its event class.</param>
    /// <returns>
    /// A cold observable that owns its event registration and emits detached event rows on a dedicated thread.
    /// It fails with <see cref="WindowsManagementException"/> or <see cref="UnauthorizedAccessException"/> when the provider rejects or ends the query.
    /// </returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static IObservable<WmiRow> ObserveChanges(string namespacePath, string wql) =>
        ObserveChanges(namespacePath, wql, OpenNamespace);

    /// <summary>Runs a query through a supplied connection.</summary>
    /// <param name="namespacePath">The local provider namespace.</param>
    /// <param name="wql">The SELECT query.</param>
    /// <param name="timeout">A positive completion timeout of at most five minutes.</param>
    /// <param name="connect">Opens the namespace.</param>
    /// <returns>The rows and availability.</returns>
    /// <exception cref="ArgumentOutOfRangeException">The timeout is not positive or is longer than five minutes.</exception>
    internal static WmiQueryResult Query(string namespacePath, string wql, TimeSpan timeout, Func<string, IWmiConnection> connect)
    {
        Throw.IfNullOrWhiteSpace(namespacePath);
        Throw.IfNullOrWhiteSpace(wql);
        if (timeout <= TimeSpan.Zero || timeout > TimeSpan.FromMinutes(MaximumTimeoutMinutes))
        {
            throw new ArgumentOutOfRangeException(nameof(timeout));
        }

        ValidateNamespace(namespacePath);
        return ComApartment.Run(() => WmiQueryOperation.Execute(() => connect(namespacePath), wql, timeout));
    }

    /// <summary>Observes provider events through a supplied connection.</summary>
    /// <param name="namespacePath">The local provider namespace.</param>
    /// <param name="wql">The event SELECT query.</param>
    /// <param name="connect">Opens the namespace.</param>
    /// <returns>The cold event stream.</returns>
    internal static IObservable<WmiRow> ObserveChanges(string namespacePath, string wql, Func<string, IWmiConnection> connect)
    {
        Throw.IfNullOrWhiteSpace(namespacePath);
        Throw.IfNullOrWhiteSpace(wql);
        ValidateNamespace(namespacePath);
        return ReactiveSignal.CreateSafe<WmiRow>(observer =>
        {
            var subscription = new WmiEventSubscription(() => connect(namespacePath), wql, observer);
            subscription.Start();
            return subscription;
        });
    }

    /// <summary>Rejects remote namespaces so the convenience surface cannot connect to another machine.</summary>
    /// <param name="namespacePath">The requested namespace.</param>
    /// <exception cref="ArgumentException">Thrown when <paramref name="namespacePath"/> is neither <c>root</c> nor a namespace below it.</exception>
    private static void ValidateNamespace(string namespacePath)
    {
        if (!namespacePath.Equals("root", StringComparison.OrdinalIgnoreCase)
            && !namespacePath.Replace('/', '\\').StartsWith("root\\", StringComparison.OrdinalIgnoreCase))
        {
            throw new ArgumentException("A local root namespace is required.", nameof(namespacePath));
        }
    }
}
