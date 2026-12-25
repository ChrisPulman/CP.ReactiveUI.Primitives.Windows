// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring;
#endif

/// <summary>Reads and observes the Windows sessions of this computer.</summary>
/// <remarks>
/// Windows 7 or Windows Server 2008 R2 is needed. A standard user can list all sessions. The streams use the shared message window of the
/// library, so they need no window and no message loop, and work in services. When the Remote Desktop Services are not running, a list
/// fails with a <see cref="NativeWin32Exception"/>.
/// </remarks>
public static class SessionMonitoring
{
    /// <summary>The session functions of Windows.</summary>
    private static readonly WindowsSessionApi Api = new();

    /// <summary>Gets the session of this process. Services run in session 0.</summary>
    public static int CurrentSessionId => Api.CurrentSessionId;

    /// <summary>Gets the session at the physical screen, or null while none is attached.</summary>
    public static int? ConsoleSessionId => WindowsSessionReader.GetConsoleSession(Api);

    /// <summary>
    /// Gets a value indicating whether this process runs in a Remote Desktop session. The value changes when the user connects to the
    /// running session from another place; use <see cref="ObserveCurrentSession"/> to follow it.
    /// </summary>
    public static bool IsRemoteSession => WindowsSessionReader.IsRemote(Api);

    /// <summary>Lists the sessions of this computer.</summary>
    /// <returns>The sessions, with session 0 of the services and the listeners. Only entries with a user name belong to a person.</returns>
    /// <exception cref="NativeWin32Exception">Windows cannot list the sessions.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static IReadOnlyList<WindowsSession> GetSessions() => WindowsSessionReader.ReadAll(Api);

    /// <summary>Reads the session of this process.</summary>
    /// <returns>The session, or null when Windows does not list it.</returns>
    /// <exception cref="NativeWin32Exception">Windows cannot list the sessions.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static WindowsSession? GetCurrentSession() => WindowsSessionReader.Read(Api, Api.CurrentSessionId);

    /// <summary>Observes the session list. The current list comes first.</summary>
    /// <returns>A cold stream of session lists. It ends with an error when Windows cannot list the sessions.</returns>
    /// <remarks>All lists arrive on a thread pool thread, also the first one, which comes shortly after the subscription. Equal lists are not repeated.</remarks>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static IObservable<IReadOnlyList<WindowsSession>> ObserveSessions() => ReactiveSignal.Create<IReadOnlyList<WindowsSession>>(static observer =>
        Watch(observer, SessionListenerScope.AllSessions, static (out IReadOnlyList<WindowsSession> sessions) => TryRead(GetSessions(), out sessions), WindowsSessionListComparer.Instance));

    /// <summary>
    /// Observes the session of this process: lock and unlock, sign-in, and a local or remote connection. The current state comes first.
    /// </summary>
    /// <returns>A cold stream of session states. It completes when Windows no longer lists the session.</returns>
    /// <remarks>
    /// All states arrive on a thread pool thread, also the first one, which comes shortly after the subscription. Equal states are not
    /// repeated. When another user signs in with fast user switching, the state becomes <see cref="WindowsSessionState.Disconnected"/>,
    /// and the session does not count as locked.
    /// </remarks>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static IObservable<WindowsSession> ObserveCurrentSession() => ReactiveSignal.Create<WindowsSession>(static observer =>
        Watch(observer, SessionListenerScope.CurrentSession, static (out WindowsSession session) => TryRead(GetCurrentSession(), out session), WindowsSessionComparer.Instance));

    /// <summary>Reads a value after each session event, and once more when the window that receives the events exists.</summary>
    /// <typeparam name="T">The value type.</typeparam>
    /// <param name="observer">The observer that receives the values.</param>
    /// <param name="scope">The sessions whose events cause a read.</param>
    /// <param name="read">Reads the value.</param>
    /// <param name="comparer">Compares two values.</param>
    /// <returns>The subscription.</returns>
    internal static IDisposable Watch<T>(IObserver<T> observer, SessionListenerScope scope, SnapshotReader<T> read, IEqualityComparer<T> comparer)
    {
        SnapshotSubscription<T> subscription = new(observer, read, comparer);
        DisposableBag registrations = new();
        subscription.Attach(registrations);
        WindowsSessionListener listener = new(scope);
        registrations.Add(listener);
        registrations.Add(listener.ObserveSessionChanges().Subscribe(_ => subscription.Signal(), subscription.Fail, subscription.Complete));

        // The window is created on its own thread after this method returned. An event before that is lost, so the value is read again.
        registrations.Add(SharedMessageWindow.ObserveHandleChanges().Where(static window => window != 0).Subscribe(_ => subscription.Signal()));
        subscription.Signal();
        return subscription;
    }

    /// <summary>Hands over a value unless it is missing.</summary>
    /// <typeparam name="T">The value type.</typeparam>
    /// <param name="value">The value, or null.</param>
    /// <param name="result">Receives the value.</param>
    /// <returns>Whether the value exists.</returns>
    internal static bool TryRead<T>(T? value, out T result)
        where T : class
    {
        result = value!;
        return value is not null;
    }
}
