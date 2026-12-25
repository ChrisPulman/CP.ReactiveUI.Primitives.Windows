// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using Windows.Win32.UI.WindowsAndMessaging;
#if REACTIVE_TEST_SHIM
using CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Notifications;
#else
using CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Notifications;
#endif

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies the native functions for notification icons.</summary>
#if NETFRAMEWORK
public sealed class NotificationIconNativeTests
#else
public sealed partial class NotificationIconNativeTests
#endif
{
    /// <summary>A handle that belongs to no window.</summary>
    private const int MissingWindow = 0x7FFFFFF0;

    /// <summary>The number of an icon.</summary>
    private const int Id = 5;

    /// <summary>The time in milliseconds after which a menu that stays open fails the test.</summary>
    private const int MenuTimeout = 30_000;

    /// <summary>The time in milliseconds between two attempts to use a menu.</summary>
    private const int MenuInterval = 200;

    /// <summary>Verifies the taskbar refuses to change an icon that does not exist.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Notify_UnknownIcon_IsRefusedAsync() =>
        await Assert.That(NotificationIconNative.Notify(NotificationIconNative.Modify, CreateRequest())).IsFalse();

    /// <summary>Verifies an icon that does not exist has no position.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task GetBounds_UnknownIcon_FailsAsync()
    {
        var (status, bounds) = NotificationIconNative.GetBounds(CreateRequest());

        await Assert.That(status).IsNegative();
        await Assert.That(bounds.IsEmpty).IsTrue();
    }

    /// <summary>Verifies a message for a window that does not exist is dropped.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task PostMessage_MissingWindow_IsIgnoredAsync() =>
        await Assert.That(static () => NotificationIconNative.PostMessage((IntPtr)MissingWindow, (uint)WindowsMessages.WM_APP)).ThrowsNothing();

    /// <summary>Verifies a queued action runs on a thread pool thread.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Queue_Action_RunsOnThreadPoolAsync()
    {
        var isPoolThread = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);

        NotificationIconNative.Queue(() => isPoolThread.TrySetResult(Thread.CurrentThread.IsThreadPoolThread));

        await Assert.That(await isPoolThread.Task).IsTrue();
    }

    /// <summary>Verifies the ESC key counts as pressed while it is down, but not when only its toggle state is set.</summary>
    /// <param name="state">The state of the key.</param>
    /// <param name="expected">Whether the key is down.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments((byte)0x80, true)]
    [Arguments((byte)0x81, true)]
    [Arguments((byte)0x01, false)]
    [Arguments((byte)0x00, false)]
    public async Task IsEscapePressed_KeyState_DecidesAsync(byte state, bool expected)
    {
        SetEscapeState(state);
        var isPressed = NotificationIconNative.IsEscapePressed();
        SetEscapeState(Zero);

        await Assert.That(isPressed).IsEqualTo(expected);
    }

    /// <summary>Verifies the native operations are the ones that call Windows.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Native_Operations_CallWindowsAsync()
    {
        var operations = NotificationIconOperations.Native;

        await Assert.That(operations.Notify).IsEqualTo(NotificationIconNative.Notify);
        await Assert.That(operations.GetBounds).IsEqualTo(NotificationIconNative.GetBounds);
        await Assert.That(operations.AllowMessage).IsEqualTo(TaskbarCreatedMessage.Allow);
        await Assert.That(operations.PostMessage).IsEqualTo(NotificationIconNative.PostMessage);
        await Assert.That(operations.ShowMenu).IsEqualTo(NotificationIconNative.ShowMenu);
        await Assert.That(operations.IsEscapePressed.Equals((Func<bool>)NotificationIconNative.IsEscapePressed)).IsTrue();
        await Assert.That(operations.Queue).IsEqualTo(NotificationIconNative.Queue);
    }

    /// <summary>Verifies a menu without a window is built and closed, but never shown.</summary>
    /// <param name="cancellationToken">Ends the test after the timeout.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Timeout(MenuTimeout)]
    public async Task ShowMenu_MissingWindow_ReturnsNoChoiceAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var choice = NotificationIconNative.ShowMenu(
            IntPtr.Zero,
            [(MENU_ITEM_FLAGS.MF_STRING, "&Open"), (MENU_ITEM_FLAGS.MF_SEPARATOR, string.Empty)],
            Zero,
            NativePoint.Empty);

        await Assert.That(choice).IsEqualTo(Zero);
    }

    /// <summary>
    /// Verifies a real menu of the shared window. The keyboard chooses the line after the separator, and an icon that is hidden closes its
    /// menu, also when another observer keeps the window open. The taskbar is a fake one, so the icon does not depend on this computer.
    /// </summary>
    /// <param name="cancellationToken">Ends the test after the timeout.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Timeout(MenuTimeout)]
    public async Task ShowMenu_RealWindow_ChoosesAndClosesAsync(CancellationToken cancellationToken)
    {
        var callbackMessage = new TaskCompletionSource<uint>(TaskCreationOptions.RunContinuationsAsynchronously);
        var selection = new TaskCompletionSource<NotificationMenuItem>(TaskCreationOptions.RunContinuationsAsynchronously);
        using var opened = new SemaphoreSlim(Zero);
        using var closed = new SemaphoreSlim(Zero);
        var operations = NotificationIconOperations.Native with
        {
            Notify = (_, request) => callbackMessage.TrySetResult(request.CallbackMessage),
            ShowMenu = (window, lines, alignment, position) =>
            {
                _ = opened.Release();
                var choice = NotificationIconNative.ShowMenu(window, lines, alignment, position);
                _ = closed.Release();
                return choice;
            },
        };
        using var handle = FakeTaskbar.CreateHandle();
        using var otherObserver = SharedMessageWindow.ObserveWindowMessages().Subscribe(static _ => { });
        using var icon = new NotificationIcon(handle, Guid.Empty, Id, operations);
        using var subscription = icon.ObserveMenuSelections().Subscribe(item => selection.TrySetResult(item));
        NotificationMenuItem second = new("&Second");
        icon.SetMenu([new("&First"), NotificationMenuItem.Separator, second]);
        icon.Show();
        var message = await callbackMessage.Task;

        Post(message, Zero, (Id << Sixteen) | (int)WindowsMessages.WM_CONTEXTMENU);
        await opened.WaitAsync(cancellationToken);
        do
        {
            Post((uint)WindowsMessages.WM_KEYDOWN, (int)VirtualKeyCode.Down, Zero);
            Post((uint)WindowsMessages.WM_KEYDOWN, (int)VirtualKeyCode.Down, Zero);
            Post((uint)WindowsMessages.WM_KEYDOWN, (int)VirtualKeyCode.Return, Zero);
        }
        while (!await closed.WaitAsync(MenuInterval, cancellationToken));

        await Assert.That(await selection.Task).IsSameReferenceAs(second);

        Post(message, Zero, (Id << Sixteen) | (int)WindowsMessages.WM_CONTEXTMENU);
        await opened.WaitAsync(cancellationToken);
        await Task.Delay(MenuInterval, cancellationToken);
        await Assert.That(closed.CurrentCount).IsEqualTo(Zero);
        icon.Hide();
        await Assert.That(await closed.WaitAsync(MenuTimeout, cancellationToken)).IsTrue();
        await Assert.That(SharedMessageWindow.Handle).IsNotEqualTo(0L);
    }

    /// <summary>Posts a message to the shared window.</summary>
    /// <param name="message">The message number.</param>
    /// <param name="wordParam">The word parameter.</param>
    /// <param name="longParam">The long parameter.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static void Post(uint message, int wordParam, int longParam) =>
        _ = SharedMessageWindow.NativeMethods.PostMessage(SharedMessageWindow.NativeHandle, message, wordParam, longParam);

    /// <summary>Changes the state of the ESC key for the calling thread only.</summary>
    /// <param name="state">The state. The high bit is set while the key is down.</param>
    /// <exception cref="NativeWin32Exception">Windows cannot change the state.</exception>
    private static unsafe void SetEscapeState(byte state)
    {
        var states = new byte[TwoHundredFiftySix];
        states[(int)VirtualKeyCode.Escape] = state;
        fixed (byte* first = states.AsSpan())
        {
            if (NativeMethods.SetKeyboardState(first) == Zero)
            {
                throw new NativeWin32Exception();
            }
        }
    }

    /// <summary>Creates a request for an icon that does not exist.</summary>
    /// <returns>The request.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static NotificationIconRequest CreateRequest() => new() { WindowHandle = (IntPtr)MissingWindow, Id = One };

    /// <summary>The native function of this test.</summary>
#if NETFRAMEWORK
    private static class NativeMethods
#else
    private static partial class NativeMethods
#endif
    {
        /// <summary>Changes the key states of the calling thread.</summary>
        /// <param name="states">The 256 states.</param>
        /// <returns>Not zero when the states were changed.</returns>
#if NETFRAMEWORK
        [DllImport("user32", SetLastError = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static extern unsafe int SetKeyboardState(byte* states);
#else
        [LibraryImport("user32", SetLastError = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static unsafe partial int SetKeyboardState(byte* states);
#endif
    }
}
