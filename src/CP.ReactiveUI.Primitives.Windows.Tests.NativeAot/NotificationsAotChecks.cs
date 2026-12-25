// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Drawing;
using CP.ReactiveUI.Primitives.Windows.Desktop.Messaging;
using CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Notifications;
using CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Taskbar;
using CP.ReactiveUI.Primitives.Windows.Native.Shell.Enums;
using CP.ReactiveUI.Primitives.Windows.Native.Shell.SafeHandles;
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Signals;
using static CP.ReactiveUI.Primitives.Windows.Tests.NativeAot.AotAssert;

namespace CP.ReactiveUI.Primitives.Windows.Tests.NativeAot;

/// <summary>Checks the features that get the attention of the user: notification area icons, flashing windows and application bars.</summary>
internal static class NotificationsAotChecks
{
    /// <summary>The width and height of an icon.</summary>
    private const int IconSize = 16;

    /// <summary>The height of an app bar in physical pixels.</summary>
    private const int AppBarThickness = 40;

    /// <summary>Gets the checks. Each one uses a real operation and throws when it does not work.</summary>
    internal static IReadOnlyList<AotCheck> All { get; } =
    [
        new("Notification icon", ShowNotificationIcon),
        new("User notification state", ReadUserNotificationState),
        new("Window attention", RequestAttention),
        new("App bar", DockToTop),
    ];

    /// <summary>Shows an icon and a balloon, and removes them. A computer without a taskbar never shows the icon.</summary>
    /// <returns>The result.</returns>
    private static string ShowNotificationIcon()
    {
        using var bitmap = new Bitmap(IconSize, IconSize);
        using var picture = new SafeIconHandle(bitmap);
        using var current = new ManualResetEventSlim();
        using var shown = new ManualResetEventSlim();
        using var icon = new NotificationIcon(picture);
        using var subscription = icon.ObserveShown().Subscribe(isShown => (isShown ? shown : current).Set());
        Wait(current, "state of the notification icon");
        icon.SetToolTip("Native AOT");
        icon.SetMenu([new("&Close") { IsChecked = true }, NotificationMenuItem.Separator]);
        icon.ShowBalloon(new("Native AOT", "The icon works.") { IsSilent = true });
        icon.Show();
        var wasShown = shown.Wait(NotificationTimeout);
        var hasBounds = icon.TryGetBounds(out var bounds);
        icon.Hide();
        _ = Expect(bool.FalseString, icon.IsShown.ToString());
        return $"shown: {wasShown}, position known: {hasBounds}, {bounds}";
    }

    /// <summary>Receives the state of the user from the stream.</summary>
    /// <returns>The result.</returns>
    private static string ReadUserNotificationState()
    {
        using var received = new ManualResetEventSlim();
        using var subscription = UserNotificationMonitor.ObserveState().Subscribe(_ => received.Set());
        Wait(received, "state of the user");
        return UserNotificationMonitor.GetState().ToString();
    }

    /// <summary>Flashes the shared message window, which nobody sees, and stops it.</summary>
    /// <returns>The result.</returns>
    private static string RequestAttention()
    {
        using var messages = OpenSharedWindow();
        var window = (IntPtr)SharedMessageWindow.Handle;
        WindowAttention.Request(window).Dispose();
        WindowAttention.Flash(window, WindowFlashParts.TaskbarButton, 1, TimeSpan.Zero);
        WindowAttention.Stop(window);
        return "started and stopped";
    }

    /// <summary>
    /// Docks the shared message window, because the public members need Windows Forms or WPF. A computer without a taskbar refuses it.
    /// </summary>
    /// <returns>The result.</returns>
    private static string DockToTop()
    {
        using var messages = OpenSharedWindow();
        using Signal<WindowMessageInfo> silent = new();
        var result = "no placement";
        using var docking = AppBarExtensions
            .Dock(static () => (IntPtr)SharedMessageWindow.Handle, () => silent, AppBarEdges.Top, AppBarThickness, AppBarOperations.Native)
            .Subscribe(placement => result = placement.ToString(), error => result = error.Message);
        return result;
    }

    /// <summary>Opens the shared message window, which nobody sees.</summary>
    /// <returns>The subscription that keeps the window open.</returns>
    private static IDisposable OpenSharedWindow()
    {
        using var opened = new ManualResetEventSlim();
        var messages = SharedMessageWindow.ObserveWindowMessages(_ => opened.Set(), static _ => { }).Subscribe(static _ => { });
        Wait(opened, "shared message window");
        return messages;
    }
}
