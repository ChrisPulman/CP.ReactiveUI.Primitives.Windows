// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Globalization;

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Windows;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Windows;
#endif
/// <summary>A monitor for environment changes.</summary>
[System.Diagnostics.DebuggerDisplay("EnvironmentMonitor: {_environmentObservable}")]
public class EnvironmentMonitor
{
    /// <summary>The text that Windows sends with a change of the regional formats.</summary>
    private const string RegionArea = "intl";

    /// <summary>The lazily-created singleton monitor.</summary>
    private static readonly Lazy<EnvironmentMonitor> Singleton = new(static () => new EnvironmentMonitor());

    /// <summary>The shared changes of the time.</summary>
    private static readonly Lazy<IObservable<SystemTimeChange>> TimeChanges =
        new(static () => CreateSystemTimeChanges(SharedMessageWindow.WindowMessageEvents, ReadTime));

    /// <summary>The shared changes of the regional formats.</summary>
    private static readonly Lazy<IObservable<CultureInfo>> RegionChanges =
        new(static () => CreateRegionChanges(SharedMessageWindow.WindowMessageEvents, ReadCulture));

    /// <summary>Used to store the observable.</summary>
    private readonly IObservable<EnvironmentChangedEventArgs> _environmentObservable;

    /// <summary>Initializes a new instance of the <see cref="T:CP.ReactiveUI.Primitives.Windows.Desktop.Windows.EnvironmentMonitor" /> class.</summary>
    private EnvironmentMonitor() => _environmentObservable = CreateEnvironmentChangeEvents(SharedMessageWindow.WindowMessageEvents);

    /// <summary>Gets an observable sequence of environment-change notifications.</summary>
    public static IObservable<EnvironmentChangedEventArgs> EnvironmentChangeEvents => Singleton.Value._environmentObservable;

    /// <summary>Observes changes of the system time and of the local time zone.</summary>
    /// <returns>
    /// A shared stream without a first value. The values arrive on the thread of the shared message window. The stream ends with a
    /// <see cref="NativeWin32Exception" /> when Windows cannot create this window, and completes when the window is destroyed.
    /// </returns>
    /// <remarks>
    /// Windows can report one change more than once, and the synchronization of the clock with the internet also counts as a change.
    /// .NET keeps the time zone in memory, so the library clears this data for the whole process before a value arrives. Windows does
    /// not report the start and the end of daylight saving time.
    /// </remarks>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static IObservable<SystemTimeChange> ObserveSystemTimeChanges() => TimeChanges.Value;

    /// <summary>Observes changes of the regional formats, for example of dates and numbers.</summary>
    /// <returns>
    /// A shared stream of the new culture of the user, without a first value. The values arrive on the thread of the shared message
    /// window. The stream ends with a <see cref="NativeWin32Exception" /> when Windows cannot create this window, and completes when the
    /// window is destroyed.
    /// </returns>
    /// <remarks>
    /// Windows can report one change more than once. .NET keeps the formats in memory, so the library clears this data for the whole
    /// process before a value arrives. An application that sets <see cref="CultureInfo.DefaultThreadCurrentCulture" /> keeps its own
    /// culture, and the stream then delivers that culture.
    /// </remarks>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static IObservable<CultureInfo> ObserveRegionChanges() => RegionChanges.Value;

    /// <summary>Creates the changes of the time from window messages.</summary>
    /// <param name="messages">The window messages.</param>
    /// <param name="read">Reads the time zone and the local time.</param>
    /// <returns>A shared stream, which reads once for each message that can be a change.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static IObservable<SystemTimeChange> CreateSystemTimeChanges(IObservable<WindowMessage> messages, Func<(string TimeZoneId, DateTimeOffset Now)> read) =>
        new RestartableShare<SystemTimeChange>(ReactiveSignal.Create<SystemTimeChange>(observer =>
        {
            var last = read();
            return messages.Subscribe(
                message =>
                {
                    if (message.Msg is not (WindowsMessages.WM_TIMECHANGE or WindowsMessages.WM_WININICHANGE))
                    {
                        return;
                    }

                    var current = read();
                    var hasNewZone = current.TimeZoneId != last.TimeZoneId || current.Now.Offset != last.Now.Offset;
                    last = current;
                    if (hasNewZone || message.Msg == WindowsMessages.WM_TIMECHANGE)
                    {
                        observer.OnNext(new(current.Now, current.TimeZoneId, hasNewZone));
                    }
                },
                observer.OnError,
                observer.OnCompleted);
        }));

    /// <summary>Creates the changes of the regional formats from window messages.</summary>
    /// <param name="messages">The window messages.</param>
    /// <param name="read">Reads the culture of the user.</param>
    /// <returns>A shared stream, which reads once for each change.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static IObservable<CultureInfo> CreateRegionChanges(IObservable<WindowMessage> messages, Func<CultureInfo> read) =>
        new RestartableShare<CultureInfo>(
            messages
                .Where(static message => message.Msg == WindowsMessages.WM_WININICHANGE && Marshal.PtrToStringUni(new(message.LParam)) == RegionArea)
                .Select(_ => read()));

    /// <summary>Reads the current time zone and time, and not the time zone that .NET keeps in memory.</summary>
    /// <returns>The time zone and the local time.</returns>
    internal static (string TimeZoneId, DateTimeOffset Now) ReadTime()
    {
        TimeZoneInfo.ClearCachedData();
        return (TimeZoneInfo.Local.Id, TimeProvider.System.GetLocalNow());
    }

    /// <summary>Reads the current culture of the user, and not the one that .NET keeps in memory.</summary>
    /// <returns>The culture.</returns>
    internal static CultureInfo ReadCulture()
    {
        CultureInfo.CurrentCulture.ClearCachedData();
        return CultureInfo.CurrentCulture;
    }

    /// <summary>Creates environment-change notifications from a supplied window-message stream.</summary>
    /// <param name="windowMessageEvents">The stream of window messages to inspect.</param>
    /// <returns>A shared stream of environment-change notifications.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static IObservable<EnvironmentChangedEventArgs> CreateEnvironmentChangeEvents(IObservable<WindowMessage> windowMessageEvents) =>
        new RestartableShare<EnvironmentChangedEventArgs>(
            windowMessageEvents
                .Where(static message => message.Msg == WindowsMessages.WM_WININICHANGE)
                .Select(CreateChangedEventArgs));

    /// <summary>Creates environment-change arguments from a window message.</summary>
    /// <param name="message">The source message.</param>
    /// <returns>The translated environment-change arguments.</returns>
    internal static EnvironmentChangedEventArgs CreateChangedEventArgs(WindowMessage message)
    {
        var systemParametersInfoAction = unchecked((SystemParametersInfoActions)message.WParam);
        var area = Marshal.PtrToStringAuto(new(message.LParam));
        return EnvironmentChangedEventArgs.Create(systemParametersInfoAction, area);
    }
}
