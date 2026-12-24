// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring;
#endif

/// <summary>
/// Reads and controls the Wi-Fi adapters. Since Windows 11 version 24H2, network names and scans need the permission of the user to use
/// the location (Settings, Privacy and security, Location, "Let desktop apps access your location").
/// </summary>
public static class WirelessMonitoring
{
    /// <summary>The process-wide Wi-Fi functions.</summary>
    private static readonly WirelessClient Client = new(WindowsWirelessApi.Instance);

    /// <summary>Reads the Wi-Fi adapters and their connections.</summary>
    /// <returns>The adapters, or an empty list when the computer has none or the Wi-Fi service does not run.</returns>
    /// <exception cref="NativeWin32Exception">Windows cannot read the adapters.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static IReadOnlyList<WirelessInterface> Capture() => Client.Capture();

    /// <summary>Observes the Wi-Fi adapters and their connections immediately and at the requested interval.</summary>
    /// <param name="interval">The time between two readings.</param>
    /// <returns>A stream on the thread pool with independent readings for each subscription.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="interval"/> is not a valid period of a Windows timer.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static IObservable<IReadOnlyList<WirelessInterface>> Observe(TimeSpan interval) =>
        SystemPolling.Observe(static () => new DelegateSampler<IReadOnlyList<WirelessInterface>>(Capture), interval);

    /// <summary>Observes scans, connections, adapters, and profiles.</summary>
    /// <returns>
    /// A shared stream without an initial value, on a thread that belongs to the stream. It fails with a <see cref="NotSupportedException"/> when the
    /// Wi-Fi service does not run.
    /// </returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static IObservable<WirelessChange> ObserveChanges() => Client.Changes;

    /// <summary>Reads the networks that the last scan found.</summary>
    /// <param name="interfaceId">The adapter.</param>
    /// <returns>The networks.</returns>
    /// <exception cref="NotSupportedException">The Wi-Fi service does not run.</exception>
    /// <exception cref="NativeWin32Exception">
    /// The adapter does not exist, its radio is off, or the user does not allow applications to use the location (error 5, access denied).
    /// </exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static IReadOnlyList<WirelessNetwork> GetNetworks(Guid interfaceId) => Client.GetNetworks(interfaceId);

    /// <summary>Reads the names of the saved profiles in the order of their use.</summary>
    /// <param name="interfaceId">The adapter.</param>
    /// <returns>The profile names.</returns>
    /// <exception cref="NotSupportedException">The Wi-Fi service does not run.</exception>
    /// <exception cref="NativeWin32Exception">The adapter does not exist.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static IReadOnlyList<string> GetProfiles(Guid interfaceId) => Client.GetProfiles(interfaceId);

    /// <summary>Starts a scan and returns immediately. <see cref="ObserveChanges"/> reports the end, usually within four seconds.</summary>
    /// <param name="interfaceId">The adapter.</param>
    /// <exception cref="NotSupportedException">The Wi-Fi service does not run.</exception>
    /// <exception cref="NativeWin32Exception">
    /// The adapter does not exist, its radio is off, or the user does not allow applications to use the location (error 5, access denied).
    /// </exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void Scan(Guid interfaceId) => Client.Scan(interfaceId);

    /// <summary>Starts to connect with a saved profile and returns immediately. <see cref="ObserveChanges"/> reports the result.</summary>
    /// <param name="interfaceId">The adapter.</param>
    /// <param name="profileName">The name of the saved profile.</param>
    /// <exception cref="ArgumentException"><paramref name="profileName"/> is empty.</exception>
    /// <exception cref="NotSupportedException">The Wi-Fi service does not run.</exception>
    /// <exception cref="NativeWin32Exception">
    /// The adapter or the profile does not exist, or the caller may not use the profile (error 5, access denied).
    /// </exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void Connect(Guid interfaceId, string profileName) => Client.Connect(interfaceId, profileName);

    /// <summary>Disconnects an adapter from its network and returns immediately. <see cref="ObserveChanges"/> reports the end.</summary>
    /// <param name="interfaceId">The adapter.</param>
    /// <exception cref="NotSupportedException">The Wi-Fi service does not run.</exception>
    /// <exception cref="NativeWin32Exception">The adapter does not exist, or the caller may not disconnect it (error 5, access denied).</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void Disconnect(Guid interfaceId) => Client.Disconnect(interfaceId);
}
