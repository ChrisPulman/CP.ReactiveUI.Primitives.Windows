// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.System.Com.StructuredStorage;
using Windows.Win32.System.Variant;
using Windows.Win32.UI.Shell.PropertiesSystem;
#if REACTIVE_TEST_SHIM
using CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell;
#else
using CP.ReactiveUI.Primitives.Windows.Desktop.Shell;
#endif

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies the texts and flags of property stores.</summary>
#if NETFRAMEWORK
public sealed class PropertyStoreAccessTests
#else
public sealed partial class PropertyStoreAccessTests
#endif
{
    /// <summary>The native result for a store that cannot be changed.</summary>
    private const int AccessDenied = unchecked((int)0x80070005);

    /// <summary>The number of slots in the method table of a property store.</summary>
    private const int SlotCount = 8;

    /// <summary>The slot of the method that reads a value.</summary>
    private const int GetValueSlot = 5;

    /// <summary>The slot of the method that writes a value.</summary>
    private const int SetValueSlot = 6;

    /// <summary>Reads or writes a value.</summary>
    /// <param name="self">The property store.</param>
    /// <param name="key">The property.</param>
    /// <param name="value">The value.</param>
    /// <returns>The native status.</returns>
    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    private delegate int ValueCall(IntPtr self, IntPtr key, IntPtr value);

    /// <summary>Verifies a store of Windows keeps a text and gives it back, until it is removed.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SetText_NativeStore_RoundTripsAsync()
    {
        var (texts, removed) = Use<(string?[] Texts, (VARENUM Type, bool Value) Removed)>(static store =>
        {
            var missing = Read(store);
            Write(store, "Größe 5");
            var written = Read(store);
            Write(store, string.Empty);
            var empty = Read(store);
            Write(store, null);
            return ([missing, written, empty, Read(store)], ReadFlag(store));
        });

        await Assert.That(texts[0]).IsNull();
        await Assert.That(texts[1]).IsEqualTo("Größe 5");
        await Assert.That(texts[2]).IsEqualTo(string.Empty);
        await Assert.That(texts[3]).IsNull();
        await Assert.That(removed.Type).IsEqualTo(VARENUM.VT_EMPTY);
    }

    /// <summary>Verifies a value of another type is not a text, and what the store returned is released.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task GetText_ObjectValue_ReleasesItAsync()
    {
        const int DataOffset = 8;
        using var item = new ComObjectStub(IPropertyStore.IID_Guid, SlotCount);
        ValueCall readObject = (_, _, value) =>
        {
            _ = Marshal.AddRef(item.Pointer);
            Marshal.WriteInt16(value, (short)VARENUM.VT_UNKNOWN);
            Marshal.WriteIntPtr(value, DataOffset, item.Pointer);
            return 0;
        };
        using var store = new ComObjectStub(IPropertyStore.IID_Guid, SlotCount, (GetValueSlot, readObject));

        await Assert.That(Read(store.Pointer)).IsNull();
        await Assert.That(item.References).IsEqualTo(1);
    }

    /// <summary>Verifies a store of Windows keeps a flag, which is not a text, until it is removed.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SetFlag_NativeStore_RoundTripsAsync()
    {
        var (set, text, removed) = Use(static store =>
        {
            WriteFlag(store, value: true);
            var type = ReadFlag(store);
            var flagText = Read(store);
            WriteFlag(store, value: false);
            return (type, flagText, ReadFlag(store));
        });

        await Assert.That(set).IsEqualTo((VARENUM.VT_BOOL, true));
        await Assert.That(text).IsNull();
        await Assert.That(removed.Type).IsEqualTo(VARENUM.VT_EMPTY);
    }

    /// <summary>Verifies each refusal of a store is reported with its Windows error.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Access_StoreRefuses_ThrowsAsync()
    {
        ValueCall refuse = static (_, _, _) => AccessDenied;
        using var store = new ComObjectStub(IPropertyStore.IID_Guid, SlotCount, (GetValueSlot, refuse), (SetValueSlot, refuse));

        var text = await Assert.That(() => Write(store.Pointer, "x")).Throws<NativeWin32Exception>();
        var flag = await Assert.That(() => WriteFlag(store.Pointer, value: true)).Throws<NativeWin32Exception>();
        var read = await Assert.That(() => Read(store.Pointer)).Throws<NativeWin32Exception>();

        await Assert.That(text!.NativeErrorCode).IsEqualTo(Five);
        await Assert.That(flag!.NativeErrorCode).IsEqualTo(Five);
        await Assert.That(read!.NativeErrorCode).IsEqualTo(Five);
    }

    /// <summary>Uses a new property store of Windows that is kept in memory.</summary>
    /// <typeparam name="T">The result type.</typeparam>
    /// <param name="use">Uses the store.</param>
    /// <returns>The result.</returns>
    private static T Use<T>(Func<IntPtr, T> use)
    {
        var interfaceId = IPropertyStore.IID_Guid;
        Marshal.ThrowExceptionForHR(NativeMethods.PSCreateMemoryPropertyStore(ref interfaceId, out var store));
        try
        {
            return use(store);
        }
        finally
        {
            _ = Marshal.Release(store);
        }
    }

    /// <summary>Writes the test text.</summary>
    /// <param name="store">The property store.</param>
    /// <param name="value">The text.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static unsafe void Write(IntPtr store, string? value) => PropertyStoreAccess.SetText((IPropertyStore*)store, PInvoke.PKEY_Title, value);

    /// <summary>Reads the test text.</summary>
    /// <param name="store">The property store.</param>
    /// <returns>The text.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static unsafe string? Read(IntPtr store) => PropertyStoreAccess.GetText((IPropertyStore*)store, PInvoke.PKEY_Title);

    /// <summary>Writes the test flag.</summary>
    /// <param name="store">The property store.</param>
    /// <param name="value">The flag.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static unsafe void WriteFlag(IntPtr store, bool value) => PropertyStoreAccess.SetFlag((IPropertyStore*)store, PInvoke.PKEY_Title, value);

    /// <summary>Reads the test flag as the store keeps it.</summary>
    /// <param name="store">The property store.</param>
    /// <returns>The type of the value, and whether it is the native value for true.</returns>
    private static unsafe (VARENUM Type, bool Value) ReadFlag(IntPtr store)
    {
        Marshal.ThrowExceptionForHR(((IPropertyStore*)store)->GetValue(PInvoke.PKEY_Title, out var value));
        return (value.Anonymous.Anonymous.vt, value.Anonymous.Anonymous.Anonymous.boolVal == VARIANT_BOOL.VARIANT_TRUE);
    }

    /// <summary>The native function of this test.</summary>
#if NETFRAMEWORK
    private static class NativeMethods
#else
    private static partial class NativeMethods
#endif
    {
        /// <summary>Creates a property store in memory.</summary>
        /// <param name="interfaceId">The requested interface.</param>
        /// <param name="store">Receives the store.</param>
        /// <returns>The native status.</returns>
#if NETFRAMEWORK
        [DllImport("propsys")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static extern int PSCreateMemoryPropertyStore(ref Guid interfaceId, out IntPtr store);
#else
        [LibraryImport("propsys")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static partial int PSCreateMemoryPropertyStore(ref Guid interfaceId, out IntPtr store);
#endif
    }
}
