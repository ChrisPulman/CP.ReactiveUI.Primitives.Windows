// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using CP.ReactiveUI.Primitives.Windows.Interop.Com;
using Windows.Win32.System.Com;

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring;
#endif

/// <summary>Owns the registrations for changes of the network list.</summary>
internal sealed unsafe class NetworkListWatcher : INativeEventSource<NetworkListChange>
{
    /// <summary>The registrations: connection point, callback, and registration number.</summary>
    private readonly List<(IntPtr Point, ComSink Sink, uint Cookie)> _registrations = [];

    /// <summary>The connection points of the network list manager.</summary>
    private readonly IConnectionPointContainer* _container;

    /// <summary>Initializes a new instance of the <see cref="NetworkListWatcher"/> class.</summary>
    /// <param name="container">The connection points of the network list manager, which this object releases.</param>
    /// <param name="post">Stores a change.</param>
    internal NetworkListWatcher(IConnectionPointContainer* container, Action<NetworkListChange> post)
    {
        _container = container;
        var notifications = new NetworkListNotifications(post);
        try
        {
            Advise(notifications, new(INetworkListNotifications.InterfaceId), isRequired: true);
            Advise(notifications, new(INetworkNotifications.InterfaceId), isRequired: true);
            Advise(notifications, new(INetworkCostNotifications.InterfaceId), isRequired: false);
        }
        catch
        {
            Dispose();
            throw;
        }
    }

    /// <inheritdoc />
    public void Prepare(NetworkListChange value)
    {
    }

    /// <inheritdoc />
    public void Dispose()
    {
        foreach (var (point, sink, cookie) in _registrations)
        {
            _ = ((IConnectionPoint*)point)->Unadvise(cookie);
            _ = ((IConnectionPoint*)point)->Release();
            sink.Dispose();
        }

        _ = _container->Release();
    }

    /// <summary>Registers one callback interface.</summary>
    /// <param name="notifications">The callback object.</param>
    /// <param name="interfaceId">The callback interface.</param>
    /// <param name="isRequired">Whether a missing connection point is a failure. Windows 7 has none for the cost.</param>
    private void Advise(NetworkListNotifications notifications, Guid interfaceId, bool isRequired)
    {
        IConnectionPoint* point = null;
        var status = _container->FindConnectionPoint(&interfaceId, &point);
        if (status.Failed && !isRequired)
        {
            return;
        }

        NativeError.ThrowIfFailed(status);
        var sink = new ComSink(notifications, interfaceId);
        uint cookie = 0;
        status = point->Advise((IUnknown*)sink.Pointer, &cookie);
        if (status.Failed)
        {
            sink.Dispose();
            _ = point->Release();
        }

        NativeError.ThrowIfFailed(status);
        _registrations.Add(((IntPtr)point, sink, cookie));
    }
}
