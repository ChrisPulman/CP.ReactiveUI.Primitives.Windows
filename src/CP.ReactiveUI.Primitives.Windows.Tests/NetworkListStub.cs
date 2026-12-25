// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#nullable enable
using Windows.Win32.Networking.NetworkListManager;
using Windows.Win32.System.Com;

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Presents the native manager of the network list with its cost and its connection points.</summary>
internal sealed unsafe class NetworkListStub : IDisposable
{
    /// <summary>The number of slots in the method table of the manager.</summary>
    private const int ManagerSlots = 16;

    /// <summary>The position of the method that reads the reach.</summary>
    private const int ConnectivitySlot = 13;

    /// <summary>The position of the method that lists the networks.</summary>
    private const int NetworksSlot = 7;

    /// <summary>The number of slots in the method table of the network enumerator.</summary>
    private const int ItemsSlots = 12;

    /// <summary>The position of the method that gets the next network.</summary>
    private const int NextSlot = 8;

    /// <summary>The number of slots in the method table of the cost manager.</summary>
    private const int CostSlots = 6;

    /// <summary>The number of slots in the method table of the connection points.</summary>
    private const int ContainerSlots = 5;

    /// <summary>The status for a missing connection point.</summary>
    private const int NoConnectionPoint = unchecked((int)0x80040200);

    /// <summary>The manager.</summary>
    private readonly ComObjectStub _manager;

    /// <summary>The network enumerator.</summary>
    private readonly ComObjectStub _items;

    /// <summary>The cost interface of the manager.</summary>
    private readonly ComObjectStub _costs;

    /// <summary>The connection points of the manager.</summary>
    private readonly ComObjectStub _container;

    /// <summary>The position of the network enumerator.</summary>
    private int _position;

    /// <summary>Initializes a new instance of the <see cref="NetworkListStub"/> class.</summary>
    /// <param name="hasCosts">Whether the manager has the cost interface. It is missing in Windows 7.</param>
    internal NetworkListStub(bool hasCosts = true)
    {
        ReadFlagsCall getConnectivity = GetConnectivity;
        GetCostCall getCost = GetCost;
        FindCall find = Find;
        GetNetworksCall getNetworks = GetNetworks;
        NextCall next = Next;
        _manager = new(INetworkListManager.IID_Guid, ManagerSlots, (NetworksSlot, getNetworks), (ConnectivitySlot, getConnectivity));
        _items = new(IEnumNetworks.IID_Guid, ItemsSlots, (NextSlot, next));
        _costs = new(CostManager, CostSlots, (Three, getCost));
        _container = new(IConnectionPointContainer.IID_Guid, ContainerSlots, (Four, find));
        _manager.Expose(IConnectionPointContainer.IID_Guid, _container);
        Points = new() { [ManagerEvents] = new(ManagerEvents), [NetworkEvents] = new(NetworkEvents) };
        if (!hasCosts)
        {
            return;
        }

        _manager.Expose(CostManager, _costs);
        Points[CostEvents] = new(CostEvents);
    }

    /// <summary>Reads flags.</summary>
    /// <param name="self">The object.</param>
    /// <param name="result">Receives the flags.</param>
    /// <returns>The native status.</returns>
    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    private delegate int ReadFlagsCall(IntPtr self, int* result);

    /// <summary>Reads the cost.</summary>
    /// <param name="self">The cost manager.</param>
    /// <param name="cost">Receives the cost.</param>
    /// <param name="destination">The destination, or zero for the computer.</param>
    /// <returns>The native status.</returns>
    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    private delegate int GetCostCall(IntPtr self, uint* cost, IntPtr destination);

    /// <summary>Finds a connection point.</summary>
    /// <param name="self">The connection points.</param>
    /// <param name="interfaceId">The interface of the events.</param>
    /// <param name="result">Receives the reference.</param>
    /// <returns>The native status.</returns>
    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    private delegate int FindCall(IntPtr self, Guid* interfaceId, IntPtr* result);

    /// <summary>Lists the networks.</summary>
    /// <param name="self">The manager.</param>
    /// <param name="selection">Which networks to list.</param>
    /// <param name="result">Receives the reference.</param>
    /// <returns>The native status.</returns>
    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    private delegate int GetNetworksCall(IntPtr self, int selection, IntPtr* result);

    /// <summary>Gets the next networks.</summary>
    /// <param name="self">The network enumerator.</param>
    /// <param name="requested">The number of requested networks.</param>
    /// <param name="result">Receives the reference.</param>
    /// <param name="count">Receives the number of networks.</param>
    /// <returns>The native status.</returns>
    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    private delegate int NextCall(IntPtr self, uint requested, IntPtr* result, uint* count);

    /// <summary>Gets the interface INetworkListManagerEvents.</summary>
    internal static Guid ManagerEvents { get; } = new("DCB00001-570F-4A9B-8D69-199FDBA5723B");

    /// <summary>Gets the interface INetworkEvents.</summary>
    internal static Guid NetworkEvents { get; } = new("DCB00004-570F-4A9B-8D69-199FDBA5723B");

    /// <summary>Gets the interface INetworkCostManagerEvents.</summary>
    internal static Guid CostEvents { get; } = new("DCB00009-570F-4A9B-8D69-199FDBA5723B");

    /// <summary>Gets the interface INetworkCostManager.</summary>
    internal static Guid CostManager { get; } = new("DCB00008-570F-4A9B-8D69-199FDBA5723B");

    /// <summary>Gets or sets the reach.</summary>
    internal NLM_CONNECTIVITY Connectivity { get; set; }

    /// <summary>Gets or sets the cost.</summary>
    internal uint Cost { get; set; }

    /// <summary>Gets the connected networks, which the stub disposes.</summary>
    internal List<NetworkStub> Networks { get; } = [];

    /// <summary>Gets the connection points by their event interfaces.</summary>
    internal Dictionary<Guid, ConnectionPointStub> Points { get; }

    /// <summary>Gets the failures by the name of the method.</summary>
    internal Dictionary<string, int> Failures { get; } = [];

    /// <summary>Gets a value indicating whether every reference that the code under test got is released.</summary>
    internal bool IsReleased => _manager.References == 1
        && _items.References == 1
        && _costs.References == 1
        && _container.References == 1
        && Networks.TrueForAll(static network => network.Object.References == 1)
        && Array.TrueForAll([.. Points.Values], static point => point.IsReleased);

    /// <inheritdoc />
    public void Dispose()
    {
        _manager.Dispose();
        _items.Dispose();
        _costs.Dispose();
        _container.Dispose();
        Networks.ForEach(static network => network.Dispose());
        foreach (var point in Points.Values)
        {
            point.Dispose();
        }
    }

    /// <summary>Hands out a reference to the manager, as the creation of the COM object does.</summary>
    /// <returns>The reference.</returns>
    internal IntPtr Create()
    {
        _ = Marshal.AddRef(_manager.Pointer);
        return _manager.Pointer;
    }

    /// <summary>Lists the connected networks.</summary>
    /// <param name="self">The manager.</param>
    /// <param name="selection">Which networks to list.</param>
    /// <param name="result">Receives the reference.</param>
    /// <returns>The native status.</returns>
    private int GetNetworks(IntPtr self, int selection, IntPtr* result)
    {
        var status = GetStatus(nameof(INetworkListManager.GetNetworks));
        if (status == 0)
        {
            _position = selection == (int)NLM_ENUM_NETWORK.NLM_ENUM_NETWORK_CONNECTED ? 0 : Networks.Count;
            *result = _items.Pointer;
            _ = Marshal.AddRef(_items.Pointer);
        }

        return status;
    }

    /// <summary>Gets the next network.</summary>
    /// <param name="self">The network enumerator.</param>
    /// <param name="requested">The number of requested networks.</param>
    /// <param name="result">Receives the reference.</param>
    /// <param name="count">Receives the number of networks.</param>
    /// <returns>The native status, which is one at the end.</returns>
    private int Next(IntPtr self, uint requested, IntPtr* result, uint* count)
    {
        var status = GetStatus(nameof(IEnumNetworks.Next));
        if (status != 0 || _position == Networks.Count)
        {
            *count = 0;
            return status != 0 ? status : 1;
        }

        *result = Networks[_position].Object.Pointer;
        _ = Marshal.AddRef(*result);
        *count = 1;
        _position++;
        return 0;
    }

    /// <summary>Reads the reach.</summary>
    /// <param name="self">The manager.</param>
    /// <param name="result">Receives the flags.</param>
    /// <returns>The native status.</returns>
    private int GetConnectivity(IntPtr self, int* result)
    {
        *result = (int)Connectivity;
        return GetStatus(nameof(INetworkListManager.GetConnectivity));
    }

    /// <summary>Reads the cost.</summary>
    /// <param name="self">The cost manager.</param>
    /// <param name="cost">Receives the cost.</param>
    /// <param name="destination">The destination, or zero for the computer.</param>
    /// <returns>The native status.</returns>
    private int GetCost(IntPtr self, uint* cost, IntPtr destination)
    {
        *cost = Cost;
        return GetStatus(nameof(INetworkCostManager.GetCost));
    }

    /// <summary>Finds a connection point.</summary>
    /// <param name="self">The connection points.</param>
    /// <param name="interfaceId">The interface of the events.</param>
    /// <param name="result">Receives the reference.</param>
    /// <returns>The native status.</returns>
    private int Find(IntPtr self, Guid* interfaceId, IntPtr* result)
    {
        if (!Points.TryGetValue(*interfaceId, out var point))
        {
            return NoConnectionPoint;
        }

        *result = point.Object.Pointer;
        _ = Marshal.AddRef(point.Object.Pointer);
        return 0;
    }

    /// <summary>Gets the result of a method.</summary>
    /// <param name="method">The name of the method.</param>
    /// <returns>The native status.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private int GetStatus(string method) => Failures.TryGetValue(method, out var status) ? status : 0;
}
