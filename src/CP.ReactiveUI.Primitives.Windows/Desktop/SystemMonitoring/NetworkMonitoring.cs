// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Net.NetworkInformation;
using System.Runtime.CompilerServices;

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring;
#endif

/// <summary>Captures network configuration, throughput, and optional connection tables.</summary>
public static class NetworkMonitoring
{
    /// <summary>The shared BCL address-change stream.</summary>
    private static readonly IObservable<NetworkSnapshot> AddressChanges = CreateAddressChanges(
        static handler => NetworkChange.NetworkAddressChanged += handler,
        static handler => NetworkChange.NetworkAddressChanged -= handler,
        Capture);

    /// <summary>The shared BCL availability-change stream.</summary>
    private static readonly IObservable<bool> AvailabilityChanges = CreateAvailabilityChanges(
        static handler => NetworkChange.NetworkAvailabilityChanged += handler,
        static handler => NetworkChange.NetworkAvailabilityChanged -= handler);

    /// <summary>The shared streams of the Windows network list.</summary>
    private static readonly NetworkListStreams NetworkList = new(WindowsNetworkListApi.Instance);

    /// <summary>Captures interface counters; rates require observation over time and are null.</summary>
    /// <returns>The current interface snapshot.</returns>
    public static NetworkSnapshot Capture()
    {
        using var sampler = new NetworkSampler();
        return sampler.Capture();
    }

    /// <summary>Observes interface snapshots immediately and at the requested interval.</summary>
    /// <param name="interval">A positive sampling interval.</param>
    /// <returns>A stream with independent delta state for each subscription.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="interval"/> is shorter than one millisecond or too long for a Windows timer.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static IObservable<NetworkSnapshot> Observe(TimeSpan interval) => SystemPolling.Observe(static () => new NetworkSampler(), interval);

    /// <summary>Observes address changes through a shared BCL event subscription.</summary>
    /// <returns>Fresh interface snapshots after address changes, with no initial emission or rate baseline. A change whose capture fails emits nothing.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static IObservable<NetworkSnapshot> ObserveAddressChanges() => AddressChanges;

    /// <summary>Observes network availability changes through a shared BCL event subscription.</summary>
    /// <returns>Availability notifications without an initial emission.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static IObservable<bool> ObserveAvailabilityChanges() => AvailabilityChanges;

    /// <summary>
    /// Reads whether the computer reaches the internet, and what the connection costs. Windows decides this with test requests of its own.
    /// A proxy or a policy can hide the internet from it, so use the result to choose a message and still try the request.
    /// </summary>
    /// <returns>The current connectivity.</returns>
    /// <exception cref="NativeWin32Exception">Windows cannot read the network list, for example because its service is disabled.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static NetworkConnectivity CaptureConnectivity() => WindowsNetworkListApi.Instance.ReadConnectivity();

    /// <summary>Observes whether the computer reaches the internet, and what the connection costs.</summary>
    /// <returns>
    /// A stream that starts with the current connectivity and continues after each change. The first value arrives while the subscription is
    /// created, and later values arrive on a thread that belongs to the stream. It fails when the service of the network list is disabled.
    /// </returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static IObservable<NetworkConnectivity> ObserveConnectivity() => NetworkList.ObserveConnectivity();

    /// <summary>Reads the networks that the computer is connected to. More than one is normal with a VPN or a virtual switch.</summary>
    /// <returns>The connected networks, or an empty list when there are none. A network that Windows cannot describe, for example because it was removed during the call, is left out.</returns>
    /// <exception cref="NativeWin32Exception">Windows cannot read the network list, for example because its service is disabled.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static IReadOnlyList<NetworkProfile> CaptureNetworks() => WindowsNetworkListApi.Instance.ReadNetworks();

    /// <summary>Observes the networks that the computer is connected to.</summary>
    /// <returns>
    /// A stream that starts with the current list and continues after a network was added, removed or renamed, or got another category or
    /// reach. The first list arrives while the subscription is created, and later lists arrive on a thread that belongs to the stream. A list
    /// leaves out a network that Windows cannot describe, for example because it was removed during the read.
    /// </returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static IObservable<IReadOnlyList<NetworkProfile>> ObserveNetworks() => NetworkList.ObserveNetworks();

    /// <summary>Reads TCP connections, listening endpoints, and protocol statistics on demand.</summary>
    /// <returns>A fresh snapshot of connection tables and cumulative counters.</returns>
    public static NetworkConnectionsSnapshot CaptureConnections()
    {
        var properties = IPGlobalProperties.GetIPGlobalProperties();
        var connections = properties.GetActiveTcpConnections();
        var tcp = new NetworkTcpConnection[connections.Length];
        for (var index = 0; index < connections.Length; index++)
        {
            var connection = connections[index];
            tcp[index] = new NetworkTcpConnection { LocalEndpoint = connection.LocalEndPoint.ToString(), RemoteEndpoint = connection.RemoteEndPoint.ToString(), State = connection.State, };
        }

        var tcpListeners = new List<string>();
        foreach (var endpoint in properties.GetActiveTcpListeners())
        {
            tcpListeners.Add(endpoint.ToString());
        }

        var udpListeners = new List<string>();
        foreach (var endpoint in properties.GetActiveUdpListeners())
        {
            udpListeners.Add(endpoint.ToString());
        }

        return new NetworkConnectionsSnapshot
        {
            Timestamp = TimeProvider.System.GetUtcNow(),
            TcpConnections = Array.AsReadOnly(tcp),
            TcpListeners = tcpListeners.AsReadOnly(),
            UdpListeners = udpListeners.AsReadOnly(),
            Ipv4 = CaptureStatistics(properties.GetTcpIPv4Statistics(), properties.GetUdpIPv4Statistics()),
            Ipv6 = CaptureStatistics(properties.GetTcpIPv6Statistics(), properties.GetUdpIPv6Statistics()),
        };
    }

    /// <summary>Creates an address-change stream that hooks the event once for all of its subscribers.</summary>
    /// <param name="hook">Adds an event handler.</param>
    /// <param name="unhook">Removes an event handler.</param>
    /// <param name="capture">Captures the interfaces after a change.</param>
    /// <returns>The shared stream.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static IObservable<NetworkSnapshot> CreateAddressChanges(
        Action<NetworkAddressChangedEventHandler> hook,
        Action<NetworkAddressChangedEventHandler> unhook,
        Func<NetworkSnapshot> capture) =>
        new RestartableShare<NetworkSnapshot>(ReactiveSignal.Create<NetworkSnapshot>(observer =>
        {
            NetworkAddressChangedEventHandler handler = (_, _) =>
            {
                NetworkSnapshot snapshot;
                try
                {
                    snapshot = capture();
                }
                catch (NetworkInformationException)
                {
                    // An error would end the stream for all of its subscribers. The next change captures again.
                    return;
                }
                catch (Exception error)
                {
                    observer.OnError(error);
                    return;
                }

                observer.OnNext(snapshot);
            };
            hook(handler);
            return Scope.Create((unhook, handler), static hooked => hooked.unhook(hooked.handler));
        }));

    /// <summary>Creates an availability-change stream that hooks the event once for all of its subscribers.</summary>
    /// <param name="hook">Adds an event handler.</param>
    /// <param name="unhook">Removes an event handler.</param>
    /// <returns>The shared stream.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static IObservable<bool> CreateAvailabilityChanges(
        Action<NetworkAvailabilityChangedEventHandler> hook,
        Action<NetworkAvailabilityChangedEventHandler> unhook) =>
        new RestartableShare<bool>(ReactiveSignal.Create<bool>(observer =>
        {
            NetworkAvailabilityChangedEventHandler handler = (_, change) => observer.OnNext(change.IsAvailable);
            hook(handler);
            return Scope.Create((unhook, handler), static hooked => hooked.unhook(hooked.handler));
        }));

    /// <summary>Copies cumulative protocol counters.</summary>
    /// <param name="tcp">The TCP statistics.</param>
    /// <param name="udp">The UDP statistics.</param>
    /// <returns>The typed counter snapshot.</returns>
    private static NetworkProtocolStatistics CaptureStatistics(TcpStatistics tcp, UdpStatistics udp) => new()
    {
        TcpCurrentConnections = tcp.CurrentConnections,
        TcpConnectionsInitiated = tcp.ConnectionsInitiated,
        TcpConnectionsAccepted = tcp.ConnectionsAccepted,
        TcpFailedConnectionAttempts = tcp.FailedConnectionAttempts,
        TcpErrorsReceived = tcp.ErrorsReceived,
        TcpSegmentsReceived = tcp.SegmentsReceived,
        TcpSegmentsSent = tcp.SegmentsSent,
        TcpSegmentsResent = tcp.SegmentsResent,
        UdpDatagramsReceived = udp.DatagramsReceived,
        UdpDatagramsSent = udp.DatagramsSent,
        UdpIncomingDiscarded = udp.IncomingDatagramsDiscarded,
        UdpIncomingErrors = udp.IncomingDatagramsWithErrors,
    };
}
