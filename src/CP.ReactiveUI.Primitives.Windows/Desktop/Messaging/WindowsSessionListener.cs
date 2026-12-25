// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Messaging;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Messaging;
#endif
/// <summary>
/// A listener for Windows session change notifications. The sessions are registered while a stream has subscribers
/// or the listener is started. A failed registration ends the streams with an error; the next subscription or
/// <see cref="Start"/> registers again.
/// </summary>
[System.Diagnostics.DebuggerDisplay("Disposed = {_isDisposed}, Paused = {_isPaused}")]
public class WindowsSessionListener : IDisposable
{
    /// <summary>Shares one native registration for each window, because all listeners of a process use the same window.</summary>
    private static readonly SessionRegistrationTable Registrations = new(
        WindowsSessionListenerNativeMethods.WtsRegisterSessionNotification,
        WindowsSessionListenerNativeMethods.WtsUnRegisterSessionNotification);

    /// <summary>Session listener operations used by listeners that use the default constructor.</summary>
    private static SessionListenerOperations _operations = new(
        SharedMessageWindow.ObserveWindowMessages,
        Registrations.Register,
        Registrations.Unregister,
        static sessionId => sessionId == SessionMonitoring.CurrentSessionId);

    /// <summary>Synchronizes listener state changes.</summary>
#if NET9_0_OR_GREATER
    private readonly System.Threading.Lock _lock = new();
#else
    private readonly object _lock = new();
#endif

    /// <summary>The shared stream of session change events.</summary>
    private readonly RestartableShare<SessionChangeEventArgs> _sessionChanges;

    /// <summary>The composed message and registration operations for this listener.</summary>
    private readonly SessionListenerOperations _listenerOperations;

    /// <summary>The sessions to observe.</summary>
    private readonly SessionListenerScope _scope;

    /// <summary>The subscription that keeps the session registered while the listener is started.</summary>
    private KeepAliveSubscription<SessionChangeEventArgs> _subscription;

    /// <summary>A value indicating whether event delivery is paused.</summary>
    private volatile bool _isPaused;

    /// <summary>A value indicating whether event delivery is stopped until the next start.</summary>
    private volatile bool _isStopped;

    /// <summary>A value indicating whether this instance has been disposed.</summary>
    private int _isDisposed;

    /// <summary>Initializes a new instance of the <see cref="T:CP.ReactiveUI.Primitives.Windows.Desktop.Messaging.WindowsSessionListener" /> class.</summary>
    public WindowsSessionListener()
        : this(SessionListenerScope.CurrentSession)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="WindowsSessionListener" /> class for the given sessions.</summary>
    /// <param name="scope">The sessions to observe. The parameterless constructor uses <see cref="SessionListenerScope.CurrentSession"/>.</param>
    /// <exception cref="ArgumentOutOfRangeException">The scope is not defined.</exception>
    public WindowsSessionListener(SessionListenerScope scope)
    {
        if (scope is not (SessionListenerScope.CurrentSession or SessionListenerScope.AllSessions))
        {
            throw new ArgumentOutOfRangeException(nameof(scope));
        }

        _scope = scope;
        _listenerOperations = _operations;
        _sessionChanges = new(CreateSessionChanges());
    }

    /// <summary>Initializes a new instance of the <see cref="WindowsSessionListener" /> class with explicitly composed native operations.</summary>
    /// <param name="messageSource">The source of window messages.</param>
    /// <param name="register">The session-notification registration operation.</param>
    /// <param name="unregister">The session-notification unregistration operation.</param>
    /// <remarks>This overload is internal so the test assembly can supply deterministic operations without invoking Windows APIs.</remarks>
    internal WindowsSessionListener(
        SessionMessageSource messageSource,
        SessionRegistrationOperation register,
        SessionUnregistrationOperation unregister)
    {
        Throw.IfNull(messageSource);
        Throw.IfNull(register);
        Throw.IfNull(unregister);
        _listenerOperations = new(messageSource, register, unregister, static _ => true);
        _sessionChanges = new(CreateSessionChanges());
    }

    /// <summary>
    /// Observes all Windows session change notifications. Notifications are delivered as soon as the stream has a subscriber,
    /// also when the listener was not started. The stream completes when the listener is disposed.
    /// </summary>
    /// <returns>An observable sequence of session change notifications.</returns>
    public IObservable<SessionChangeEventArgs> ObserveSessionChanges()
    {
        Throw.IfDisposed(Volatile.Read(ref _isDisposed) != 0, this);
        return _sessionChanges;
    }

    /// <summary>Observes Windows session lock and unlock notifications.</summary>
    /// <returns>An observable sequence of lock and unlock notifications.</returns>
    public IObservable<SessionChangeEventArgs> ObserveSessionLockChanges() => from args in ObserveSessionChanges()
                                                                              where args.EventType is WtsSessionChangeEvents.WTS_SESSION_LOCK
                                                                                  or WtsSessionChangeEvents.WTS_SESSION_UNLOCK
                                                                              select args;

    /// <summary>Observes Windows session logon and logoff notifications.</summary>
    /// <returns>An observable sequence of logon and logoff notifications.</returns>
    public IObservable<SessionChangeEventArgs> ObserveSessionLogonChanges() => from args in ObserveSessionChanges()
                                                                               where args.EventType is WtsSessionChangeEvents.WTS_SESSION_LOGON
                                                                                   or WtsSessionChangeEvents.WTS_SESSION_LOGOFF
                                                                               select args;

    /// <summary>Starts listening for session change events, and resumes delivery after <see cref="Stop"/>.</summary>
    public void Start()
    {
        Throw.IfDisposed(Volatile.Read(ref _isDisposed) != 0, this);
        lock (_lock)
        {
            if (_subscription is not null && !_subscription.HasEnded)
            {
                return;
            }

            Throw.IfDisposed(Volatile.Read(ref _isDisposed) != 0, this);
            _isPaused = false;
            _isStopped = false;
            _subscription = new(_sessionChanges);
        }
    }

    /// <summary>Pauses listening for session change events.</summary>
    public void Pause() => _isPaused = true;

    /// <summary>Resumes listening for session change events after being paused.</summary>
    public void Resume() => _isPaused = false;

    /// <summary>Stops listening for session change events. Subscribers stay connected and get no events until the next <see cref="Start"/>.</summary>
    public void Stop()
    {
        lock (_lock)
        {
            _isStopped = true;
            _isPaused = false;
            _subscription?.Dispose();
            _subscription = null;
        }
    }

    /// <summary>Disposes the listener, completes its streams and releases the session registration.</summary>
    public void Dispose()
    {
        Dispose(disposing: true);
        GC.SuppressFinalize(this);
    }

    /// <summary>Overrides session-listener operations for deterministic tests. Every session counts as the session of this process.</summary>
    /// <param name="messageSource">The message source operation.</param>
    /// <param name="register">The registration operation.</param>
    /// <param name="unregister">The unregistration operation.</param>
    /// <returns>A scope that restores the previous operations.</returns>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    internal static IDisposable OverrideOperationsForTesting(
        SessionMessageSource messageSource,
        SessionRegistrationOperation register,
        SessionUnregistrationOperation unregister) => OverrideOperationsForTesting(messageSource, register, unregister, static _ => true);

    /// <summary>Overrides session-listener operations for deterministic tests.</summary>
    /// <param name="messageSource">The message source operation.</param>
    /// <param name="register">The registration operation.</param>
    /// <param name="unregister">The unregistration operation.</param>
    /// <param name="isCurrentSession">Whether a session is the session of this process.</param>
    /// <returns>A scope that restores the previous operations.</returns>
    internal static IDisposable OverrideOperationsForTesting(
        SessionMessageSource messageSource,
        SessionRegistrationOperation register,
        SessionUnregistrationOperation unregister,
        Func<int, bool> isCurrentSession)
    {
        Throw.IfNull(messageSource);
        Throw.IfNull(register);
        Throw.IfNull(unregister);
        Throw.IfNull(isCurrentSession);
        var operations = _operations;
        _operations = new(messageSource, register, unregister, isCurrentSession);
        return Scope.Create(operations, static previous =>
        {
            _operations = previous;
        });
    }

    /// <summary>Releases managed resources used by the listener.</summary>
    /// <param name="disposing"><c>true</c> to release managed resources; otherwise <c>false</c>.</param>
    protected virtual void Dispose(bool disposing)
    {
        if (Interlocked.Exchange(ref _isDisposed, 1) != 0 || !disposing)
        {
            return;
        }

        Stop();
        _sessionChanges.Close();
    }

    /// <summary>Creates the session change stream, which leaves out the notifications that arrive while the listener is paused or stopped.</summary>
    /// <returns>An observable sequence of session change notifications.</returns>
    private IObservable<SessionChangeEventArgs> CreateSessionChanges() => from message in _listenerOperations.Listen(
        hwnd =>
            {
                if (!_listenerOperations.Register((nint)hwnd, (int)_scope))
                {
                    throw new InvalidOperationException("Failed to register for session notifications", new Win32Exception(Marshal.GetLastWin32Error()));
                }
            },
        hwnd =>
            {
                _ = _listenerOperations.Unregister((nint)hwnd);
            })
                                                                                  where message.Msg == WindowsMessages.WM_WTSSESSION_CHANGE && !_isPaused && !_isStopped
                                                                                      && IsObserved(unchecked((int)message.LParam))
                                                                                  select unchecked(new SessionChangeEventArgs((WtsSessionChangeEvents)message.WParam, (int)message.LParam));

    /// <summary>Determines whether a session belongs to the scope. Another listener can widen the registration of the shared window.</summary>
    /// <param name="sessionId">The session of a notification.</param>
    /// <returns><c>true</c> when the observers of this listener get the notification.</returns>
    private bool IsObserved(int sessionId) => _scope == SessionListenerScope.AllSessions || _listenerOperations.IsCurrentSession(sessionId);

    /// <summary>Composes session-listener operations.</summary>
    /// <param name="listen">The message source operation.</param>
    /// <param name="register">The registration operation.</param>
    /// <param name="unregister">The unregistration operation.</param>
    /// <param name="isCurrentSession">Whether a session is the session of this process.</param>
    private sealed class SessionListenerOperations(
        SessionMessageSource listen,
        SessionRegistrationOperation register,
        SessionUnregistrationOperation unregister,
        Func<int, bool> isCurrentSession)
    {
        /// <summary>Creates a session-message stream.</summary>
        /// <param name="onSetup">The setup callback.</param>
        /// <param name="onTeardown">The teardown callback.</param>
        /// <returns>The session-message stream.</returns>
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
        public IObservable<WindowMessage> Listen(Action<long> onSetup, Action<long> onTeardown) =>
            listen(onSetup, onTeardown);

        /// <summary>Registers a window for session notifications.</summary>
        /// <param name="windowHandle">The window handle.</param>
        /// <param name="flags">The registration flags.</param>
        /// <returns><c>true</c> when registration succeeds; otherwise <c>false</c>.</returns>
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
        public bool Register(IntPtr windowHandle, int flags) => register(windowHandle, flags);

        /// <summary>Unregisters a window from session notifications.</summary>
        /// <param name="windowHandle">The window handle.</param>
        /// <returns><c>true</c> when unregistration succeeds; otherwise <c>false</c>.</returns>
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
        public bool Unregister(IntPtr windowHandle) => unregister(windowHandle);

        /// <summary>Determines whether a session is the session of this process.</summary>
        /// <param name="sessionId">The session.</param>
        /// <returns><c>true</c> for the session of this process.</returns>
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
        public bool IsCurrentSession(int sessionId) => isCurrentSession(sessionId);
    }
}
