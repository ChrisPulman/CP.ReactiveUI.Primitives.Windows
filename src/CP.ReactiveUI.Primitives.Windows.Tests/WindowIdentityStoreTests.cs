// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using TUnit.Assertions.Enums;
using Windows.Win32.Foundation;
using Windows.Win32.System.Variant;
using Windows.Win32.UI.Shell.PropertiesSystem;
#if REACTIVE_TEST_SHIM
using CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Taskbar;
#else
using CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Taskbar;
#endif

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies the order in which the values of a window are written and removed, and what happens when Windows refuses one.</summary>
public sealed class WindowIdentityStoreTests
{
    /// <summary>The native result for a value that cannot be changed.</summary>
    private const int AccessDenied = unchecked((int)0x80070005);

    /// <summary>The Windows error for a window that does not exist.</summary>
    private const int InvalidWindowHandle = 1400;

    /// <summary>The number of slots in the method table of a property store.</summary>
    private const int SlotCount = 8;

    /// <summary>The slot of the method that writes a value.</summary>
    private const int SetValueSlot = 6;

    /// <summary>The position of the number behind the format identifier of a property.</summary>
    private const int NumberOffset = 16;

    /// <summary>The number of the property for the relaunch command.</summary>
    private const int Command = 2;

    /// <summary>The number of the property for the relaunch icon.</summary>
    private const int Icon = 3;

    /// <summary>The number of the property for the relaunch display name.</summary>
    private const int DisplayName = 4;

    /// <summary>The number of the property for the ID.</summary>
    private const int Identifier = 5;

    /// <summary>The number of the property that prevents pinning.</summary>
    private const int PreventPinning = 9;

    /// <summary>The ID of the test window.</summary>
    private const string Product = "Company.Product";

    /// <summary>The handle of the test window.</summary>
    private static readonly IntPtr Window = new(100);

    /// <summary>The handle of a second window.</summary>
    private static readonly IntPtr OtherWindow = new(200);

    /// <summary>Writes a value.</summary>
    /// <param name="self">The property store.</param>
    /// <param name="key">The property.</param>
    /// <param name="value">The value.</param>
    /// <returns>The native status.</returns>
    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    private delegate int SetValueCall(IntPtr self, IntPtr key, IntPtr value);

    /// <summary>
    /// Verifies the ID is written last and removed first, and the disposal removes the values once. An earlier ID is removed before the write,
    /// because Windows ignores a change of the pinning while the window has an ID.
    /// </summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Write_Disposed_RemovesValuesOnceAsync()
    {
        List<(int Property, VARENUM Type)> values = [];
        using var store = CreateStore(values, refused: 0);
        FakeAppIdentityApi api = new(store);
        var identity = WindowIdentityStore.Write(api, Window, new(Product) { PreventsPinning = true, RelaunchCommand = "a", RelaunchDisplayName = "b" });
        var written = values.ToArray();
        values.Clear();
        identity.Dispose();
        identity.Dispose();

        await Assert.That(written).IsEquivalentTo(
            [
                (Identifier, VARENUM.VT_EMPTY),
                (PreventPinning, VARENUM.VT_BOOL),
                (Command, VARENUM.VT_LPWSTR),
                (DisplayName, VARENUM.VT_LPWSTR),
                (Icon, VARENUM.VT_EMPTY),
                (Identifier, VARENUM.VT_LPWSTR),
            ],
            CollectionOrdering.Matching);
        await Assert.That(values).IsEquivalentTo(
            [
                (Identifier, VARENUM.VT_EMPTY),
                (Command, VARENUM.VT_EMPTY),
                (DisplayName, VARENUM.VT_EMPTY),
                (Icon, VARENUM.VT_EMPTY),
                (PreventPinning, VARENUM.VT_EMPTY),
            ],
            CollectionOrdering.Matching);
        await Assert.That(api.Windows).IsEquivalentTo([Window, Window]);
        await Assert.That(store.References).IsEqualTo(1);
    }

    /// <summary>Verifies a refused value removes the other ones, and the caller gets the error.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Write_ValueRefused_RemovesOthersAsync()
    {
        List<(int Property, VARENUM Type)> values = [];
        using var store = CreateStore(values, DisplayName);
        var failure = await Assert.That(() => WindowIdentityStore.Write(new FakeAppIdentityApi(store), Window, new(Product))).Throws<NativeWin32Exception>();

        await Assert.That(failure!.NativeErrorCode).IsEqualTo(Five);
        await Assert.That(values.ConvertAll(static value => value.Property)).IsEquivalentTo(
            [Identifier, PreventPinning, Command, DisplayName, Identifier, Command, DisplayName, Icon, PreventPinning],
            CollectionOrdering.Matching);
        await Assert.That(store.References).IsEqualTo(1);
    }

    /// <summary>Verifies the disposal of replaced values keeps the new ones, also when the values of another window were written meanwhile.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Write_Replaced_OldDisposalKeepsNewValuesAsync()
    {
        List<(int Property, VARENUM Type)> values = [];
        using var store = CreateStore(values, refused: 0);
        FakeAppIdentityApi api = new(store);
        var first = WindowIdentityStore.Write(api, Window, new(Product));
        var second = WindowIdentityStore.Write(api, Window, new(Product));
        var other = WindowIdentityStore.Write(api, OtherWindow, new(Product));
        api.Windows.Clear();
        values.Clear();
        first.Dispose();
        await Assert.That(values).IsEmpty();

        second.Dispose();
        other.Dispose();
        await Assert.That(api.Windows).IsEquivalentTo([Window, OtherWindow], CollectionOrdering.Matching);
    }

    /// <summary>Verifies a refused replacement leaves no values, so the disposal of the earlier ones has nothing to remove.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Write_ReplacementRefused_OldDisposalDoesNothingAsync()
    {
        using var accepting = CreateStore([], refused: 0);
        using var refusing = CreateStore([], Command);
        FakeAppIdentityApi api = new(accepting);
        var first = WindowIdentityStore.Write(api, Window, new(Product));
        await Assert.That(() => WindowIdentityStore.Write(new FakeAppIdentityApi(refusing), Window, new(Product))).Throws<NativeWin32Exception>();
        first.Dispose();

        await Assert.That(api.Windows).IsEquivalentTo([Window]);
    }

    /// <summary>Verifies a window that closed before the disposal, and one that does not exist.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Members_WindowClosed_DisposalDoesNotThrowAsync()
    {
        List<(int Property, VARENUM Type)> values = [];
        using var store = CreateStore(values, refused: 0);
        FakeAppIdentityApi api = new(store);
        var identity = WindowIdentityStore.Write(api, Window, new(Product));
        values.Clear();
        api.IsWindowOpen = false;
        identity.Dispose();
        var missing = await Assert.That(() => WindowIdentityStore.Read(api, Window)).Throws<NativeWin32Exception>();
        api.IsWindowOpen = true;
        api.Status = AccessDenied;
        var refused = await Assert.That(() => WindowIdentityStore.Read(api, Window)).Throws<NativeWin32Exception>();

        await Assert.That(values).IsEmpty();
        await Assert.That(missing!.NativeErrorCode).IsEqualTo(InvalidWindowHandle);
        await Assert.That(refused!.NativeErrorCode).IsEqualTo(Five);
        await Assert.That(store.References).IsEqualTo(1);
    }

    /// <summary>Creates a property store that records the written values.</summary>
    /// <param name="values">Receives the numbers of the properties and the types of the values.</param>
    /// <param name="refused">The number of the property that cannot be changed.</param>
    /// <returns>The store.</returns>
    private static ComObjectStub CreateStore(List<(int Property, VARENUM Type)> values, int refused)
    {
        SetValueCall setValue = (_, key, value) =>
        {
            var property = Marshal.ReadInt32(key, NumberOffset);
            values.Add((property, (VARENUM)Marshal.ReadInt16(value)));
            return property == refused ? AccessDenied : 0;
        };
        return new(IPropertyStore.IID_Guid, SlotCount, (SetValueSlot, setValue));
    }

    /// <summary>Returns one property store for every window.</summary>
    /// <param name="stub">The property store.</param>
    private sealed class FakeAppIdentityApi(ComObjectStub stub) : IAppIdentityApi
    {
        /// <summary>Gets the requested windows.</summary>
        internal List<IntPtr> Windows { get; } = [];

        /// <summary>Gets or sets the native result for a window.</summary>
        internal int Status { get; set; }

        /// <summary>Gets or sets a value indicating whether the window exists.</summary>
        internal bool IsWindowOpen { get; set; } = true;

        /// <inheritdoc />
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public string? GetProcessId() => null;

        /// <inheritdoc />
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public HRESULT SetProcessId(string applicationId) => default;

        /// <inheritdoc />
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool IsWindow(IntPtr windowHandle) => IsWindowOpen;

        /// <inheritdoc />
        public unsafe HRESULT GetWindowStore(IntPtr windowHandle, out IPropertyStore* store)
        {
            Windows.Add(windowHandle);
            store = null;
            if (Status == 0)
            {
                _ = Marshal.AddRef(stub.Pointer);
                store = (IPropertyStore*)stub.Pointer;
            }

            return new(Status);
        }
    }
}
