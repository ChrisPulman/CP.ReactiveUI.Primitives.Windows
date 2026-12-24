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

    /// <summary>The accepted difference between two scales.</summary>
    private const double ScaleTolerance = 0.001D;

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

    /// <summary>
    /// Verifies the thread has its own context back as soon as a handler is attached, although Windows undoes a context that is
    /// restored by the window procedure of the new handle.
    /// </summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task AttachDpiHandler_LeavesTheThreadContextUnchangedAsync()
    {
        using var form = new Form();
        using var contextMenuStrip = new ContextMenuStrip();
        var window = new System.Windows.Window();
        var formContexts = ReadContextsOfSystemAwareThread(form.AttachDpiHandler);
        var menuContexts = ReadContextsOfSystemAwareThread(contextMenuStrip.AttachDpiHandler);
        var windowContexts = ReadContextsOfSystemAwareThread(window.AttachDpiHandler);
        var windowContext = NativeDpiMethods.GetWindowDpiAwarenessContext(new WindowInteropHelper(window).Handle);
        window.Close();

        DpiAwarenessContext[] unchanged = [DpiAwarenessContext.SystemAware, DpiAwarenessContext.SystemAware];
        await Assert.That(form.IsHandleCreated).IsTrue();
        await Assert.That(contextMenuStrip.IsHandleCreated).IsTrue();
        await Assert.That(formContexts).IsEquivalentTo(unchanged);
        await Assert.That(menuContexts).IsEquivalentTo(unchanged);
        await Assert.That(windowContexts).IsEquivalentTo(unchanged);
        await Assert.That(windowContext is DpiAwarenessContext.PerMonitorAwareV2 or DpiAwarenessContext.PerMonitorAware).IsTrue();
    }

    /// <summary>Verifies the content of a WPF window is scaled once, because WPF follows the DPI of the window itself.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task AttachDpiHandler_ScalesWpfContentOnceAsync()
    {
        var content = new System.Windows.Controls.Border();
        var window = CreateWpfWindow(content);
        using var dpiHandler = window.AttachDpiHandler();
        window.Show();
        var doubledScale = ReadContentScale(window, content, OneHundredNinetyTwo);
        var defaultScale = ReadContentScale(window, content, DpiCalculator.DefaultScreenDpi);
        var increasedScale = ReadContentScale(window, content, OneHundredTwenty);
        window.Close();

        await Assert.That(doubledScale).IsEqualTo(OneHundredNinetyTwo / (double)DpiCalculator.DefaultScreenDpi).Within(ScaleTolerance);
        await Assert.That(defaultScale).IsEqualTo((double)One).Within(ScaleTolerance);
        await Assert.That(increasedScale).IsEqualTo(OneHundredTwenty / (double)DpiCalculator.DefaultScreenDpi).Within(ScaleTolerance);
    }

    /// <summary>
    /// Verifies the content of a WPF window that does not follow the DPI stays scaled when an image in it is measured for the first time,
    /// although the image then raises an event that reaches the window like a DPI change of the window.
    /// </summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task AttachedHandler_KeepsWpfScaleWhenAnImageReportsItsDpiAsync()
    {
        using var api = new RecordingDpiApi { WindowDpi = OneHundredNinetyTwo }.Install();
        using var messages = new ManualObservable<WindowMessageInfo>();
        using var dpiHandler = new DpiHandler(needsListenerWorkaround: false);
        var image = new System.Windows.Controls.Image { Source = new System.Windows.Media.DrawingImage() };
        var window = CreateWpfWindow(new System.Windows.Controls.Border { Child = image });
        var reports = Zero;
        var scales = new List<double>();
        window.DpiChanged += (_, _) => reports++;
        WindowDpiExtensions.AttachDpiHandlerCore(window, dpiHandler, messages, (_, scale) => scales.Add(scale));

        messages.OnNext(WindowMessageInfo.Create(Ten, (int)WindowsMessages.WM_CREATE, 0L, 0L));
        image.Measure(new(Ten, Ten));
        window.Close();

        await Assert.That(reports).IsEqualTo(One);
        await Assert.That(scales.Count).IsEqualTo(One);
        await Assert.That(scales[Zero]).IsEqualTo((double)Two);
    }

    /// <summary>Verifies a handler that ends before or while it is attached does not stay connected to the messages of a WPF window.</summary>
    /// <param name="isDisposed">A value indicating whether the handler ends before. Otherwise the first message destroys the window.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task AttachedHandler_ThatEnded_LeavesTheWpfWindowAsync(bool isDisposed)
    {
        using var api = new RecordingDpiApi { WindowDpi = OneHundredNinetyTwo }.Install();
        using var messages = new ManualObservable<WindowMessageInfo>(
            WindowMessageInfo.Create(Ten, (int)WindowsMessages.WM_DESTROY, 0L, 0L),
            emitInitial: !isDisposed);
        var dpiHandler = new DpiHandler(needsListenerWorkaround: false);
        var window = new System.Windows.Window();
        var scales = new List<double>();
        if (isDisposed)
        {
            dpiHandler.Dispose();
        }

        WindowDpiExtensions.AttachDpiHandlerCore(window, dpiHandler, messages, (_, scale) => scales.Add(scale));
        messages.OnNext(WindowMessageInfo.Create(Ten, (int)WindowsMessages.WM_CREATE, 0L, 0L));
        window.Close();

        await Assert.That(messages.HasObservers).IsFalse();
        await Assert.That(scales).IsEmpty();
    }

    /// <summary>Verifies a disposed handler leaves the layout transform of a WPF window alone when the DPI changes.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DisposedHandler_KeepsWpfLayoutTransformAsync()
    {
        var content = new System.Windows.Controls.Border();
        var window = CreateWpfWindow(content);
        using (window.AttachDpiHandler())
        {
            window.Show();
        }

        window.UpdateLayoutTransform(OneAndHalfDouble);
        _ = ReadContentScale(window, content, OneHundredNinetyTwo);
        var layoutScale = ReadLayoutScale(window, content);
        window.Close();

        await Assert.That(layoutScale).IsEqualTo(OneAndHalfDouble).Within(ScaleTolerance);
    }

    /// <summary>Verifies that the thread context changes back and the handler ends when the window cannot get a handle.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task AttachDpiHandler_ClosedWindow_RestoresTheThreadContextAsync()
    {
        var api = new RecordingDpiApi();
        using var installed = api.Install();
        using var messages = new ManualObservable<WindowMessageInfo>();
        var previousSource = WindowDpiExtensions.ExchangeWindowMessageSource(_ => messages);
        try
        {
            var window = new System.Windows.Window();
            window.Close();

            await Assert.That(() => _ = window.AttachDpiHandler()).Throws<InvalidOperationException>();
            await Assert.That(api.OpenedScopes).IsEqualTo(One);
            await Assert.That(api.ClosedScopes).IsEqualTo(One);
            await Assert.That(messages.HasObservers).IsFalse();
        }
        finally
        {
            _ = WindowDpiExtensions.ExchangeWindowMessageSource(previousSource);
        }
    }

    /// <summary>Verifies a menu handler stays connected when the menu recreates its handle, and ends with the menu.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ContextMenuHandler_FollowsRecreatedHandleAsync()
    {
        var contextMenuStrip = new RecreatedContextMenuStrip();
        using var handler = contextMenuStrip.AttachDpiHandler();
        var observer = new CoreInteropCoverageTests.RecordingObserver<DpiChangeInfo>();
        using var subscription = handler.ObserveDpiChanges().Subscribe(observer);

        contextMenuStrip.Recreate();

        await Assert.That(contextMenuStrip.IsHandleCreated).IsTrue();
        await Assert.That(observer.Completed).IsFalse();

        contextMenuStrip.Dispose();

        await Assert.That(observer.Completed).IsTrue();
    }

    /// <summary>Verifies the thread context changes back when a form behavior is disposed while its form creates the handle.</summary>
    /// <param name="isAware">A value indicating whether the DPI-aware behavior is tested instead of the unaware one.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task FormBehaviorDisposedDuringHandleCreation_RestoresTheThreadContextAsync(bool isAware)
    {
        using var form = new RecreatedForm();
        Func<Form, (IDisposable Behavior, Action EnsureHandleCreated)> attach = isAware
            ? static target =>
            {
                var behavior = target.AttachDpiAwareBehavior();
                return (behavior, behavior.EnsureHandleCreated);
            }
            : static target =>
            {
                var behavior = target.AttachDpiUnawareBehavior();
                return (behavior, behavior.EnsureHandleCreated);
            };

        var context = ReadContextAfterDisposalInHandleCreated(form, attach);

        await Assert.That(form.IsHandleCreated).IsTrue();
        await Assert.That(context).IsEqualTo(DpiAwarenessContext.SystemAware);
    }

#if NET
    /// <summary>Verifies a form that is constructed in a per-monitor scope creates each of its handles in that context.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task FormConstructedInPerMonitorScope_KeepsTheContextWhenHandleIsRecreatedAsync()
    {
        var contexts = ReadRecreatedFormContexts();

        await Assert.That(contexts[Zero] is DpiAwarenessContext.PerMonitorAwareV2 or DpiAwarenessContext.PerMonitorAware).IsTrue();
        await Assert.That(contexts[One]).IsEqualTo(contexts[Zero]);
        await Assert.That(contexts[Two]).IsEqualTo(DpiAwarenessContext.SystemAware);
    }

#endif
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

    /// <summary>Reads the context of a system-aware thread after a handler was attached and after it was disposed.</summary>
    /// <param name="attach">Attaches the handler.</param>
    /// <returns>The two contexts.</returns>
    private static DpiAwarenessContext[] ReadContextsOfSystemAwareThread(Func<DpiHandler> attach)
    {
        using var scope = NativeDpiMethods.ScopedThreadDpiAwarenessContext(DpiAwarenessContext.SystemAware);
        DpiAwarenessContext attachedContext;
        using (attach())
        {
            attachedContext = NativeDpiMethods.GetThreadDpiAwarenessContext();
        }

        return [attachedContext, NativeDpiMethods.GetThreadDpiAwarenessContext()];
    }

    /// <summary>Reads the context of a system-aware thread after a behavior was disposed by a handler of the new form handle.</summary>
    /// <param name="form">The form.</param>
    /// <param name="attach">Attaches the behavior and returns its method that creates a missing handle.</param>
    /// <returns>The context of the thread.</returns>
    private static DpiAwarenessContext ReadContextAfterDisposalInHandleCreated(
        RecreatedForm form,
        Func<Form, (IDisposable Behavior, Action EnsureHandleCreated)> attach)
    {
        using var scope = NativeDpiMethods.ScopedThreadDpiAwarenessContext(DpiAwarenessContext.SystemAware);
        var (behavior, ensureHandleCreated) = attach(form);
        form.RemoveHandle();
        form.HandleCreated += (_, _) => behavior.Dispose();
        ensureHandleCreated();
        return NativeDpiMethods.GetThreadDpiAwarenessContext();
    }

#if NET
    /// <summary>Constructs a form in a per-monitor scope of a system-aware thread and recreates its handle outside of that scope.</summary>
    /// <returns>The context of the first handle, of the recreated handle and of the thread.</returns>
    private static DpiAwarenessContext[] ReadRecreatedFormContexts()
    {
        using var scope = NativeDpiMethods.ScopedThreadDpiAwarenessContext(DpiAwarenessContext.SystemAware);
        Form form;
        using (NativeDpiMethods.DefaultScopedThreadDpiAwarenessContext())
        {
            form = new();
        }

        using (form)
        using (form.AttachDpiAwareBehavior())
        {
            var firstContext = NativeDpiMethods.GetWindowDpiAwarenessContext(form.Handle);
            form.ShowInTaskbar = false;
            return [firstContext, NativeDpiMethods.GetWindowDpiAwarenessContext(form.Handle), NativeDpiMethods.GetThreadDpiAwarenessContext()];
        }
    }

#endif
    /// <summary>Creates a WPF window that does not take the focus when it is shown.</summary>
    /// <param name="content">The content of the window.</param>
    /// <returns>The window.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static System.Windows.Window CreateWpfWindow(System.Windows.FrameworkElement content) =>
        new() { Content = content, Height = TwoHundred, ShowActivated = false, ShowInTaskbar = false, Width = ThreeHundred };

    /// <summary>Reads how many device pixels one unit of the content of a WPF window covers after the DPI of the window changed.</summary>
    /// <param name="window">The window.</param>
    /// <param name="content">The content of the window.</param>
    /// <param name="dpi">The new DPI of the window.</param>
    /// <returns>The device pixels per unit.</returns>
    private static double ReadContentScale(System.Windows.Window window, System.Windows.FrameworkElement content, int dpi)
    {
        var windowHandle = new WindowInteropHelper(window).Handle;
        SendDpiChanged(windowHandle, dpi);
        window.UpdateLayout();
        var renderScale = HwndSource.FromHwnd(windowHandle).CompositionTarget.TransformToDevice.M11;
        return renderScale * ReadLayoutScale(window, content);
    }

    /// <summary>Reads how much the layout transform scales the content of a WPF window.</summary>
    /// <param name="window">The window.</param>
    /// <param name="content">The content of the window.</param>
    /// <returns>The scale of the content in the window.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static double ReadLayoutScale(System.Windows.Window window, System.Windows.FrameworkElement content) =>
        content.TransformToAncestor(window).TransformBounds(new(Zero, Zero, One, One)).Width;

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

    /// <summary>A form whose handle can be destroyed.</summary>
    private sealed class RecreatedForm : Form
    {
        /// <summary>Destroys the handle, so the form has to create another one.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal void RemoveHandle() => DestroyHandle();
    }

    /// <summary>A context menu whose handle can be recreated.</summary>
    private sealed class RecreatedContextMenuStrip : ContextMenuStrip
    {
        /// <summary>Replaces the handle.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal void Recreate() => RecreateHandle();
    }
}
