// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring;
#endif

/// <summary>Reads and watches a service through the service control manager.</summary>
internal sealed class ServiceStatusSource : IServiceStatusSource
{
    /// <summary>The code of ERROR_SERVICE_SPECIFIC_ERROR, which means that the service defines its error.</summary>
    private const uint ErrorServiceSpecific = 1066;

    /// <summary>The control flag SERVICE_ACCEPT_STOP.</summary>
    private const uint AcceptStop = 1;

    /// <summary>The control flag SERVICE_ACCEPT_PAUSE_CONTINUE.</summary>
    private const uint AcceptPauseContinue = 2;

    /// <summary>The service key name.</summary>
    private readonly string _serviceName;

    /// <summary>The open service.</summary>
    private readonly ServiceControlHandle _service;

    /// <summary>Subscribes to the changes.</summary>
    private readonly ServiceStatusSubscribe _subscribe;

    /// <summary>The active subscription, or null before the start.</summary>
    private ServiceNotificationHandle? _subscription;

#if NETFRAMEWORK
    /// <summary>
    /// Keeps the callback, and with it the whole subscription, until the notifications end. Windows has only a pointer to it, and the caller
    /// can drop the subscription. The field cannot be readonly, because its release changes it.
    /// </summary>
    private GCHandle _callback;
#else
    /// <summary>The receiver of the callback. The field cannot be readonly, because its disposal changes it.</summary>
    private GCHandle<Action<uint>> _context;
#endif

    /// <summary>Initializes a new instance of the <see cref="ServiceStatusSource"/> class.</summary>
    /// <param name="serviceName">The service key name.</param>
    /// <param name="service">The open service, which this instance owns.</param>
    /// <param name="subscribe">Subscribes to the changes.</param>
    private ServiceStatusSource(string serviceName, ServiceControlHandle service, ServiceStatusSubscribe subscribe)
    {
        _serviceName = serviceName;
        _service = service;
        _subscribe = subscribe;
    }

#if NETFRAMEWORK
    /// <summary>The native callback SC_NOTIFICATION_CALLBACK.</summary>
    /// <param name="notify">The SERVICE_NOTIFY mask.</param>
    /// <param name="context">The unused context.</param>
    [UnmanagedFunctionPointer(CallingConvention.Winapi)]
    private delegate void ChangeCallback(uint notify, nint context);
#endif

    /// <inheritdoc />
    public unsafe ServiceStatus Query()
    {
        ServiceStatusProcess native;
        ServiceNativeMethods.Check(
            ServiceNativeMethods.NativeMethods.QueryServiceStatusEx(_service, ServiceNativeMethods.StatusProcessInfo, &native, (uint)sizeof(ServiceStatusProcess), out _));
        return Create(_serviceName, native);
    }

    /// <inheritdoc />
    /// <exception cref="NativeWin32Exception">Windows refused the subscription.</exception>
    public void Start(Action<uint> changed)
    {
#if NETFRAMEWORK
        ChangeCallback receiver = (notify, _) => changed(notify);
        _callback = GCHandle.Alloc(receiver);
        var callback = Marshal.GetFunctionPointerForDelegate(receiver);
        const nint Context = 0;
        var error = _subscribe(_service, ServiceNativeMethods.StatusChangeEvent, callback, Context, out _subscription);
#else
        _context = new(changed);
        var error = _subscribe(
            _service,
            ServiceNativeMethods.StatusChangeEvent,
            GetCallback(),
            GCHandle<Action<uint>>.ToIntPtr(_context),
            out _subscription);
#endif
        if (error != 0)
        {
            throw new NativeWin32Exception(error);
        }
    }

    /// <summary>Ends the notifications, which waits for a running callback, and then releases what the callback uses.</summary>
    public void Dispose()
    {
        _subscription?.Dispose();
#if NETFRAMEWORK
        if (_callback.IsAllocated)
        {
            _callback.Free();
        }

#else
        _context.Dispose();
#endif
        _service.Dispose();
    }

    /// <summary>Opens a service for reading its status.</summary>
    /// <param name="serviceName">The service key name.</param>
    /// <returns>The open source.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static ServiceStatusSource Open(string serviceName) =>
        Open(serviceName, ServiceNativeMethods.ServiceQueryStatus, ServiceNativeMethods.NativeMethods.SubscribeServiceChangeNotifications);

    /// <summary>Opens a service. Tests open it without the needed right, so that the later calls fail.</summary>
    /// <param name="serviceName">The service key name.</param>
    /// <param name="access">The access rights.</param>
    /// <param name="subscribe">Subscribes to the changes.</param>
    /// <returns>The open source.</returns>
    /// <exception cref="NativeWin32Exception">Windows cannot open the service.</exception>
    internal static ServiceStatusSource Open(string serviceName, uint access, ServiceStatusSubscribe subscribe)
    {
        using var manager = ServiceNativeMethods.NativeMethods.OpenSCManager(null, null, ServiceNativeMethods.ManagerConnect);
        ServiceNativeMethods.Check(!manager.IsInvalid);
        var service = ServiceNativeMethods.NativeMethods.OpenService(manager, serviceName, access);
        ServiceNativeMethods.Check(!service.IsInvalid);
        return new(serviceName, service, subscribe);
    }

    /// <summary>Converts a native status.</summary>
    /// <param name="serviceName">The service key name.</param>
    /// <param name="native">The native status.</param>
    /// <returns>The status.</returns>
    internal static ServiceStatus Create(string serviceName, in ServiceStatusProcess native)
    {
        var isSpecific = native.Win32ExitCode == ErrorServiceSpecific;
        return new(
            serviceName,
            native.CurrentState <= (uint)ServiceState.Paused ? (ServiceState)native.CurrentState : ServiceState.Unknown,
            native.ProcessId == 0 ? null : native.ProcessId,
            (native.ControlsAccepted & AcceptStop) != 0,
            (native.ControlsAccepted & AcceptPauseContinue) != 0,
            isSpecific ? native.ServiceSpecificExitCode : native.Win32ExitCode,
            isSpecific);
    }

#if !NETFRAMEWORK
    /// <summary>Gets the native callback.</summary>
    /// <returns>The function pointer.</returns>
    private static unsafe nint GetCallback()
    {
        delegate* unmanaged<uint, nint, void> callback = &OnChanged;
        return (nint)callback;
    }

    /// <summary>Passes a notification to its receiver.</summary>
    /// <param name="notify">The SERVICE_NOTIFY mask.</param>
    /// <param name="context">The handle of the receiver.</param>
    [UnmanagedCallersOnly]
    private static void OnChanged(uint notify, nint context) => GCHandle<Action<uint>>.FromIntPtr(context).Target(notify);
#endif
}
