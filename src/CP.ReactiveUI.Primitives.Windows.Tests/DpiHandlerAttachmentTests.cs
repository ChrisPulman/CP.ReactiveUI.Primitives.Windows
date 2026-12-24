// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Forms;
using System.Windows.Interop;

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Tests for DPI handlers that are attached to real forms, menus and windows.</summary>
public sealed class DpiHandlerAttachmentTests
{
    /// <summary>The time a window gets to handle a message.</summary>
    private const uint MessageTimeoutMilliseconds = 5000U;

    /// <summary>The offset of the vertical DPI in a DPI-changed message.</summary>
    private const int VerticalDpiShift = 16;

    /// <summary>Verifies DPI-aware behavior keeps working when the form recreates its handle, and ends with the form.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DpiAwareBehavior_FollowsRecreatedHandleAsync()
    {
        var previousPositionOperation = DpiHandler.ExchangeWindowPositionOperation(static (_, _, _, _, _, _, _) => true);
        try
        {
            var threadContext = NativeDpiMethods.GetThreadDpiAwarenessContext();
            var form = new Form();
            var createdHandles = Zero;
            form.HandleCreated += (_, _) => createdHandles++;
            using var behavior = form.AttachDpiAwareBehavior();
            var observer = new CoreInteropCoverageTests.RecordingObserver<DpiChangeInfo>();
            using var subscription = behavior.DpiHandler.ObserveDpiChanges().Subscribe(observer);

            await Assert.That(NativeDpiMethods.GetThreadDpiAwarenessContext()).IsEqualTo(threadContext);

            form.ShowInTaskbar = false;
            SendDpiChanged(form.Handle, OneHundredFiftySix);

            await Assert.That(createdHandles).IsEqualTo(Two);
            await Assert.That(behavior.DpiHandler.CurrentDpi).IsEqualTo(OneHundredFiftySix);
            await Assert.That(observer.Values[observer.Values.Count - One].NewDpi).IsEqualTo(OneHundredFiftySix);
            await Assert.That(observer.Completed).IsFalse();

            form.Dispose();

            await Assert.That(observer.Completed).IsTrue();
            await Assert.That(NativeDpiMethods.GetThreadDpiAwarenessContext()).IsEqualTo(threadContext);
        }
        finally
        {
            _ = DpiHandler.ExchangeWindowPositionOperation(previousPositionOperation);
        }
    }

    /// <summary>Verifies a handler attached to a form reads the DPI of every handle and ends with the form.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task FormHandler_IgnoresHandleDestructionUntilFormIsDisposedAsync()
    {
        var api = new RecordingDpiApi { WindowDpi = OneHundredTwenty };
        using var installed = api.Install();
        using var messages = new ManualObservable<WindowMessageInfo>();
        var previousSource = FormsDpiExtensions.ExchangeWindowMessageSource(_ => messages);
        try
        {
            var form = new Form();
            using var handler = form.AttachDpiHandler();
            var observer = new CoreInteropCoverageTests.RecordingObserver<DpiChangeInfo>();
            using var subscription = handler.ObserveDpiChanges().Subscribe(observer);

            await Assert.That(api.OpenedScopes).IsEqualTo(One);

            _ = form.Handle;

            await Assert.That(handler.CurrentDpi).IsEqualTo(OneHundredTwenty);
            await Assert.That(api.ClosedScopes).IsEqualTo(One);

            messages.OnNext(WindowMessageInfo.Create(form.Handle.ToInt64(), (int)WindowsMessages.WM_DESTROY, 0L, 0L));
            await Assert.That(observer.Completed).IsFalse();

            form.Dispose();
            await Assert.That(observer.Completed).IsTrue();
            await Assert.That(observer.Values.Count).IsEqualTo(One);
        }
        finally
        {
            _ = FormsDpiExtensions.ExchangeWindowMessageSource(previousSource);
        }
    }

    /// <summary>Verifies the thread context is left alone when the target already has a handle.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ExistingHandles_DoNotChangeThreadContextAsync()
    {
        var api = new RecordingDpiApi();
        using var installed = api.Install();
        using var form = new Form();
        using var contextMenuStrip = new ContextMenuStrip();
        var window = new System.Windows.Window();
        _ = form.Handle;
        _ = contextMenuStrip.Handle;
        _ = new WindowInteropHelper(window).EnsureHandle();

        using (form.AttachDpiHandler())
        using (contextMenuStrip.AttachDpiHandler())
        using (window.AttachDpiHandler())
        {
            await Assert.That(api.OpenedScopes).IsEqualTo(Zero);
        }

        using (var behavior = form.AttachDpiAwareBehavior())
        {
            await Assert.That(behavior.DpiHandler.CurrentDpi).IsEqualTo(api.WindowDpi);
            await Assert.That(api.OpenedScopes).IsEqualTo(Zero);
        }

        window.Close();
    }

    /// <summary>Verifies a handler cannot be attached to a missing or disposed target, and that the thread context is not changed.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task AttachDpiHandler_RejectsUnusableTargetsAsync()
    {
        var api = new RecordingDpiApi();
        using var installed = api.Install();
        var disposedForm = new Form();
        disposedForm.Dispose();

        await Assert.That(static () => _ = ((ContextMenuStrip)null).AttachDpiHandler()).Throws<ArgumentNullException>();
        await Assert.That(static () => _ = ((Form)null).AttachDpiHandler()).Throws<ArgumentNullException>();
        await Assert.That(static () => _ = ((System.Windows.Window)null).AttachDpiHandler()).Throws<ArgumentNullException>();
        await Assert.That(static () => _ = ((Form)null).AttachDpiAwareBehavior()).Throws<ArgumentNullException>();
        await Assert.That(() => _ = disposedForm.AttachDpiHandler()).Throws<ObjectDisposedException>();
        await Assert.That(api.OpenedScopes).IsEqualTo(Zero);
    }

    /// <summary>Sends a DPI-changed message to a window.</summary>
    /// <param name="windowHandle">The window that receives the message.</param>
    /// <param name="dpi">The new DPI.</param>
    private static void SendDpiChanged(IntPtr windowHandle, int dpi)
    {
        var rectanglePointer = Marshal.AllocHGlobal(NativeRect.SizeOf);
        try
        {
            Marshal.StructureToPtr(new NativeRect(Ten, Twenty, ThreeHundred, TwoHundred), rectanglePointer, false);
            _ = User32Api.TrySendMessage(
                windowHandle,
                WindowsMessages.WM_DPICHANGED,
                new(dpi | (dpi << VerticalDpiShift)),
                rectanglePointer,
                MessageTimeoutMilliseconds,
                out _);
        }
        finally
        {
            Marshal.FreeHGlobal(rectanglePointer);
        }
    }
}
