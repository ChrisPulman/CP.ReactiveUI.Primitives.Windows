// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using Windows.Win32;
using Windows.Win32.UI.Shell;

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Notifications;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Notifications;
#endif

/// <summary>
/// Reads and observes whether the user can see a notification now, so that an application does not disturb a presentation and does not
/// send a balloon to a locked screen. Do Not Disturb and Focus Assist are not part of this state.
/// </summary>
public static class UserNotificationMonitor
{
    /// <summary>The number of seconds between two readings when the caller does not choose an interval.</summary>
    private const int DefaultIntervalSeconds = 5;

    /// <summary>Gets the time between two readings of <see cref="ObserveState()"/>, which is five seconds.</summary>
    public static TimeSpan DefaultInterval { get; } = TimeSpan.FromSeconds(DefaultIntervalSeconds);

    /// <summary>Gets the current state. It needs no window.</summary>
    /// <returns>The state, or <see cref="UserNotificationState.Unknown"/> when Windows does not report one.</returns>
    public static unsafe UserNotificationState GetState()
    {
        QUERY_USER_NOTIFICATION_STATE state = 0;
        _ = PInvoke.SHQueryUserNotificationState(&state);
        return (UserNotificationState)state;
    }

    /// <summary>Observes the state, and reads it again after <see cref="DefaultInterval"/>.</summary>
    /// <returns>The current state and its changes. See <see cref="ObserveState(TimeSpan)"/> for the threads and the errors.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static IObservable<UserNotificationState> ObserveState() => ObserveState(DefaultInterval);

    /// <summary>
    /// Observes the state. Windows reports a locked session and the presentation settings immediately, but it does not report a full-screen
    /// application. The state is therefore also read again after each interval.
    /// </summary>
    /// <param name="interval">The time between two readings.</param>
    /// <returns>
    /// The current state on the subscribing thread, and then its changes, one at a time, on a thread pool thread or the thread of
    /// <see cref="SharedMessageWindow"/>. The stream ends with a <see cref="Win32Exception"/> when Windows cannot create the shared window.
    /// </returns>
    /// <exception cref="ArgumentOutOfRangeException">The interval is shorter than a millisecond or longer than a Windows timer allows.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static IObservable<UserNotificationState> ObserveState(TimeSpan interval) =>
        ObserveCore(SharedMessageWindow.ObserveWindowMessages(), GetState, interval, TimeProvider.System);

    /// <summary>Observes the state with replaceable sources.</summary>
    /// <param name="messages">The messages of the shared window.</param>
    /// <param name="read">Reads the state.</param>
    /// <param name="interval">The time between two readings.</param>
    /// <param name="timeProvider">Creates the timer.</param>
    /// <returns>The current state and its changes.</returns>
    internal static IObservable<UserNotificationState> ObserveCore(
        IObservable<WindowMessage> messages,
        Func<UserNotificationState> read,
        TimeSpan interval,
        TimeProvider timeProvider)
    {
        SystemPolling.ValidateInterval(interval);
        return StateSignal.Create(ObserveChanges(messages, interval, timeProvider), read, EqualityComparer<UserNotificationState>.Default);
    }

    /// <summary>Observes everything that can mean a new state. The timer also covers the time until the shared window exists.</summary>
    /// <param name="messages">The messages of the shared window.</param>
    /// <param name="interval">The time between two ticks of the timer.</param>
    /// <param name="timeProvider">Creates the timer.</param>
    /// <returns>The possible changes, which end with the messages.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static IObservable<RxVoid> ObserveChanges(IObservable<WindowMessage> messages, TimeSpan interval, TimeProvider timeProvider) =>
        ReactiveSignal.Create<RxVoid>(observer =>
        {
            DisposableBag subscriptions = new();
            subscriptions.Add(messages
                .Where(static message => message.Msg == WindowsMessages.WM_SETTINGCHANGE)
                .Subscribe(_ => observer.OnNext(RxVoid.Default), observer.OnError, observer.OnCompleted));
            subscriptions.Add(timeProvider.CreateTimer(static state => ((IObserver<RxVoid>)state!).OnNext(RxVoid.Default), observer, interval, interval));
            return subscriptions;
        });
}
