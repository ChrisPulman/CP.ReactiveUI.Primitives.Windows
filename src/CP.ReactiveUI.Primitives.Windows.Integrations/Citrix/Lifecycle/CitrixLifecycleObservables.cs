// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;

namespace CP.ReactiveUI.Primitives.Windows.Integrations.Citrix.Lifecycle;

/// <summary>Provides composition-first observable Citrix client lifecycle filters.</summary>
public static class CitrixLifecycleObservables
{
    /// <summary>Gets the default Citrix lifecycle source backed by WFAPI.</summary>
    public static ICitrixLifecycleEventSource DefaultSource { get; } = CitrixWinFrameLifecycleEventSource.Instance;

    /// <summary>Observes Citrix client connect events from the default source.</summary>
    /// <returns>The connect event stream.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static IObservable<CitrixConnectEvent> OnConnect() => DefaultSource.OnConnect();

    /// <summary>Observes Citrix client disconnect events from the default source.</summary>
    /// <returns>The disconnect event stream.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static IObservable<CitrixDisconnectEvent> OnDisconnect() => DefaultSource.OnDisconnect();

    /// <summary>Observes Citrix client login events from the default source.</summary>
    /// <returns>The login event stream.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static IObservable<CitrixLoginEvent> OnLogin() => DefaultSource.OnLogin();

    /// <summary>Observes Citrix client logoff events from the default source.</summary>
    /// <returns>The logoff event stream.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static IObservable<CitrixLogoffEvent> OnLogoff() => DefaultSource.OnLogoff();

    /// <summary>Observes Citrix session state change events from the default source.</summary>
    /// <returns>The session state change event stream.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static IObservable<CitrixSessionStateChangeEvent> OnSessionStateChange() => DefaultSource.OnSessionStateChange();
}
