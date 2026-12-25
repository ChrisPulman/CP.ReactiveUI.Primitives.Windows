// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using System.Drawing;
using CP.ReactiveUI.Primitives.Windows.Native.Shell.Enums;
using CP.ReactiveUI.Primitives.Windows.Native.Shell.Structs;
using CP.ReactiveUI.Primitives.Windows.Native.UserInterface;
using CP.ReactiveUI.Primitives.Windows.Native.UserInterface.Structs;
using FormBorderStyle = System.Windows.Forms.FormBorderStyle;
using FormStartPosition = System.Windows.Forms.FormStartPosition;
#if REACTIVE_TEST_SHIM
using CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Taskbar;
#else
using CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Taskbar;
#endif

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies the native calls of an app bar with real and with missing windows.</summary>
public sealed class AppBarNativeTests
{
    /// <summary>A handle that no window has.</summary>
    private const int MissingWindow = 0x7FFFFFF0;

    /// <summary>Verifies the operations call Windows.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Native_Operations_AreNativeCallsAsync()
    {
        var operations = AppBarOperations.Native;

        await Assert.That(operations.Send).IsEqualTo(AppBarNative.Send);
        await Assert.That(operations.GetDisplay).IsEqualTo(AppBarNative.GetDisplay);
        await Assert.That(operations.IsTopmost).IsEqualTo(AppBarNative.IsTopmost);
        await Assert.That(operations.Move).IsEqualTo(AppBarNative.Move);
        await Assert.That(operations.SetOrder).IsEqualTo(AppBarNative.SetOrder);
        await Assert.That(operations.AllowMessage).IsEqualTo(TaskbarCreatedMessage.Allow);
    }

    /// <summary>Verifies the answer and the bounds of the taskbar.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Send_Answer_IsReturnedAsync()
    {
        NativeRect free = new(One, Two, Three, Four);
        using var scope = Shell32Api.OverrideAppBarMessageOperationForTesting(
            (AppBarMessages message, ref AppBarData.NativeAppBarData data) =>
            {
                data = new(data.WindowHandle, data.CallbackMessageIdentifier, data.Edge, free, Zero);
                return (IntPtr)(int)message;
            });

        await Assert.That(AppBarNative.Send(AppBarMessages.New, AppBarData.Create())).IsEqualTo((false, free));
        await Assert.That(AppBarNative.Send(AppBarMessages.QueryPosition, AppBarData.Create())).IsEqualTo((true, free));
    }

    /// <summary>Verifies the order and the bounds of a real window.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Window_OrderAndBounds_ChangeAsync()
    {
        using var form = new Form { FormBorderStyle = FormBorderStyle.None, ShowInTaskbar = false, StartPosition = FormStartPosition.Manual };
        var window = form.Handle;
        await Assert.That(AppBarNative.IsTopmost(window)).IsFalse();

        AppBarNative.SetOrder(window, AppBarNative.Topmost);
        await Assert.That(AppBarNative.IsTopmost(window)).IsTrue();

        AppBarNative.SetOrder(window, AppBarNative.Bottom);
        AppBarNative.SetOrder(window, AppBarNative.Top);
        AppBarNative.Move(window, new(Ten, Twenty, ThreeHundred, Hundred));
        await Assert.That(form.Bounds).IsEqualTo(new(Ten, Twenty, ThreeHundred, Hundred));
        await Assert.That(AppBarNative.GetDisplay(window)!.Value.Width).IsGreaterThan(Zero);
    }

    /// <summary>Verifies a window that moves stays below another one until it is brought to the top.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Move_LowerWindow_KeepsOrderAsync()
    {
        using var lower = new Form();
        using var upper = new Form();
        AppBarNative.SetOrder(lower.Handle, AppBarNative.Top);
        AppBarNative.SetOrder(upper.Handle, AppBarNative.Top);

        AppBarNative.Move(lower.Handle, new(Ten, Twenty, ThreeHundred, Hundred));
        await Assert.That(IsBelow(lower.Handle, upper.Handle)).IsTrue();

        AppBarNative.SetOrder(lower.Handle, AppBarNative.Top);
        await Assert.That(IsBelow(lower.Handle, upper.Handle)).IsFalse();
        await Assert.That(lower.Bounds).IsEqualTo(new(Ten, Twenty, ThreeHundred, Hundred));
    }

    /// <summary>Verifies a missing window changes nothing, and a missing display is reported.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task MissingWindow_HasNoEffectAsync()
    {
        var window = (IntPtr)MissingWindow;
        await Assert.That(AppBarNative.IsTopmost(window)).IsFalse();
        await Assert.That(() =>
        {
            AppBarNative.SetOrder(window, AppBarNative.Top);
            AppBarNative.Move(window, NativeRect.Empty);
        }).ThrowsNothing();

        using var scope = User32Api.OverrideOperationsForTesting(new() { GetMonitorInfo = static (IntPtr _, ref MonitorInfoEx _) => false });
        await Assert.That(AppBarNative.GetDisplay(window)).IsNull();
    }

    /// <summary>Checks whether a window is somewhere below another one.</summary>
    /// <param name="window">The window.</param>
    /// <param name="upper">The other window.</param>
    /// <returns><see langword="true"/> when the window is below the other one.</returns>
    private static bool IsBelow(IntPtr window, IntPtr upper)
    {
        var next = upper;
        while (next != IntPtr.Zero && next != window)
        {
            next = User32Api.GetWindow(next, GetWindowCommands.GW_HWNDNEXT);
        }

        return next == window;
    }
}
