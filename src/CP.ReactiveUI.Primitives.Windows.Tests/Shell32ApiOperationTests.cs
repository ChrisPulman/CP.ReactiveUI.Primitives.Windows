// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CP.ReactiveUI.Primitives.Windows.Native.Shell;

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies the arguments and results of the Shell32 wrappers without calling the native library.</summary>
public sealed class Shell32ApiOperationTests
{
    /// <summary>The source file passed to the wrappers.</summary>
    private const string SourceFile = "sample.dll";

    /// <summary>The attributes used for shell file information requests.</summary>
    private const uint RequestedAttributes = 0xF000_0001U;

    /// <summary>The number of icons reported by the replaced operation.</summary>
    private const int ReportedIconCount = 305;

    /// <summary>A synthetic app-bar window handle.</summary>
    private static readonly IntPtr WindowHandle = new(FortyTwo);

    /// <summary>Verifies that the icon count requests no icon handles and maps failures to zero.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task GetIconCount_PassesNullArraysAndMapsFailureToZeroAsync()
    {
        var calls = new List<(string FilePath, int Index, IntPtr Large, IntPtr Small, int Amount)>();
        var nativeResult = ReportedIconCount;
        using var scope = Shell32Api.OverrideExtractIconsOperationForTesting(
            (filePath, index, large, small, amount) =>
            {
                calls.Add((filePath, index, large, small, amount));
                return nativeResult;
            });

        await Assert.That(Shell32Api.GetIconCount(SourceFile)).IsEqualTo(ReportedIconCount);
        await Assert.That(Icons.IconHelper.CountAssociatedIcons(SourceFile)).IsEqualTo(ReportedIconCount);
        nativeResult = -One;
        await Assert.That(Shell32Api.GetIconCount(SourceFile)).IsEqualTo(Zero);

        await Assert.That(calls.Count).IsEqualTo(Three);
        foreach (var call in calls)
        {
            await Assert.That(call).IsEqualTo((SourceFile, -One, IntPtr.Zero, IntPtr.Zero, Zero));
        }

        await Assert.That(static () => Shell32Api.GetIconCount(null)).Throws<ArgumentNullException>();
        await Assert.That(static () => Shell32Api.OverrideExtractIconsOperationForTesting(null)).Throws<ArgumentNullException>();
    }

    /// <summary>Verifies that the single-icon overload never lets the native call write more than one handle of each size.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ExtractIconEx_SingleOverloadAcceptsAtMostOneIconAsync()
    {
        var amounts = new List<int>();
        using var scope = Shell32Api.OverrideExtractIconsOperationForTesting(
            (_, _, large, small, amount) =>
            {
                amounts.Add(amount);
                WriteHandles(large, amount, One);
                WriteHandles(small, amount, Five);
                return amount;
            });

        var noIconResult = Shell32Api.ExtractIconEx(SourceFile, Zero, out var noLargeIcon, out var noSmallIcon, Zero);
        var result = Shell32Api.ExtractIconEx(SourceFile, Zero, out var largeIcon, out var smallIcon, One);

        await Assert.That(noIconResult).IsEqualTo(Zero);
        await Assert.That(noLargeIcon).IsEqualTo(IntPtr.Zero);
        await Assert.That(noSmallIcon).IsEqualTo(IntPtr.Zero);
        await Assert.That(result).IsEqualTo(One);
        await Assert.That(largeIcon).IsEqualTo(new(One));
        await Assert.That(smallIcon).IsEqualTo(new(Five));
        await Assert.That(static () => Shell32Api.ExtractIconEx(SourceFile, Zero, out _, out _, Two)).Throws<ArgumentOutOfRangeException>();
        await Assert.That(static () => Shell32Api.ExtractIconEx(SourceFile, Zero, out _, out _, -One)).Throws<ArgumentOutOfRangeException>();
        await Assert.That(amounts).IsEquivalentTo([Zero, One]);
    }

    /// <summary>Verifies that the array overload passes the array length and fills the requested arrays.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ExtractIconEx_ArrayOverloadFillsRequestedArraysAsync()
    {
        var calls = new List<(int Index, bool HasLarge, bool HasSmall, int Amount)>();
        using var scope = Shell32Api.OverrideExtractIconsOperationForTesting(
            (_, index, large, small, amount) =>
            {
                calls.Add((index, large != IntPtr.Zero, small != IntPtr.Zero, amount));
                WriteHandles(large, amount, One);
                WriteHandles(small, amount, Five);
                return amount;
            });
        var largeIcons = new IntPtr[Three];
        var smallIcons = new IntPtr[Three];
        var onlyLargeIcons = new IntPtr[Two];
        var onlySmallIcons = new IntPtr[One];

        await Assert.That(Shell32Api.ExtractIconEx(SourceFile, Four, largeIcons, smallIcons)).IsEqualTo(Three);
        await Assert.That(Shell32Api.ExtractIconEx(SourceFile, Four, onlyLargeIcons, null)).IsEqualTo(Two);
        await Assert.That(Shell32Api.ExtractIconEx(SourceFile, Four, null, onlySmallIcons)).IsEqualTo(One);
        await Assert.That(Shell32Api.ExtractIconEx(SourceFile, Four, [], [])).IsEqualTo(Zero);

        await Assert.That(largeIcons).IsEquivalentTo([new IntPtr(One), new IntPtr(Two), new IntPtr(Three)]);
        await Assert.That(smallIcons).IsEquivalentTo([new IntPtr(Five), new IntPtr(Six), new IntPtr(Seven)]);
        await Assert.That(onlyLargeIcons).IsEquivalentTo([new IntPtr(One), new IntPtr(Two)]);
        await Assert.That(onlySmallIcons).IsEquivalentTo([new IntPtr(Five)]);
        await Assert.That(calls).IsEquivalentTo([(Four, true, true, Three), (Four, true, false, Two), (Four, false, true, One)]);
    }

    /// <summary>Verifies that the array overload rejects arguments that cannot describe one native request.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ExtractIconEx_ArrayOverloadRejectsInvalidArraysAsync()
    {
        await Assert.That(static () => Shell32Api.ExtractIconEx(null, Zero, new IntPtr[One], new IntPtr[One])).Throws<ArgumentNullException>();
        await Assert.That(static () => Shell32Api.ExtractIconEx(SourceFile, Zero, null, null)).Throws<ArgumentException>();
        await Assert.That(static () => Shell32Api.ExtractIconEx(SourceFile, Zero, new IntPtr[Two], new IntPtr[One])).Throws<ArgumentException>();
    }

    /// <summary>Verifies that requested attributes reach the native buffer only when the flag asks for them.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SHGetFileInfo_WritesRequestedAttributesToNativeBufferAsync()
    {
        var attributesOffset = IntPtr.Size + sizeof(int);
        var nativeAttributes = new List<uint>();
        using var scope = Shell32Api.OverrideShellFileInfoOperationForTesting(
            (_, _, buffer, _, _) =>
            {
                nativeAttributes.Add(unchecked((uint)Marshal.ReadInt32(buffer, attributesOffset)));
                return new(One);
            });
        var specified = ShellFileInfo.ForAttributes(RequestedAttributes);
        var unspecified = ShellFileInfo.ForAttributes(RequestedAttributes);

        _ = Shell32Api.SHGetFileInfo(
            SourceFile,
            default,
            ref specified,
            0U,
            ShellGetFileInfoFlags.Attributes | ShellGetFileInfoFlags.AttributeSpecified);
        _ = Shell32Api.SHGetFileInfo(SourceFile, default, ref unspecified, 0U, ShellGetFileInfoFlags.Attributes);

        await Assert.That(nativeAttributes).IsEquivalentTo([RequestedAttributes, 0U]);
        await Assert.That(specified.Attributes).IsEqualTo(RequestedAttributes);
        await Assert.That(unspecified.Attributes).IsEqualTo(0U);
    }

    /// <summary>Verifies that equality and hashing work without an icon handle and after its disposal.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ShellFileInfo_EqualityDoesNotNeedAnOpenIconHandleAsync()
    {
        var empty = default(ShellFileInfo);
        var sameEmpty = default(ShellFileInfo);
        var disposed = new ShellFileInfo(new(-One), One, Two, SourceFile, SourceFile);
        var same = new ShellFileInfo(new(-One), One, Two, SourceFile, SourceFile);
        var otherHandle = new ShellFileInfo(IntPtr.Zero, One, Two, SourceFile, SourceFile);
        disposed.IconHandle.Dispose();

        await Assert.That(empty.Equals(sameEmpty)).IsTrue();
        await Assert.That(empty.GetHashCode()).IsEqualTo(sameEmpty.GetHashCode());
        await Assert.That(empty.Equals(disposed)).IsFalse();
        await Assert.That(disposed.Equals(same)).IsTrue();
        await Assert.That(disposed.GetHashCode()).IsEqualTo(same.GetHashCode());
        await Assert.That(disposed.Equals(otherHandle)).IsFalse();
        await Assert.That(ShellFileInfo.ForAttributes(RequestedAttributes).IconHandle.IsInvalid).IsTrue();
    }

    /// <summary>Verifies the taskbar state messages.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task TaskbarState_UsesGetAndSetStateMessagesAsync()
    {
        var messages = new List<(AppBarMessages Message, int Parameter)>();
        using var scope = Shell32Api.OverrideAppBarMessageOperationForTesting(
            (AppBarMessages message, ref AppBarData.NativeAppBarData data) =>
            {
                messages.Add((message, (int)data.Parameter));
                return new((int)(AppBarStates.AutoHide | AppBarStates.AlwaysOnTop));
            });

        await Assert.That(Shell32Api.TaskbarState).IsEqualTo(AppBarStates.AutoHide | AppBarStates.AlwaysOnTop);
        Shell32Api.SetTaskbarState(AppBarStates.AlwaysOnTop);

        await Assert.That(messages).IsEquivalentTo([(AppBarMessages.GetState, Zero), (AppBarMessages.SetState, (int)AppBarStates.AlwaysOnTop)]);
        await Assert.That(static () => Shell32Api.OverrideAppBarMessageOperationForTesting(null)).Throws<ArgumentNullException>();
    }

    /// <summary>Verifies the registration messages of an app bar.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task RegisterAppBar_SendsWindowAndCallbackMessageAsync()
    {
        var messages = new List<(AppBarMessages Message, IntPtr WindowHandle, uint Callback, int Size)>();
        var nativeResult = new IntPtr(One);
        using var scope = Shell32Api.OverrideAppBarMessageOperationForTesting(
            (AppBarMessages message, ref AppBarData.NativeAppBarData data) =>
            {
                messages.Add((message, data.WindowHandle, data.CallbackMessageIdentifier, data.Size));
                return nativeResult;
            });
        var nativeSize = Marshal.SizeOf<AppBarData.NativeAppBarData>();

        await Assert.That(Shell32Api.RegisterAppBar(WindowHandle, Seven)).IsTrue();
        nativeResult = IntPtr.Zero;
        await Assert.That(Shell32Api.RegisterAppBar(WindowHandle, Seven)).IsFalse();
        Shell32Api.UnregisterAppBar(WindowHandle);

        await Assert.That(messages).IsEquivalentTo(
        [
            (AppBarMessages.New, WindowHandle, (uint)Seven, nativeSize),
            (AppBarMessages.New, WindowHandle, (uint)Seven, nativeSize),
            (AppBarMessages.Remove, WindowHandle, 0U, nativeSize),
        ]);
    }

    /// <summary>Verifies that a sent app-bar message returns the native result and copies native data back.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SendAppBarMessage_CopiesNativeDataBackAsync()
    {
        var bounds = new NativeRect(One, Two, Three, Four);
        using var scope = Shell32Api.OverrideAppBarMessageOperationForTesting(
            (AppBarMessages message, ref AppBarData.NativeAppBarData data) =>
            {
                data = new(data.WindowHandle, data.CallbackMessageIdentifier, AppBarEdges.Top, bounds, -One);
                return new((int)message);
            });
        var data = AppBarData.Create();
        data.SetWindowHandle(WindowHandle);

        var result = Shell32Api.SendAppBarMessage(AppBarMessages.QueryPosition, ref data);
        var taskbar = Shell32Api.TaskbarPosition;

        await Assert.That(result).IsEqualTo(new((int)AppBarMessages.QueryPosition));
        await Assert.That(data.AppBarEdge).IsEqualTo(AppBarEdges.Top);
        await Assert.That(data.Bounds).IsEqualTo(bounds);
        await Assert.That(data.State).IsEqualTo((AppBarStates)(-One));
        await Assert.That(taskbar.Bounds).IsEqualTo(bounds);
    }

    /// <summary>Verifies that the native app-bar parameter has the size of a pointer and uses the whole tail of the structure.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task NativeAppBarData_ParameterIsPointerSizedAsync()
    {
        var parameterOffset = (Three * IntPtr.Size) + (Four * sizeof(int));
        var data = new AppBarData.NativeAppBarData(WindowHandle, Zero, default, default, -One);
        var size = Marshal.SizeOf<AppBarData.NativeAppBarData>();
        var buffer = Marshal.AllocHGlobal(size);
        try
        {
            Marshal.StructureToPtr(data, buffer, fDeleteOld: false);

            await Assert.That(size).IsEqualTo(parameterOffset + IntPtr.Size);
            await Assert.That(Marshal.ReadIntPtr(buffer, parameterOffset)).IsEqualTo(new(-One));
        }
        finally
        {
            Marshal.FreeHGlobal(buffer);
        }
    }

    /// <summary>Verifies that both spellings of the always-on-top state have the native value.</summary>
    /// <param name="state">The always-on-top state.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(AppBarStates.AlwaysOnTop)]
    [Arguments(AppBarStates.AllwaysOnTop)]
    public async Task AppBarStates_AlwaysOnTopHasNativeValueAsync(AppBarStates state) =>
        await Assert.That((int)state).IsEqualTo(Two);

    /// <summary>Writes consecutive synthetic handles to a native handle array.</summary>
    /// <param name="handles">The array address, or zero.</param>
    /// <param name="amount">The number of handles to write.</param>
    /// <param name="firstHandle">The first handle value.</param>
    private static void WriteHandles(IntPtr handles, int amount, int firstHandle)
    {
        for (var index = 0; index < amount && handles != IntPtr.Zero; index++)
        {
            Marshal.WriteIntPtr(handles, index * IntPtr.Size, new(firstHandle + index));
        }
    }
}
