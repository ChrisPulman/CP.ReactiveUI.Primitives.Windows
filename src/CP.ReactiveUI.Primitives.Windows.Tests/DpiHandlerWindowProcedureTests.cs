// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Forms;
using System.Windows.Interop;

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Tests for a DPI handler that gets its messages from a window procedure of the application.</summary>
public sealed class DpiHandlerWindowProcedureTests
{
    /// <summary>The time a window gets to handle a message.</summary>
    private const uint MessageTimeoutMilliseconds = 5000U;

    /// <summary>The offset of the vertical DPI in a DPI-changed message.</summary>
    private const int VerticalDpiShift = 16;

    /// <summary>The style of a window without a border.</summary>
    private const int PopupWindowStyle = unchecked((int)0x80000000);

    /// <summary>The bounds that a DPI-changed message suggests.</summary>
    private static readonly NativeRect SuggestedBounds = new(Ten, Twenty, ThreeHundred, TwoHundred);

    /// <summary>
    /// Verifies a handler follows a window from its creation to its end through the window procedure of the application. The window is
    /// per-monitor aware on a thread that is not.
    /// </summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task OwnWindowProcedure_FollowsItsWindowAsync()
    {
        using var systemAwareThread = NativeDpiMethods.ScopedThreadDpiAwarenessContext(DpiAwarenessContext.SystemAware);
        using var handler = new DpiHandler();
        var observer = new CoreInteropCoverageTests.RecordingObserver<DpiChangeInfo>();
        using var subscription = handler.ObserveDpiChanges().Subscribe(observer);
        HandledWindow window = null;

        handler.CreatePerMonitorWindow(() => window = new(handler));
        var windowHandle = window.Handle;
        var windowContext = NativeDpiMethods.GetWindowDpiAwarenessContext(windowHandle);
        var createdDpi = handler.CurrentDpi;
        var windowDpi = NativeDpiMethods.GetDpi(windowHandle);
        var changedResult = SendDpiChanged(windowHandle, OneHundredFiftySix);
        var bounds = ReadBounds(windowHandle);
        window.DestroyHandle();

        await Assert.That(NativeDpiMethods.GetThreadDpiAwarenessContext()).IsEqualTo(DpiAwarenessContext.SystemAware);
        await Assert.That(windowHandle).IsNotEqualTo(IntPtr.Zero);
        await Assert.That(windowContext is DpiAwarenessContext.PerMonitorAwareV2 or DpiAwarenessContext.PerMonitorAware).IsTrue();
        await Assert.That(createdDpi).IsEqualTo(windowDpi);
        await Assert.That(changedResult).IsEqualTo(IntPtr.Zero);
        await Assert.That(bounds).IsEqualTo(SuggestedBounds);
        await Assert.That(handler.CurrentDpi).IsEqualTo(OneHundredFiftySix);
        await Assert.That(observer.Values.Count).IsEqualTo(Two);
        await Assert.That(observer.Values[One].NewDpi).IsEqualTo(OneHundredFiftySix);
        await Assert.That(observer.Completed).IsTrue();
    }

    /// <summary>Verifies a handler is a hook for a WPF window source. WPF then leaves the scale of the content to the application.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task HwndSourceHook_FollowsTheSourceAsync()
    {
        using var handler = new DpiHandler();
        var observer = new CoreInteropCoverageTests.RecordingObserver<DpiChangeInfo>();
        using var subscription = handler.ObserveDpiChanges().Subscribe(observer);
        var parameters = new HwndSourceParameters("DPI", Hundred, Hundred) { HwndSourceHook = handler.HandleWindowMessages, WindowStyle = PopupWindowStyle };
        HwndSource source = null;
        handler.CreatePerMonitorWindow(() => source = new(parameters));
        var createdDpi = handler.CurrentDpi;
        var createdScale = source.CompositionTarget.TransformToDevice.M11;

        var changedResult = SendDpiChanged(source.Handle, OneHundredFiftySix);
        var changedScale = source.CompositionTarget.TransformToDevice.M11;
        var bounds = ReadBounds(source.Handle);
        source.Dispose();

        await Assert.That(createdDpi).IsGreaterThan(Zero);
        await Assert.That(changedScale).IsEqualTo(createdScale);
        await Assert.That(changedResult).IsEqualTo(IntPtr.Zero);
        await Assert.That(bounds).IsEqualTo(SuggestedBounds);
        await Assert.That(observer.Values[observer.Values.Count - One].NewDpi).IsEqualTo(OneHundredFiftySix);
        await Assert.That(observer.Completed).IsTrue();
    }

    /// <summary>Verifies a handler ignores the messages that arrive after it was disposed or after its window was destroyed.</summary>
    /// <param name="isDestroyed">A value indicating whether the window is destroyed instead of the handler being disposed.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task EndedHandler_IgnoresMessagesAsync(bool isDestroyed)
    {
        var api = new RecordingDpiApi();
        using var installed = api.Install();
        var handler = new DpiHandler(needsListenerWorkaround: true);
        var observer = new CoreInteropCoverageTests.RecordingObserver<DpiChangeInfo>();
        using var subscription = handler.ObserveDpiChanges().Subscribe(observer);
        api.Report(handler, OneHundredTwenty);
        if (isDestroyed)
        {
            await Assert.That(handler.HandleWindowMessages(CreateMessage(WindowsMessages.WM_DESTROY))).IsFalse();
        }
        else
        {
            handler.Dispose();
        }

        api.WindowDpi = OneHundredNinetyTwo;
        var positionCalls = Zero;
        var previousPositionOperation = DpiHandler.ExchangeWindowPositionOperation((_, _, _, _, _, _, _) =>
        {
            positionCalls++;
            return true;
        });
        var isAnyHandled = false;
        try
        {
            WindowsMessages[] messages =
            [
                WindowsMessages.WM_NCCREATE,
                WindowsMessages.WM_CREATE,
                WindowsMessages.WM_SETICON,
                WindowsMessages.WM_SHOWWINDOW,
                WindowsMessages.WM_DPICHANGED,
                WindowsMessages.WM_DESTROY,
            ];
            foreach (var message in messages)
            {
                isAnyHandled |= handler.HandleWindowMessages(CreateMessage(message));
                _ = handler.HandleWindowMessages(new(One), (int)message, IntPtr.Zero, IntPtr.Zero, ref isAnyHandled);

                await Assert.That(handler.HandleContextMenuMessages(CreateMessage(message))).IsEqualTo(IntPtr.Zero);
            }
        }
        finally
        {
            _ = DpiHandler.ExchangeWindowPositionOperation(previousPositionOperation);
        }

        await Assert.That(isAnyHandled).IsFalse();
        await Assert.That(positionCalls).IsEqualTo(Zero);
        await Assert.That(handler.CurrentDpi).IsEqualTo(OneHundredTwenty);
        await Assert.That(observer.Values.Count).IsEqualTo(One);
        await Assert.That(observer.Completed).IsEqualTo(isDestroyed);
    }

    /// <summary>Verifies a handler that is disposed while its window moves handles the message and reports nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task HandlerDisposedByTheNewPosition_ReportsNoChangeAsync()
    {
        var handler = new DpiHandler();
        var observer = new CoreInteropCoverageTests.RecordingObserver<DpiChangeInfo>();
        using var subscription = handler.ObserveDpiChanges().Subscribe(observer);
        var previousPositionOperation = DpiHandler.ExchangeWindowPositionOperation((_, _, _, _, _, _, _) =>
        {
            handler.Dispose();
            return true;
        });
        bool isHandled;
        try
        {
            isHandled = WithDpiChange(
                OneHundredNinetyTwo,
                (wordParameter, longParameter) => handler.HandleWindowMessages(
                    WindowMessageInfo.Create(One, (int)WindowsMessages.WM_DPICHANGED, wordParameter.ToInt64(), longParameter.ToInt64())));
        }
        finally
        {
            _ = DpiHandler.ExchangeWindowPositionOperation(previousPositionOperation);
        }

        await Assert.That(isHandled).IsTrue();
        await Assert.That(handler.CurrentDpi).IsEqualTo(Zero);
        await Assert.That(observer.Values).IsEmpty();
    }

    /// <summary>Verifies the DPI of a change that starts while the window moves stays the current one, because it is the newest.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DpiChangeDuringTheMove_StaysCurrentAsync()
    {
        using var handler = new DpiHandler();
        var observer = new CoreInteropCoverageTests.RecordingObserver<DpiChangeInfo>();
        using var subscription = handler.ObserveDpiChanges().Subscribe(observer);
        Func<IntPtr, IntPtr, bool> sendToHandler = (wordParameter, longParameter) => handler.HandleWindowMessages(
            WindowMessageInfo.Create(One, (int)WindowsMessages.WM_DPICHANGED, wordParameter.ToInt64(), longParameter.ToInt64()));
        var isNestedHandled = false;
        var moves = Zero;
        var previousPositionOperation = DpiHandler.ExchangeWindowPositionOperation((_, _, _, _, _, _, _) =>
        {
            moves++;
            isNestedHandled = moves != One || WithDpiChange(OneHundredTwenty, sendToHandler);
            return true;
        });
        bool isHandled;
        try
        {
            isHandled = WithDpiChange(OneHundredNinetyTwo, sendToHandler);
        }
        finally
        {
            _ = DpiHandler.ExchangeWindowPositionOperation(previousPositionOperation);
        }

        await Assert.That(isHandled).IsTrue();
        await Assert.That(isNestedHandled).IsTrue();
        await Assert.That(moves).IsEqualTo(Two);
        await Assert.That(handler.CurrentDpi).IsEqualTo(OneHundredTwenty);
        await Assert.That(observer.Values.Count).IsEqualTo(One);
        await Assert.That(observer.Values[Zero].NewDpi).IsEqualTo(OneHundredTwenty);
    }

    /// <summary>Verifies the end of the window ends the handler, also when an observer throws at the completion.</summary>
    /// <param name="isMenu">A value indicating whether the handler follows a context menu.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task FailedCompletion_EndsTheHandlerAsync(bool isMenu)
    {
        var api = new RecordingDpiApi();
        using var installed = api.Install();
        using var handler = new DpiHandler { MessageHandler = api.DefaultScopedThreadDpiAwarenessContext() };
        using var subscription = handler.ObserveDpiChanges().Subscribe(
            static _ => { },
            static _ => { },
            static () => throw new InvalidOperationException());
        var destroy = CreateMessage(WindowsMessages.WM_DESTROY);
        Action end = isMenu ? () => _ = handler.HandleContextMenuMessages(destroy) : () => _ = handler.HandleWindowMessages(destroy);

        await Assert.That(end).Throws<InvalidOperationException>();
        api.Report(handler, OneHundredTwenty);

        await Assert.That(api.ClosedScopes).IsEqualTo(One);
        await Assert.That(handler.CurrentDpi).IsEqualTo(Zero);
    }

    /// <summary>Verifies an observer can dispose the handler during a notification, and that all observers still get the change.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task HandlerDisposedByAnObserver_NotifiesTheOtherObserversAsync()
    {
        var api = new RecordingDpiApi();
        using var installed = api.Install();
        var handler = new DpiHandler();
        var observer = new CoreInteropCoverageTests.RecordingObserver<DpiChangeInfo>();
        using var disposing = handler.ObserveDpiChanges().Subscribe(_ => handler.Dispose());
        using var subscription = handler.ObserveDpiChanges().Subscribe(observer);

        api.Report(handler, OneHundredTwenty);
        api.Report(handler, OneHundredNinetyTwo);

        await Assert.That(observer.Values.Count).IsEqualTo(One);
        await Assert.That(handler.CurrentDpi).IsEqualTo(OneHundredTwenty);
    }

    /// <summary>Verifies an exception of an observer reaches the window procedure while the handler is in use.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task FailedObserver_ReachesTheWindowProcedureAsync()
    {
        var api = new RecordingDpiApi();
        using var installed = api.Install();
        using var handler = new DpiHandler();
        using var subscription = handler.ObserveDpiChanges().Subscribe(static _ => throw new ObjectDisposedException("bitmap"));

        await Assert.That(() => handler.HandleWindowMessages(CreateMessage(WindowsMessages.WM_CREATE))).Throws<ObjectDisposedException>();
        await Assert.That(handler.CurrentDpi).IsEqualTo(api.WindowDpi);
    }

    /// <summary>Verifies the window is created in a per-monitor context that ends with the call, also when the creation fails.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task CreatePerMonitorWindow_ChangesTheContextDuringTheCallAsync()
    {
        var api = new RecordingDpiApi();
        using var installed = api.Install();
        using var handler = new DpiHandler();
        List<(int Opened, int Closed)> scopes = [];

        handler.CreatePerMonitorWindow(() => scopes.Add((api.OpenedScopes, api.ClosedScopes)));

        await Assert.That(scopes).IsEquivalentTo([(One, Zero)]);
        await Assert.That(api.ClosedScopes).IsEqualTo(One);

        await Assert.That(() => handler.CreatePerMonitorWindow(static () => throw new InvalidOperationException())).Throws<InvalidOperationException>();
        await Assert.That(api.ClosedScopes).IsEqualTo(Two);

        await Assert.That(() => handler.CreatePerMonitorWindow(() => scopes.Add((api.OpenedScopes, api.ClosedScopes)))).Throws<ObjectDisposedException>();
        await Assert.That(scopes.Count).IsEqualTo(One);
        await Assert.That(api.OpenedScopes).IsEqualTo(Two);
    }

    /// <summary>Verifies missing arguments are rejected and leave the handler in use.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task MissingArguments_AreRejectedAsync()
    {
        var api = new RecordingDpiApi();
        using var installed = api.Install();
        using var handler = new DpiHandler();

        await Assert.That(() => handler.HandleWindowMessages(null)).Throws<ArgumentNullException>();
        await Assert.That(() => handler.HandleContextMenuMessages(null)).Throws<ArgumentNullException>();
        await Assert.That(() => handler.CreatePerMonitorWindow(null)).Throws<ArgumentNullException>();

        api.Report(handler, OneHundredTwenty);

        await Assert.That(handler.CurrentDpi).IsEqualTo(OneHundredTwenty);
        await Assert.That(api.OpenedScopes).IsEqualTo(Zero);
    }

    /// <summary>Creates a message without parameters.</summary>
    /// <param name="message">The Windows message.</param>
    /// <returns>The window message.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static WindowMessageInfo CreateMessage(WindowsMessages message) => WindowMessageInfo.Create(One, (int)message, 0L, 0L);

    /// <summary>Reads the bounds of a window in the pixels of its monitor.</summary>
    /// <param name="windowHandle">The window.</param>
    /// <returns>The bounds.</returns>
    private static NativeRect ReadBounds(IntPtr windowHandle)
    {
        using var scope = NativeDpiMethods.DefaultScopedThreadDpiAwarenessContext();
        var windowInfo = WindowInfo.Create();
        _ = User32Api.GetWindowInfo(windowHandle, ref windowInfo);
        return windowInfo.Bounds;
    }

    /// <summary>Sends a DPI-changed message to a window.</summary>
    /// <param name="windowHandle">The window that receives the message.</param>
    /// <param name="dpi">The new DPI.</param>
    /// <returns>The result of the window procedure.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static IntPtr SendDpiChanged(IntPtr windowHandle, int dpi) => WithDpiChange(
        dpi,
        (wordParameter, longParameter) =>
            User32Api.TrySendMessage(windowHandle, WindowsMessages.WM_DPICHANGED, wordParameter, longParameter, MessageTimeoutMilliseconds, out var result)
                ? result
                : throw new TimeoutException());

    /// <summary>Calls a function with the parameters of a DPI-changed message.</summary>
    /// <typeparam name="T">The type of the result.</typeparam>
    /// <param name="dpi">The new DPI.</param>
    /// <param name="handle">Handles the word parameter and the long parameter.</param>
    /// <returns>The result of the function.</returns>
    private static T WithDpiChange<T>(int dpi, Func<IntPtr, IntPtr, T> handle)
    {
        var rectanglePointer = Marshal.AllocHGlobal(NativeRect.SizeOf);
        try
        {
            Marshal.StructureToPtr(SuggestedBounds, rectanglePointer, false);
            return handle(new(dpi | (dpi << VerticalDpiShift)), rectanglePointer);
        }
        finally
        {
            Marshal.FreeHGlobal(rectanglePointer);
        }
    }

    /// <summary>A window whose own procedure passes the messages to a DPI handler.</summary>
    private sealed class HandledWindow : NativeWindow
    {
        /// <summary>The DPI handler.</summary>
        private readonly DpiHandler _handler;

        /// <summary>Initializes a new instance of the <see cref="HandledWindow" /> class and creates its handle.</summary>
        /// <param name="handler">The DPI handler.</param>
        internal HandledWindow(DpiHandler handler)
        {
            _handler = handler;
            CreateHandle(new() { Caption = "DPI", Height = Hundred, Style = PopupWindowStyle, Width = Hundred });
        }

        /// <inheritdoc />
        protected override void WndProc(ref Message m)
        {
            if (_handler.HandleWindowMessages(WindowMessageInfo.Create(m.HWnd.ToInt64(), m.Msg, m.WParam.ToInt64(), m.LParam.ToInt64())))
            {
                m.Result = IntPtr.Zero;
                return;
            }

            base.WndProc(ref m);
        }
    }
}
