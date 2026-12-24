// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using System.Threading;

namespace CP.ReactiveUI.Primitives.Windows.Integrations.Citrix.Lifecycle;

/// <summary>Observes Citrix WFAPI session lifecycle events through <see cref="WinFrame" />.</summary>
/// <remarks>
/// WFAPI does not tell to which session an event belongs. <see cref="CitrixSessionLifecycleEvent.Session" /> is always
/// the current session with the identifier -1 and the connection state at the time of the event. Its user name, domain name,
/// client name and client address are <see langword="null" />; read them with <see cref="WinFrame" />.
/// A connect, disconnect, logon, logoff or state change is published as one event of its type.
/// Other WFAPI events, such as a created, deleted or renamed session, are not published.
/// Citrix documents that the WFAPI function that waits for the events gives inconsistent results for a WS VDA.
/// </remarks>
[System.Diagnostics.DebuggerDisplay("Event source: {_waitSystemEvent.Method.Name,nq}")]
public sealed class CitrixWinFrameLifecycleEventSource : ICitrixLifecycleEventSource
{
    /// <summary>The shared production source.</summary>
    private static readonly Lazy<CitrixWinFrameLifecycleEventSource> Singleton = new(static () => new CitrixWinFrameLifecycleEventSource());

    /// <summary>The blocking WFAPI wait operation.</summary>
    private readonly Func<EventMask, EventMask> _waitSystemEvent;

    /// <summary>The Citrix connection-state query operation.</summary>
    private readonly Func<ConnectStates?> _querySessionConnectState;

    /// <summary>The timestamp provider.</summary>
    private readonly TimeProvider _timeProvider;

    /// <summary>Initializes a new instance of the <see cref="CitrixWinFrameLifecycleEventSource" /> class.</summary>
    public CitrixWinFrameLifecycleEventSource()
        : this(WinFrame.WaitSystemEvent, WinFrame.QuerySessionConnectState)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="CitrixWinFrameLifecycleEventSource" /> class.</summary>
    /// <param name="waitSystemEvent">The blocking WFAPI wait operation.</param>
    /// <param name="querySessionConnectState">The Citrix connection-state query operation.</param>
    public CitrixWinFrameLifecycleEventSource(
        Func<EventMask, EventMask> waitSystemEvent,
        Func<ConnectStates?> querySessionConnectState)
        : this(waitSystemEvent, querySessionConnectState, TimeProvider.System)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="CitrixWinFrameLifecycleEventSource" /> class.</summary>
    /// <param name="waitSystemEvent">The blocking WFAPI wait operation.</param>
    /// <param name="querySessionConnectState">The Citrix connection-state query operation.</param>
    /// <param name="timeProvider">The timestamp provider.</param>
    internal CitrixWinFrameLifecycleEventSource(
        Func<EventMask, EventMask> waitSystemEvent,
        Func<ConnectStates?> querySessionConnectState,
        TimeProvider timeProvider)
    {
        Throw.IfNull(waitSystemEvent);
        Throw.IfNull(querySessionConnectState);
        Throw.IfNull(timeProvider);
        _waitSystemEvent = waitSystemEvent;
        _querySessionConnectState = querySessionConnectState;
        _timeProvider = timeProvider;
    }

    /// <summary>Gets the shared production source.</summary>
    public static CitrixWinFrameLifecycleEventSource Instance => Singleton.Value;

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IObservable<CitrixLifecycleEvent> ObserveLifecycleEvents() => new WinFrameLifecycleObservable(_waitSystemEvent, _querySessionConnectState, _timeProvider);

    /// <summary>Converts blocking WFAPI waits into an observable sequence.</summary>
    /// <param name="waitSystemEvent">The blocking WFAPI wait operation.</param>
    /// <param name="querySessionConnectState">The Citrix connection-state query operation.</param>
    /// <param name="timeProvider">The timestamp provider.</param>
    private sealed class WinFrameLifecycleObservable(
        Func<EventMask, EventMask> waitSystemEvent,
        Func<ConnectStates?> querySessionConnectState,
        TimeProvider timeProvider) : IObservable<CitrixLifecycleEvent>
    {
        /// <inheritdoc />
        public IDisposable Subscribe(IObserver<CitrixLifecycleEvent> observer)
        {
            Throw.IfNull(observer);
            WinFrameLifecycleSubscription subscription = new(waitSystemEvent, querySessionConnectState, timeProvider, observer);
            subscription.Start();
            return subscription;
        }
    }

    /// <summary>Owns one background WFAPI wait loop.</summary>
    /// <param name="waitSystemEvent">The blocking WFAPI wait operation.</param>
    /// <param name="querySessionConnectState">The Citrix connection-state query operation.</param>
    /// <param name="timeProvider">The timestamp provider.</param>
    /// <param name="observer">The observer that receives lifecycle events.</param>
    private sealed class WinFrameLifecycleSubscription(
        Func<EventMask, EventMask> waitSystemEvent,
        Func<ConnectStates?> querySessionConnectState,
        TimeProvider timeProvider,
        IObserver<CitrixLifecycleEvent> observer) : IDisposable
    {
        /// <summary>The current Citrix session identifier used by <see cref="WinFrame" />.</summary>
        private const int CurrentSession = -1;

        /// <summary>The largest number of times that disposal releases the blocking wait.</summary>
        private const int MaximumFlushCount = 10;

        /// <summary>The time in milliseconds that disposal waits for the loop to end before it releases the wait again.</summary>
        private const int FlushIntervalMilliseconds = 20;

        /// <summary>The thread that runs the wait loop.</summary>
        private Thread _thread;

        /// <summary>The last observed connection state.</summary>
        private ConnectStates? _lastConnectState;

        /// <summary>Tracks whether disposal has been requested.</summary>
        private int _disposed;

        /// <summary>Gets a value indicating whether disposal has been requested.</summary>
        private bool IsDisposed => Volatile.Read(ref _disposed) != 0;

        /// <summary>Stops the wait loop.</summary>
        /// <remarks>
        /// A flush only releases waits that are already in progress, so it is repeated until the loop ends.
        /// The number of attempts is limited because an observer can keep the loop busy.
        /// </remarks>
        public void Dispose()
        {
            if (Interlocked.Exchange(ref _disposed, 1) != 0 || ReferenceEquals(Thread.CurrentThread, _thread))
            {
                return;
            }

            var remainingFlushes = MaximumFlushCount;
            while (remainingFlushes > 0 && TryFlush() && !_thread.Join(FlushIntervalMilliseconds))
            {
                remainingFlushes--;
            }
        }

        /// <summary>Starts the wait loop.</summary>
        public void Start()
        {
            _thread = new(Run) { IsBackground = true, Name = $"CitrixLifecycle_{Guid.NewGuid():N}" };
            _thread.Start();
        }

        /// <summary>Determines whether WFAPI is missing, unusable or shutting down.</summary>
        /// <param name="exception">The exception of a WFAPI call.</param>
        /// <returns><see langword="true" /> when the exception reports a WFAPI failure.</returns>
        private static bool IsApiFailure(Exception exception) =>
            exception is Win32Exception or DllNotFoundException or EntryPointNotFoundException or BadImageFormatException;

        /// <summary>Releases the wait that is in progress.</summary>
        /// <returns><see langword="true" /> when WFAPI accepted the request.</returns>
        private bool TryFlush()
        {
            try
            {
                _ = waitSystemEvent(WinFrame.FlushEvent);
                return true;
            }
            catch (Exception exception) when (IsApiFailure(exception))
            {
                return false;
            }
        }

        /// <summary>Runs the blocking wait loop.</summary>
        private void Run()
        {
            while (!IsDisposed)
            {
                EventMask eventMask;
                try
                {
                    eventMask = waitSystemEvent(EventMask.All);
                }
                catch (Exception ex)
                {
                    if (!IsDisposed)
                    {
                        observer.OnError(ex);
                    }

                    return;
                }

                if (IsDisposed || eventMask is EventMask.None or WinFrame.FlushEvent)
                {
                    continue;
                }

                PublishEvents(eventMask, timeProvider.GetUtcNow());
            }
        }

        /// <summary>Publishes typed lifecycle events for the WFAPI mask.</summary>
        /// <param name="eventMask">The WFAPI event mask.</param>
        /// <param name="timestamp">The event timestamp.</param>
        private void PublishEvents(EventMask eventMask, DateTimeOffset timestamp)
        {
            var previousState = _lastConnectState;
            var currentState = TryQuerySessionConnectState();
            _lastConnectState = currentState;
            CitrixSessionInfo session = new(CurrentSession, currentState, null, null, null, null);

            if ((eventMask & EventMask.Connect) == EventMask.Connect)
            {
                observer.OnNext(new CitrixConnectEvent(session, timestamp));
            }

            if ((eventMask & EventMask.Disconnect) == EventMask.Disconnect)
            {
                observer.OnNext(new CitrixDisconnectEvent(session, timestamp));
            }

            if ((eventMask & EventMask.Logon) == EventMask.Logon)
            {
                observer.OnNext(new CitrixLoginEvent(session, timestamp));
            }

            if ((eventMask & EventMask.Logoff) == EventMask.Logoff)
            {
                observer.OnNext(new CitrixLogoffEvent(session, timestamp));
            }

            if ((eventMask & EventMask.StateChange) == EventMask.StateChange)
            {
                observer.OnNext(new CitrixSessionStateChangeEvent(session, previousState, currentState, timestamp));
            }
        }

        /// <summary>Queries the current connection state without tearing down the lifecycle stream when the state is unavailable.</summary>
        /// <returns>The current state, when available.</returns>
        private ConnectStates? TryQuerySessionConnectState()
        {
            try
            {
                return querySessionConnectState();
            }
            catch (Exception exception) when (IsApiFailure(exception))
            {
                return null;
            }
        }
    }
}
