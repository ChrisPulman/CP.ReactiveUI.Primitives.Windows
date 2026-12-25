// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using Windows.Win32.Foundation;
using Windows.Win32.UI.Shell;
#if REACTIVE_TEST_SHIM
using CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files;
#else
using CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files;
#endif

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Stands in for the shell. An identifier list is a number that selects a name.</summary>
internal sealed unsafe class FakeShellChangeApi : IShellChangeApi, IDisposable
{
    /// <summary>The number of the list whose name cannot be read.</summary>
    internal const int UnknownItem = 99;

    /// <summary>The lowest address that a program can use.</summary>
    private const int FirstAddress = 0x10000;

    /// <summary>The native result for a list whose name cannot be read.</summary>
    private const int InvalidArgument = unchecked((int)0x80070057);

    /// <summary>The two identifier lists of the current change.</summary>
    private readonly IntPtr* _items = (IntPtr*)Marshal.AllocHGlobal(Two * IntPtr.Size);

    /// <inheritdoc />
    public Func<HANDLE, BOOL> Unlock => handle =>
    {
        Unlocked.Add(((IntPtr)handle).ToInt32());
        return true;
    };

    /// <summary>Gets or sets the answer to a registration.</summary>
    internal uint Registration { get; set; } = 1;

    /// <summary>Gets or sets what runs when a registration ends.</summary>
    internal Action? Unregistering { get; set; }

    /// <summary>Gets or sets the answer to the request for data.</summary>
    internal int LockHandle { get; set; } = 1;

    /// <summary>Gets or sets what changed.</summary>
    internal int Kinds { get; set; }

    /// <summary>Gets the registrations.</summary>
    internal List<(long Window, uint Message, ShellChangeFilter Filter)> Registered { get; } = [];

    /// <summary>Gets the size of the first identifier of each registered list.</summary>
    internal List<int> FirstIdentifierSizes { get; } = [];

    /// <summary>Gets the ended registrations.</summary>
    internal List<uint> Unregistered { get; } = [];

    /// <summary>Gets the parameters of the requests for data.</summary>
    internal List<(long Change, uint ProcessId)> Locks { get; } = [];

    /// <summary>Gets the released locks.</summary>
    internal List<int> Unlocked { get; } = [];

    /// <summary>Gets the names of items. An item without an entry has its number in the name.</summary>
    internal Dictionary<int, string> Names { get; } = [];

    /// <summary>Gets the changes that were reported to the shell.</summary>
    internal List<(SHCNE_ID Change, SHCNF_FLAGS ItemType, string? First, string? Second)> Notifications { get; } = [];

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Dispose() => Marshal.FreeHGlobal((IntPtr)_items);

    /// <inheritdoc />
    public uint Register(IntPtr windowHandle, uint message, IntPtr identifierList, ShellChangeFilter filter)
    {
        Registered.Add((windowHandle.ToInt64(), message, filter));

        // A list of the fake launcher is a small number, which is no address.
        FirstIdentifierSizes.Add(identifierList.ToInt64() < FirstAddress ? 0 : Marshal.ReadInt16(identifierList));
        return Registration;
    }

    /// <inheritdoc />
    public bool Unregister(uint registration)
    {
        Unregistered.Add(registration);
        Unregistering?.Invoke();
        return true;
    }

    /// <inheritdoc />
    public IntPtr Lock(IntPtr change, uint processId, out IntPtr items, out int kinds)
    {
        Locks.Add((change.ToInt64(), processId));
        items = (IntPtr)_items;
        kinds = Kinds;
        return new(LockHandle);
    }

    /// <inheritdoc />
    public HRESULT GetName(IntPtr identifierList, out IntPtr name)
    {
        var isKnown = identifierList.ToInt32() != UnknownItem;
        name = isKnown ? Marshal.StringToCoTaskMemUni(Names.TryGetValue(identifierList.ToInt32(), out var text) ? text : $"Item {identifierList}") : IntPtr.Zero;
        return new(isKnown ? 0 : InvalidArgument);
    }

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Notify(SHCNE_ID change, SHCNF_FLAGS itemType, string? firstItem, string? secondItem) =>
        Notifications.Add((change, itemType, firstItem, secondItem));

    /// <summary>Sets the current change.</summary>
    /// <param name="kinds">What changed.</param>
    /// <param name="firstItem">The first list, or zero.</param>
    /// <param name="secondItem">The second list, or zero.</param>
    internal void SetChange(int kinds, int firstItem, int secondItem)
    {
        Kinds = kinds;
        _items[0] = new(firstItem);
        _items[1] = new(secondItem);
    }
}
