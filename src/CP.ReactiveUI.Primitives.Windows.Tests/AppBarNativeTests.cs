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

    /// <summary>
    /// Verifies a visible window becomes topmost, and ends that at the bottom. The top is no topmost place. Windows can refuse it to a process
    /// in the background, so the test does not check which windows are below.
    /// </summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SetOrder_VisibleWindow_ChangesTopmostStateAsync()
    {
        using var form = CreateForm();
        var bounds = form.Bounds;
        await Assert.That(AppBarNative.IsTopmost(form.Handle)).IsFalse();

        AppBarNative.SetOrder(form.Handle, AppBarNative.Topmost);
        await Assert.That(AppBarNative.IsTopmost(form.Handle)).IsTrue();

        AppBarNative.SetOrder(form.Handle, AppBarNative.Bottom);
        await Assert.That(AppBarNative.IsTopmost(form.Handle)).IsFalse();

        AppBarNative.SetOrder(form.Handle, AppBarNative.Top);
        await Assert.That(AppBarNative.IsTopmost(form.Handle)).IsFalse();
        await Assert.That(form.Bounds).IsEqualTo(bounds);
    }

    /// <summary>Verifies the bottom is below another window, which needs no rights, and that a window that moves stays there.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Move_WindowAtTheBottom_KeepsOrderAsync()
    {
        using var first = CreateForm();
        using var second = CreateForm();
        AppBarNative.SetOrder(first.Handle, AppBarNative.Bottom);
        AppBarNative.SetOrder(second.Handle, AppBarNative.Bottom);
        await Assert.That(IsBelow(second.Handle, first.Handle)).IsTrue();

        AppBarNative.SetOrder(first.Handle, AppBarNative.Bottom);
        await Assert.That(IsBelow(first.Handle, second.Handle)).IsTrue();

        AppBarNative.Move(first.Handle, new(Ten, Twenty, ThreeHundred, Hundred));
        await Assert.That(IsBelow(first.Handle, second.Handle)).IsTrue();
        await Assert.That(first.Bounds).IsEqualTo(new(Ten, Twenty, ThreeHundred, Hundred));
        await Assert.That(AppBarNative.GetDisplay(first.Handle)!.Value.Width).IsGreaterThan(Zero);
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

    /// <summary>
    /// Creates and shows a form. Windows can ignore the order of a form that was never shown. The form has a taskbar button, because a form
    /// without one has a hidden owner, which takes part in the order.
    /// </summary>
    /// <returns>The form.</returns>
    private static Form CreateForm()
    {
        var form = new Form { FormBorderStyle = FormBorderStyle.None, StartPosition = FormStartPosition.Manual };
        form.Show();
        return form;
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
