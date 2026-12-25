// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using Windows.Win32.NetworkManagement.WiFi;

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring;
#endif

/// <summary>Owns one connection to the Wi-Fi service that delivers notifications.</summary>
internal sealed unsafe class WirelessWatcher : INativeEventSource<WirelessChange>
{
    /// <summary>Stores a change.</summary>
    private readonly Action<WirelessChange> _post;

    /// <summary>The connection to the Wi-Fi service.</summary>
    private readonly WirelessClientHandle _client;

    /// <summary>The context of the callback.</summary>
    private GCHandle _context;

    /// <summary>Initializes a new instance of the <see cref="WirelessWatcher"/> class.</summary>
    /// <param name="api">The Wi-Fi functions.</param>
    /// <param name="post">Stores a change.</param>
    internal WirelessWatcher(IWirelessApi api, Action<WirelessChange> post)
    {
        _post = post;
        _client = WirelessClientHandle.Open(api);
        _context = GCHandle.Alloc(this);
        var error = _client.Use(client => api.Register(client, GCHandle.ToIntPtr(_context)));
        if (error != 0)
        {
            Dispose();
        }

        WirelessError.Check(error);
    }

    /// <inheritdoc />
    public void Prepare(WirelessChange value)
    {
    }

    /// <inheritdoc />
    public void Dispose()
    {
        // This waits for a running callback, which still needs the context.
        _client.Dispose();
        _context.Free();
    }

    /// <summary>Copies a notification for the watcher that registered. Unknown notifications are ignored.</summary>
    /// <param name="context">The handle of the watcher.</param>
    /// <param name="data">The notification, which is only valid during the call.</param>
    internal static void Report(IntPtr context, L2_NOTIFICATION_DATA* data)
    {
        if (data->NotificationSource == WLAN_NOTIFICATION_SOURCES.WLAN_NOTIFICATION_SOURCE_ACM && WirelessConverter.ToChange(data) is { } change)
        {
            ((WirelessWatcher)GCHandle.FromIntPtr(context).Target!)._post(change);
        }
    }
}
