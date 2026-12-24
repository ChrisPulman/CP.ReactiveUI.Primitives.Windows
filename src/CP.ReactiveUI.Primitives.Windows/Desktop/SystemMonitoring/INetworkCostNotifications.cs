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
/// <summary>Receives changes of the connection cost (INetworkCostManagerEvents).</summary>
[GeneratedComInterface]
[Guid(InterfaceId)]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal partial interface INetworkCostNotifications
#else
/// <summary>Receives changes of the connection cost (INetworkCostManagerEvents).</summary>
[ComImport]
[Guid(InterfaceId)]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface INetworkCostNotifications
#endif
{
    /// <summary>The interface identifier.</summary>
    internal const string InterfaceId = "DCB00009-570F-4A9B-8D69-199FDBA5723B";

    /// <summary>Reports a new cost.</summary>
    /// <param name="cost">The NLM_CONNECTION_COST flags.</param>
    /// <param name="destination">The NLM_SOCKADDR of the destination, or zero for the computer.</param>
    /// <returns>The native status.</returns>
    [PreserveSig]
    int CostChanged(uint cost, IntPtr destination);

    /// <summary>Reports a new data plan status.</summary>
    /// <param name="destination">The NLM_SOCKADDR of the destination, or zero for the computer.</param>
    /// <returns>The native status.</returns>
    [PreserveSig]
    int DataPlanStatusChanged(IntPtr destination);
}
