// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring;
#endif

/// <summary>Owns a change subscription. Its release waits for a running callback, so never dispose it inside the callback.</summary>
internal sealed class ServiceNotificationHandle : SafeHandleZeroOrMinusOneIsInvalid
{
    /// <summary>Initializes a new instance of the <see cref="ServiceNotificationHandle"/> class.</summary>
    public ServiceNotificationHandle()
        : base(true)
    {
    }

    /// <summary>Ends the subscription.</summary>
    /// <returns><see langword="true"/>, because Windows reports no error.</returns>
    protected override bool ReleaseHandle()
    {
        ServiceNativeMethods.NativeMethods.UnsubscribeServiceChangeNotifications(handle);
        return true;
    }
}
