// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#nullable enable
using Windows.Win32.Networking.NetworkListManager;

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Presents one network as the native object that the network list returns.</summary>
internal sealed unsafe class NetworkStub : IDisposable
{
    /// <summary>The number of slots in the method table.</summary>
    private const int Slots = 20;

    /// <summary>The position of the method that reads the name.</summary>
    private const int NameSlot = 7;

    /// <summary>The position of the method that reads the description.</summary>
    private const int DescriptionSlot = 9;

    /// <summary>The position of the method that reads the identifier.</summary>
    private const int IdSlot = 11;

    /// <summary>The position of the method that reads the reach.</summary>
    private const int ConnectivitySlot = 17;

    /// <summary>The position of the method that reads the category.</summary>
    private const int CategorySlot = 18;

    /// <summary>The name, or null for the empty text of COM.</summary>
    private readonly string? _name;

    /// <summary>Initializes a new instance of the <see cref="NetworkStub"/> class.</summary>
    /// <param name="name">The name, or null for the empty text of COM. The description is made of it.</param>
    internal NetworkStub(string? name)
    {
        _name = name;
        ReadTextCall getName = GetName;
        ReadTextCall getDescription = GetDescription;
        ReadIdCall getId = GetId;
        ReadNumberCall getConnectivity = GetConnectivity;
        ReadNumberCall getCategory = GetCategory;
        Object = new(
            INetwork.IID_Guid,
            Slots,
            (NameSlot, getName),
            (DescriptionSlot, getDescription),
            (IdSlot, getId),
            (ConnectivitySlot, getConnectivity),
            (CategorySlot, getCategory));
    }

    /// <summary>Reads a text.</summary>
    /// <param name="self">The network.</param>
    /// <param name="result">Receives the text, which the caller frees.</param>
    /// <returns>The native status.</returns>
    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    private delegate int ReadTextCall(IntPtr self, IntPtr* result);

    /// <summary>Reads the identifier.</summary>
    /// <param name="self">The network.</param>
    /// <param name="result">Receives the identifier.</param>
    /// <returns>The native status.</returns>
    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    private delegate int ReadIdCall(IntPtr self, Guid* result);

    /// <summary>Reads a number.</summary>
    /// <param name="self">The network.</param>
    /// <param name="result">Receives the number.</param>
    /// <returns>The native status.</returns>
    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    private delegate int ReadNumberCall(IntPtr self, int* result);

    /// <summary>Gets the native object.</summary>
    internal ComObjectStub Object { get; }

    /// <summary>Gets the identifier.</summary>
    internal Guid Id { get; } = Guid.NewGuid();

    /// <summary>Gets or sets the reach.</summary>
    internal NLM_CONNECTIVITY Connectivity { get; set; }

    /// <summary>Gets or sets the category.</summary>
    internal NLM_NETWORK_CATEGORY Category { get; set; }

    /// <summary>Gets the failures by the name of the method.</summary>
    internal Dictionary<string, int> Failures { get; } = [];

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Dispose() => Object.Dispose();

    /// <summary>Reads the name.</summary>
    /// <param name="self">The network.</param>
    /// <param name="result">Receives the text.</param>
    /// <returns>The native status.</returns>
    private int GetName(IntPtr self, IntPtr* result)
    {
        var status = GetStatus(nameof(INetwork.GetName));
        *result = status == 0 ? Marshal.StringToBSTR(_name) : IntPtr.Zero;
        return status;
    }

    /// <summary>Reads the description.</summary>
    /// <param name="self">The network.</param>
    /// <param name="result">Receives the text.</param>
    /// <returns>The native status.</returns>
    private int GetDescription(IntPtr self, IntPtr* result)
    {
        var status = GetStatus(nameof(INetwork.GetDescription));
        *result = status == 0 ? Marshal.StringToBSTR($"Description {_name}") : IntPtr.Zero;
        return status;
    }

    /// <summary>Reads the identifier.</summary>
    /// <param name="self">The network.</param>
    /// <param name="result">Receives the identifier.</param>
    /// <returns>The native status.</returns>
    private int GetId(IntPtr self, Guid* result)
    {
        *result = Id;
        return GetStatus(nameof(INetwork.GetNetworkId));
    }

    /// <summary>Reads the reach.</summary>
    /// <param name="self">The network.</param>
    /// <param name="result">Receives the flags.</param>
    /// <returns>The native status.</returns>
    private int GetConnectivity(IntPtr self, int* result)
    {
        *result = (int)Connectivity;
        return GetStatus(nameof(INetwork.GetConnectivity));
    }

    /// <summary>Reads the category.</summary>
    /// <param name="self">The network.</param>
    /// <param name="result">Receives the category.</param>
    /// <returns>The native status.</returns>
    private int GetCategory(IntPtr self, int* result)
    {
        *result = (int)Category;
        return GetStatus(nameof(INetwork.GetCategory));
    }

    /// <summary>Gets the result of a method.</summary>
    /// <param name="method">The name of the method.</param>
    /// <returns>The native status.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private int GetStatus(string method) => Failures.TryGetValue(method, out var status) ? status : 0;
}
