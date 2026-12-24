// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using Windows.Win32.System.Com;
using Windows.Win32.UI.Shell.Common;

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Represents a collection of Windows. It does not own its objects, so a test can count the references that the code under test owns.</summary>
internal sealed unsafe class FakeObjectCollection : IDisposable
{
    /// <summary>The number of slots in the method table.</summary>
    private const int SlotCount = 9;

    /// <summary>The native object.</summary>
    private readonly ComObjectStub _collection;

    /// <summary>Initializes a new instance of the <see cref="FakeObjectCollection"/> class.</summary>
    /// <param name="getStatus">Gets the native result by the name of the method.</param>
    internal FakeObjectCollection(Func<string, int> getStatus)
    {
        CountCall getCount = (_, count) =>
        {
            *count = (uint)Items.Count;
            return 0;
        };
        ItemCall getAt = (_, index, interfaceId, item) => ((IUnknown*)Items[(int)index])->QueryInterface(interfaceId, (void**)item).Value;
        AddCall add = (_, item) =>
        {
            Items.Add(item);
            return getStatus(nameof(IObjectCollection.AddObject));
        };
        _collection = new(IObjectCollection.IID_Guid, SlotCount, (Three, getCount), (Four, getAt), (Five, add));
    }

    /// <summary>Gets the number of objects.</summary>
    /// <param name="self">The collection.</param>
    /// <param name="count">Receives the number.</param>
    /// <returns>The native status.</returns>
    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    private delegate int CountCall(IntPtr self, uint* count);

    /// <summary>Gets an object.</summary>
    /// <param name="self">The collection.</param>
    /// <param name="index">The position.</param>
    /// <param name="interfaceId">The requested interface.</param>
    /// <param name="item">Receives the object.</param>
    /// <returns>The native status.</returns>
    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    private delegate int ItemCall(IntPtr self, uint index, Guid* interfaceId, IntPtr* item);

    /// <summary>Adds an object.</summary>
    /// <param name="self">The collection.</param>
    /// <param name="item">The object.</param>
    /// <returns>The native status.</returns>
    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    private delegate int AddCall(IntPtr self, IntPtr item);

    /// <summary>Gets the native object.</summary>
    internal IntPtr Pointer => _collection.Pointer;

    /// <summary>Gets the number of references, which starts with one.</summary>
    internal int References => _collection.References;

    /// <summary>Gets the objects.</summary>
    internal List<IntPtr> Items { get; } = [];

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Dispose() => _collection.Dispose();
}
