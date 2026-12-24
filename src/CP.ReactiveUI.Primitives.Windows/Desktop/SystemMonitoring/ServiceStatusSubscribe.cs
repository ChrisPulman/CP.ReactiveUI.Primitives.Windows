// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring;
#endif

/// <summary>Subscribes to the change notifications of a service, as the Windows function SubscribeServiceChangeNotifications does.</summary>
/// <param name="service">The open service.</param>
/// <param name="eventType">The SC_EVENT_TYPE value.</param>
/// <param name="callback">The native callback.</param>
/// <param name="context">The value that the callback receives.</param>
/// <param name="subscription">Receives the subscription.</param>
/// <returns>The Windows error, or zero.</returns>
internal delegate int ServiceStatusSubscribe(
    ServiceControlHandle service,
    int eventType,
    nint callback,
    nint context,
    out ServiceNotificationHandle subscription);
