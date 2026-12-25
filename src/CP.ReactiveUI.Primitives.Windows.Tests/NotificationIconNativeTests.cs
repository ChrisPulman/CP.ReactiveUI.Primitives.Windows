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

/// <summary>Verifies the native functions for notification icons with a window that does not exist.</summary>
public sealed class NotificationIconNativeTests
{
    /// <summary>A handle that belongs to no window.</summary>
    private const int MissingWindow = 0x7FFFFFF0;

    /// <summary>The time in milliseconds after which a menu that Windows shows by mistake fails the test.</summary>
    private const int MenuTimeout = 10_000;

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
        await Assert.That(static () => NotificationIconNative.PostMessage((IntPtr)MissingWindow, (uint)WindowsMessages.WM_APP, Zero)).ThrowsNothing();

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

    /// <summary>Creates a request for an icon that does not exist.</summary>
    /// <returns>The request.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static NotificationIconRequest CreateRequest() => new() { WindowHandle = (IntPtr)MissingWindow, Id = One };
}
