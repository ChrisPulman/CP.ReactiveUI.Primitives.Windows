// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CP.ReactiveUI.Primitives.Windows.Integrations.Citrix;
using CP.ReactiveUI.Primitives.Windows.Integrations.Citrix.Enums;
using CP.ReactiveUI.Primitives.Windows.Integrations.Citrix.Lifecycle;

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies the payloads and streams of Citrix client lifecycle events.</summary>
public sealed class CitrixLifecycleEventTests
{
    /// <summary>The name of the property of every ICA file.</summary>
    private const string AddressProperty = "Address";

    /// <summary>The longest time that a test waits for an event.</summary>
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(5);

    /// <summary>The time of every event.</summary>
    private static readonly DateTimeOffset Timestamp = new(2026, 8, 21, 8, 0, 0, TimeSpan.Zero);

    /// <summary>Verifies that events without a payload have an empty one.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task EventsWithoutPayloadHaveAnEmptyOneAsync()
    {
        var created = new CitrixWindowCreatedEvent(null, Timestamp);
        var destroyed = new CitrixWindowDestroyedEvent(null, Timestamp);
        var parsed = new CitrixICAFileParseEvent(null, Timestamp);
        var connected = new CitrixConnectEvent(null, Timestamp);

        await Assert.That(created.Window.WindowHandle).IsEqualTo(0L);
        await Assert.That(created.Window.Title).IsNull();
        await Assert.That(created.Timestamp).IsEqualTo(Timestamp);
        await Assert.That(created.EventMask).IsEqualTo(EventMask.None);
        await Assert.That(destroyed.Window).IsSameReferenceAs(CitrixWindowInfo.Empty);
        await Assert.That(parsed.ICAFile.FilePath).IsNull();
        await Assert.That(parsed.ICAFile.Properties.Count).IsEqualTo(0);
        await Assert.That(connected.Session.SessionId).IsEqualTo(-1);
        await Assert.That(connected.Session.ConnectState).IsNull();
        await Assert.That(connected.EventMask).IsEqualTo(EventMask.Connect);
    }

    /// <summary>Verifies that the properties of an ICA file are copied.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task IcaFilePropertiesAreCopiedAsync()
    {
        var source = new Dictionary<string, string>();
        var empty = new CitrixICAFileInfo("empty.ica", source);
        source[AddressProperty] = "server";
        var file = new CitrixICAFileInfo("launch.ica", source);
        source[AddressProperty] = "other";

        await Assert.That(empty.FilePath).IsEqualTo("empty.ica");
        await Assert.That(empty.Properties.Count).IsEqualTo(0);
        await Assert.That(file.Properties.Count).IsEqualTo(1);
        await Assert.That(file.Properties[AddressProperty]).IsEqualTo("server");
    }

    /// <summary>Verifies that a filter ends when its source ends.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task FilterEndsWithItsSourceAsync()
    {
        using var events = new ManualObservable<CitrixLifecycleEvent>();
        var observer = new CoreInteropCoverageTests.RecordingObserver<CitrixLoginEvent>();
        using var subscription = new CitrixObservableLifecycleEventSource(events).OnLogin().Subscribe(observer);

        events.OnNext(new CitrixConnectEvent(CitrixSessionInfo.Empty, Timestamp));
        await Assert.That(observer.Completed).IsFalse();
        events.Complete();

        await Assert.That(observer.Completed).IsTrue();
        await Assert.That(observer.Values.Count).IsEqualTo(0);
        await Assert.That(observer.Error).IsNull();
    }

    /// <summary>Verifies that a filter fails with the failure of its source.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task FilterFailsWithItsSourceAsync()
    {
        using var failed = new ManualResetEventSlim();
        var failure = new DllNotFoundException();
        Exception reported = null;
        var source = new CitrixWinFrameLifecycleEventSource(_ => throw failure, static () => null);

        using var subscription = source.OnConnect().Subscribe(
            static _ => { },
            error =>
            {
                reported = error;
                failed.Set();
            });

        await Assert.That(failed.Wait(Timeout)).IsTrue();
        await Assert.That(reported).IsSameReferenceAs(failure);
    }

    /// <summary>Verifies that the default streams deliver the events of WFAPI.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DefaultStreamsDeliverWfApiEventsAsync()
    {
        await Assert.That(CitrixLifecycleObservables.DefaultSource).IsSameReferenceAs(CitrixWinFrameLifecycleEventSource.Instance);
        await Assert.That(ReceiveFirst(CitrixLifecycleObservables.OnConnect).EventMask).IsEqualTo(EventMask.Connect);
        await Assert.That(ReceiveFirst(CitrixLifecycleObservables.OnDisconnect).EventMask).IsEqualTo(EventMask.Disconnect);
        await Assert.That(ReceiveFirst(CitrixLifecycleObservables.OnLogin).EventMask).IsEqualTo(EventMask.Logon);
        await Assert.That(ReceiveFirst(CitrixLifecycleObservables.OnLogoff).EventMask).IsEqualTo(EventMask.Logoff);

        var change = ReceiveFirst(CitrixLifecycleObservables.OnSessionStateChange);

        await Assert.That(change.CurrentState).IsEqualTo(ConnectStates.Active);
        await Assert.That(change.PreviousState).IsNull();
        await Assert.That(change.Session.SessionId).IsEqualTo(-1);
    }

    /// <summary>Gets the first event of a default stream while a fake WFAPI reports every event once.</summary>
    /// <typeparam name="TEvent">The event type.</typeparam>
    /// <param name="observe">Creates the stream.</param>
    /// <returns>The event.</returns>
    /// <exception cref="TimeoutException">The stream did not deliver an event in time.</exception>
    private static TEvent ReceiveFirst<TEvent>(Func<IObservable<TEvent>> observe)
        where TEvent : class
    {
        using var api = new FakeWinFrameApi();
        using var received = new ManualResetEventSlim();
        TEvent first = null;
        using var subscription = observe().SubscribeOnNext(value =>
        {
            first = value;
            received.Set();
        });
        return received.Wait(Timeout) ? first : throw new TimeoutException();
    }

    /// <summary>Replaces WFAPI with a session that reports every event once and is active.</summary>
    private sealed class FakeWinFrameApi : IWinFrameApi, IDisposable
    {
        /// <summary>Signals that the waits in progress end.</summary>
        private readonly ManualResetEventSlim _flushed = new();

        /// <summary>The replaced WFAPI.</summary>
        private readonly IWinFrameApi _previous;

        /// <summary>Tracks whether the events were reported.</summary>
        private int _reported;

        /// <summary>Initializes a new instance of the <see cref="FakeWinFrameApi"/> class.</summary>
        internal FakeWinFrameApi() => _previous = WinFrame.ExchangeApi(this);

        /// <inheritdoc />
        public bool QuerySessionInformation(IntPtr serverHandle, int sessionId, InfoClasses infoType, out IntPtr buffer, out int bytesReturned)
        {
            buffer = Marshal.AllocHGlobal(sizeof(int));
            Marshal.WriteInt32(buffer, (int)ConnectStates.Active);
            bytesReturned = sizeof(int);
            return true;
        }

        /// <inheritdoc />
        public bool WaitSystemEvent(IntPtr serverHandle, EventMask eventMask, out EventMask eventFlags)
        {
            eventFlags = EventMask.None;
            if (eventMask == WinFrame.FlushEvent)
            {
                _flushed.Set();
            }
            else if (Interlocked.Exchange(ref _reported, 1) == 0)
            {
                eventFlags = EventMask.Connect | EventMask.Disconnect | EventMask.Logon | EventMask.Logoff | EventMask.StateChange;
            }
            else
            {
                _ = _flushed.Wait(Timeout);
            }

            return true;
        }

        /// <inheritdoc />
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void FreeMemory(IntPtr memory) => Marshal.FreeHGlobal(memory);

        /// <inheritdoc />
        public void Dispose()
        {
            _ = WinFrame.ExchangeApi(_previous);
            _flushed.Dispose();
        }
    }
}
