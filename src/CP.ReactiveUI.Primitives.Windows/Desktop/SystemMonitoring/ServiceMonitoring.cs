// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;

#nullable enable
#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring;
#endif

/// <summary>Captures and observes services without modifying their configuration or state.</summary>
public static class ServiceMonitoring
{
    /// <summary>The code of ERROR_SERVICE_DOES_NOT_EXIST.</summary>
    private const int ErrorServiceDoesNotExist = 1060;

    /// <summary>The notification SERVICE_NOTIFY_DELETE_PENDING.</summary>
    private const uint DeletePending = 0x200;

    /// <summary>Opens a service of this computer.</summary>
    private static readonly ServiceStatusSourceFactory OpenService = ServiceStatusSource.Open;

    /// <summary>Captures the local service inventory with a bounded provider query.</summary>
    /// <returns>The typed inventory and provider availability.</returns>
    public static ServiceSnapshot Capture() =>
        new(WindowsManagement.Query(@"root\cimv2", "SELECT * FROM Win32_Service"));

    /// <summary>Reads the status of one service. This is much faster than <see cref="Capture"/>.</summary>
    /// <param name="serviceName">The service key name, not the display name.</param>
    /// <returns>The status, or null when the service is not installed.</returns>
    /// <exception cref="ArgumentException">The name is null, empty or white space.</exception>
    /// <exception cref="NativeWin32Exception">Windows refused the access or could not read the status.</exception>
    /// <remarks>
    /// A standard user can read most services. A service that does not allow it gives the Windows error 5. The call needs no window
    /// and no message loop, and works in services and in console applications.
    /// </remarks>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ServiceStatus? GetStatus(string serviceName) => GetStatus(serviceName, OpenService);

    /// <summary>Observes local services with a sampler owned by each subscription.</summary>
    /// <param name="interval">The positive polling interval.</param>
    /// <returns>The cold service observable.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="interval"/> is shorter than one millisecond or too long for a Windows timer.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static IObservable<ServiceSnapshot> Observe(TimeSpan interval) =>
        SystemPolling.Observe(static () => new ServiceSampler(), interval);

    /// <summary>Observes the status of one service without polling. The stream starts with the current status.</summary>
    /// <param name="serviceName">The service key name, not the display name.</param>
    /// <returns>
    /// A cold stream. It completes when the service is deleted, and ends with a <see cref="NativeWin32Exception"/> when Windows
    /// refuses the access. The Windows error is 1060 when the service is not installed.
    /// </returns>
    /// <exception cref="ArgumentException">The name is null, empty or white space.</exception>
    /// <remarks>
    /// <para>
    /// All values arrive on a thread pool thread, also the first one, which comes shortly after the subscription. A state that lasts
    /// only a moment, for example <see cref="ServiceState.StartPending"/>, can be missed. Equal values are delivered once.
    /// </para>
    /// <para>
    /// Windows 8 or Windows Server 2012 is needed. On an earlier version the stream ends with a
    /// <see cref="PlatformNotSupportedException"/>; use <see cref="Observe(TimeSpan)"/> there. The stream needs no window and no message
    /// loop, and works in services and in console applications.
    /// </para>
    /// </remarks>
    public static IObservable<ServiceStatus> ObserveStatus(string serviceName)
    {
        Throw.IfNullOrWhiteSpace(serviceName, nameof(serviceName));
        return ReactiveSignal.Create<ServiceStatus>(observer => Watch(serviceName, OpenService, observer));
    }

    /// <summary>Reads the status of one service from a source.</summary>
    /// <param name="serviceName">The service key name.</param>
    /// <param name="open">Opens the source.</param>
    /// <returns>The status, or null when the service is not installed.</returns>
    internal static ServiceStatus? GetStatus(string serviceName, ServiceStatusSourceFactory open)
    {
        Throw.IfNullOrWhiteSpace(serviceName, nameof(serviceName));
        try
        {
            using var source = open(serviceName);
            return source.Query();
        }
        catch (NativeWin32Exception exception) when (exception.NativeErrorCode == ErrorServiceDoesNotExist)
        {
            return null;
        }
    }

    /// <summary>Watches one service for one observer.</summary>
    /// <param name="serviceName">The service key name.</param>
    /// <param name="open">Opens the source.</param>
    /// <param name="observer">The observer that receives the status.</param>
    /// <returns>The subscription.</returns>
    internal static IDisposable Watch(string serviceName, ServiceStatusSourceFactory open, IObserver<ServiceStatus> observer)
    {
        IServiceStatusSource source;
        try
        {
            source = open(serviceName);
        }
        catch (NativeWin32Exception exception)
        {
            GuardedDelivery.Error(observer, exception);
            return EmptyDisposable.Instance;
        }

        var isDeleted = false;
        SnapshotSubscription<ServiceStatus> subscription = new(
            observer,
            (out ServiceStatus status) =>
            {
                var exists = !Volatile.Read(ref isDeleted);
                status = exists ? source.Query() : null!;
                return exists;
            },
            EqualityComparer<ServiceStatus>.Default);
        var error = Start(source, notify =>
        {
            if ((notify & DeletePending) != 0)
            {
                // An open handle keeps Windows from removing the service, so the stream ends and closes it.
                Volatile.Write(ref isDeleted, true);
            }

            subscription.Signal();
        });

        // A notification can already end the stream on another thread. The source must not be released while it still starts.
        subscription.Attach(source);
        if (error is null)
        {
            subscription.Signal();
        }
        else
        {
            subscription.Fail(error);
        }

        return subscription;
    }

    /// <summary>Starts the notifications of a source.</summary>
    /// <param name="source">The source.</param>
    /// <param name="changed">Receives the notifications.</param>
    /// <returns>The error for the observer, or null.</returns>
    private static Exception? Start(IServiceStatusSource source, Action<uint> changed)
    {
        try
        {
            source.Start(changed);
            return null;
        }
        catch (NativeWin32Exception exception)
        {
            return exception;
        }
        catch (EntryPointNotFoundException exception)
        {
            return new PlatformNotSupportedException("Notifications about a service need Windows 8 or Windows Server 2012.", exception);
        }
    }
}
