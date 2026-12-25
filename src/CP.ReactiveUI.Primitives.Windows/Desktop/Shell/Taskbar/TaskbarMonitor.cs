// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using CP.ReactiveUI.Primitives.Windows.Native.Shell;
using CP.ReactiveUI.Primitives.Windows.Native.Shell.Enums;
using CP.ReactiveUI.Primitives.Windows.Native.Shell.Structs;

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Taskbar;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Taskbar;
#endif

/// <summary>
/// Reads and observes the position and the auto-hide state of the taskbar. It needs no window, no message loop and no particular apartment.
/// It is of no use in a service, because the session of the services has no taskbar.
/// </summary>
public static class TaskbarMonitor
{
    /// <summary>The shared notifications about a new taskbar.</summary>
    private static readonly RestartableShare<RxVoid> SharedCreated = new(ReactiveSignal.Defer(static () =>
        CreateCreated(ObserveMessages(), (WindowsMessages)TaskbarCreatedMessage.GetIdentifier())));

    /// <summary>
    /// Observes each time Explorer creates the taskbar, for example after Explorer started again. Windows then lost the settings of the
    /// taskbar buttons and the notification icons. The types of this library restore their own ones.
    /// </summary>
    /// <returns>
    /// A value for each new taskbar from now on, on the thread of the shared message window. The stream does not complete, and it fails when
    /// Windows cannot create the shared message window.
    /// </returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static IObservable<RxVoid> ObserveCreated() => SharedCreated;

    /// <summary>Reads the current state of the taskbar.</summary>
    /// <returns>The current state. It is not an error when there is no taskbar.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static TaskbarSnapshot GetSnapshot() => Create(Shell32Api.TaskbarPosition, Shell32Api.TaskbarState);

    /// <summary>
    /// Observes the taskbar, beginning with its current state. The first value arrives on the subscribing thread, later ones on a thread pool
    /// thread. So a busy taskbar does not stop the other streams of the shared message window.
    /// </summary>
    /// <returns>A stream of distinct states. It does not complete, and it fails when Windows cannot create the shared message window.</returns>
    public static IObservable<TaskbarSnapshot> ObserveChanges()
    {
        var createdMessage = (WindowsMessages)TaskbarCreatedMessage.GetIdentifier();
        return StateSignal.CreateFromMessages(
            ObserveMessages(),
            message => IsChange(message, createdMessage),
            GetSnapshot,
            EqualityComparer<TaskbarSnapshot>.Default,
            readsOnThreadPool: true);
    }

    /// <summary>Determines whether the taskbar can have a new state after a message.</summary>
    /// <param name="message">The window message.</param>
    /// <param name="createdMessage">The number of the message about a new taskbar.</param>
    /// <returns><see langword="true"/> when the state must be read again.</returns>
    internal static bool IsChange(WindowMessage message, WindowsMessages createdMessage) =>
        message.Msg == createdMessage || message.Msg is WindowsMessages.WM_SETTINGCHANGE or WindowsMessages.WM_DISPLAYCHANGE;

    /// <summary>Selects the notifications about a new taskbar.</summary>
    /// <param name="messages">The window messages.</param>
    /// <param name="createdMessage">The message number.</param>
    /// <returns>The notifications.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static IObservable<RxVoid> CreateCreated(IObservable<WindowMessage> messages, WindowsMessages createdMessage) =>
        messages.Where(message => message.Msg == createdMessage).Select(static _ => RxVoid.Default);

    /// <summary>Converts the answers of Windows.</summary>
    /// <param name="position">The position, which has empty bounds when there is no taskbar.</param>
    /// <param name="state">The state.</param>
    /// <returns>The snapshot.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static TaskbarSnapshot Create(AppBarData position, AppBarStates state) =>
        new(!position.Bounds.IsEmpty, position.AppBarEdge, position.Bounds, (state & AppBarStates.AutoHide) != 0);

    /// <summary>Observes the messages of the shared window, which also accepts the message of Explorer in an elevated process.</summary>
    /// <returns>The window messages.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static IObservable<WindowMessage> ObserveMessages() =>
        SharedMessageWindow.ObserveWindowMessages(TaskbarCreatedMessage.Allow, static _ => { });
}
