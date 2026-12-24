// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring;
#endif

#if NET
/// <summary>Receives changes of single networks (INetworkEvents).</summary>
[GeneratedComInterface]
[Guid(InterfaceId)]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal partial interface INetworkNotifications
#else
/// <summary>Receives changes of single networks (INetworkEvents).</summary>
[ComImport]
[Guid(InterfaceId)]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface INetworkNotifications
#endif
{
    /// <summary>The interface identifier.</summary>
    internal const string InterfaceId = "DCB00004-570F-4A9B-8D69-199FDBA5723B";

    /// <summary>Reports a new network.</summary>
    /// <param name="networkId">The network.</param>
    /// <returns>The native status.</returns>
    [PreserveSig]
    int NetworkAdded(Guid networkId);

    /// <summary>Reports a deleted network.</summary>
    /// <param name="networkId">The network.</param>
    /// <returns>The native status.</returns>
    [PreserveSig]
    int NetworkDeleted(Guid networkId);

    /// <summary>Reports a new reach of a network.</summary>
    /// <param name="networkId">The network.</param>
    /// <param name="connectivity">The NLM_CONNECTIVITY flags.</param>
    /// <returns>The native status.</returns>
    [PreserveSig]
    int NetworkConnectivityChanged(Guid networkId, int connectivity);

    /// <summary>Reports a changed property of a network.</summary>
    /// <param name="networkId">The network.</param>
    /// <param name="flags">The NLM_NETWORK_PROPERTY_CHANGE flags.</param>
    /// <returns>The native status.</returns>
    [PreserveSig]
    int NetworkPropertyChanged(Guid networkId, int flags);
}
