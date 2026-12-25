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
/// <summary>Receives changes of the reach of the computer (INetworkListManagerEvents).</summary>
[GeneratedComInterface]
[Guid(InterfaceId)]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal partial interface INetworkListNotifications
#else
/// <summary>Receives changes of the reach of the computer (INetworkListManagerEvents).</summary>
[ComImport]
[Guid(InterfaceId)]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface INetworkListNotifications
#endif
{
    /// <summary>The interface identifier.</summary>
    internal const string InterfaceId = "DCB00001-570F-4A9B-8D69-199FDBA5723B";

    /// <summary>Reports a new reach.</summary>
    /// <param name="connectivity">The NLM_CONNECTIVITY flags.</param>
    /// <returns>The native status.</returns>
    [PreserveSig]
    int ConnectivityChanged(int connectivity);
}
