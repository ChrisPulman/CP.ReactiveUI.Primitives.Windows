// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CP.ReactiveUI.Primitives.Windows.Integrations;
using CP.ReactiveUI.Primitives.Windows.Integrations.Citrix.Host;
using CP.ReactiveUI.Primitives.Windows.Integrations.Citrix.Ipc;

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies that Citrix channels and session registrations are released when nobody can own them.</summary>
public sealed class CitrixLifetimeTests
{
    /// <summary>The channel opened by the fake driver.</summary>
    private const int Channel = 7;

    /// <summary>The longest time that a test waits for a background operation.</summary>
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(5);

    /// <summary>Verifies that a channel that opens after its subscription was disposed is closed.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ChannelOpenedAfterDisposalIsClosedAsync()
    {
        using var entered = new ManualResetEventSlim();
        using var release = new ManualResetEventSlim();
        using var driver = new FakeDriver { Opening = () => Hold(entered, release) };
        var observer = new CoreInteropCoverageTests.RecordingObserver<CitrixVirtualChannelSession>();

        var subscription = CitrixVirtualChannelIpc.DriverOpen(driver, CreateRequest()).Subscribe(observer);
        await Assert.That(entered.Wait(Timeout)).IsTrue();
        subscription.Dispose();
        release.Set();

        await Assert.That(driver.Closed.Wait(Timeout)).IsTrue();
        await Assert.That(driver.CloseCount).IsEqualTo(1);
        await Assert.That(observer.Values.Count).IsEqualTo(0);
        await Assert.That(observer.Error).IsNull();
    }

    /// <summary>Verifies that a result that needs no release is dropped after its subscription was disposed.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ResultAfterDisposalIsDroppedAsync()
    {
        using var entered = new ManualResetEventSlim();
        using var release = new ManualResetEventSlim();
        using var driver = new FakeDriver { Closing = () => Hold(entered, release) };
        var observer = new CoreInteropCoverageTests.RecordingObserver<CitrixVirtualChannelCloseResult>();

        var subscription = CitrixVirtualChannelIpc.DriverClose(driver, new(Channel)).Subscribe(observer);
        await Assert.That(entered.Wait(Timeout)).IsTrue();
        subscription.Dispose();
        release.Set();

        await Assert.That(driver.Closed.Wait(Timeout)).IsTrue();
        await Assert.That(observer.Values.Count).IsEqualTo(0);
    }

    /// <summary>Verifies that an opened channel is delivered and stays open.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task OpenedChannelIsDeliveredAsync()
    {
        using var driver = new FakeDriver();
        using var completed = new ManualResetEventSlim();
        var channels = new List<CitrixVirtualChannelHandle>();
        CitrixVirtualChannelHandle expected = new(Channel);

        using var subscription = CitrixVirtualChannelIpc.DriverOpen(driver, CreateRequest())
            .Subscribe(session => channels.Add(session.Channel), completed.Set);

        await Assert.That(completed.Wait(Timeout)).IsTrue();
        await Assert.That(channels.Count).IsEqualTo(1);
        await Assert.That(channels[0]).IsEqualTo(expected);
        await Assert.That(driver.CloseCount).IsEqualTo(0);
    }

    /// <summary>Verifies that a channel is closed when the driver has no streams for it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ChannelWithoutStreamsIsClosedAsync()
    {
        using var driver = new FakeDriver { HasIncomingData = false };
        var operation = driver.DriverOpenOperation(CreateRequest());

        await Assert.That(() => operation.Capture()).Throws<InvalidOperationException>();
        await Assert.That(driver.CloseCount).IsEqualTo(1);
        await Assert.That(() => CitrixVirtualChannelIpc.OpenSession(driver, CreateRequest(), CancellationToken.None)).Throws<InvalidOperationException>();
        await Assert.That(driver.CloseCount).IsEqualTo(Two);
    }

    /// <summary>Verifies that a failure to open a channel reaches the observer.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task FailedOpenReachesTheObserverAsync()
    {
        using var driver = new FakeDriver { HasIncomingData = false };
        using var observer = new ErrorObserver();

        using var subscription = CitrixVirtualChannelIpc.DriverOpen(driver, CreateRequest()).Subscribe(observer);

        await Assert.That(observer.Reported.Wait(Timeout)).IsTrue();
        await Assert.That(observer.Error).IsTypeOf<InvalidOperationException>();
        await Assert.That(driver.CloseCount).IsEqualTo(1);
    }

    /// <summary>Verifies that a failure to open a channel is dropped after its subscription was disposed.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task FailedOpenAfterDisposalIsDroppedAsync()
    {
        using var entered = new ManualResetEventSlim();
        using var release = new ManualResetEventSlim();
        using var driver = new FakeDriver { HasIncomingData = false, Opening = () => Hold(entered, release) };
        using var observer = new ErrorObserver();

        var subscription = CitrixVirtualChannelIpc.DriverOpen(driver, CreateRequest()).Subscribe(observer);
        await Assert.That(entered.Wait(Timeout)).IsTrue();
        subscription.Dispose();
        release.Set();

        await Assert.That(driver.Closed.Wait(Timeout)).IsTrue();
        await Assert.That(observer.Reported.Wait(TimeSpan.FromMilliseconds(Hundred))).IsFalse();
    }

    /// <summary>Verifies that a channel that did not open is not closed.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ChannelThatDidNotOpenIsNotClosedAsync()
    {
        using var driver = new FakeDriver { HasIncomingData = false, OpenStatus = CitrixVirtualChannelStatus.Failed };

        await Assert.That(() => driver.DriverOpenOperation(CreateRequest()).Capture()).Throws<InvalidOperationException>();
        await Assert.That(driver.CloseCount).IsEqualTo(0);
    }

    /// <summary>Verifies that a driver without an answer is reported.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task MissingOpenResultIsReportedAsync()
    {
        using var driver = new FakeDriver { OpenStatus = null };

        await Assert.That(() => driver.DriverOpenOperation(CreateRequest()).Capture()).Throws<InvalidOperationException>();
        await Assert.That(driver.CloseCount).IsEqualTo(0);
    }

    /// <summary>Verifies that a session registration ends once when its observer fails.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task RegistrationEndsWhenItsObserverFailsAsync()
    {
        var api = new FakeSessionNotificationApi();
        var observer = new FailingObserver();

        var subscription = CitrixHostSessionManagement
            .WTSRegisterSessionNotification(new(Channel), WtsSessionNotificationScope.ThisSession, api)
            .Subscribe(observer);
        subscription.Dispose();

        await Assert.That(observer.Error).IsTypeOf<InvalidOperationException>();
        await Assert.That(api.UnregisterCount).IsEqualTo(1);
    }

    /// <summary>Reports that an operation started and holds it.</summary>
    /// <param name="entered">Signals the start.</param>
    /// <param name="release">Lets the operation continue.</param>
    private static void Hold(ManualResetEventSlim entered, ManualResetEventSlim release)
    {
        entered.Set();
        release.Wait();
    }

    /// <summary>Creates an open request.</summary>
    /// <returns>The request.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static CitrixVirtualChannelOpenRequest CreateRequest() => new("CPTEST");

    /// <summary>Plays a virtual driver with adjustable answers.</summary>
    private sealed class FakeDriver : ICitrixVirtualDriverAdapter, IDisposable
    {
        /// <summary>The incoming data stream.</summary>
        private readonly ManualObservable<CitrixVirtualChannelData> _incomingData = new();

        /// <summary>The event stream.</summary>
        private readonly ManualObservable<CitrixVirtualChannelEvent> _events = new();

        /// <inheritdoc />
        public IObservable<CitrixVirtualChannelData> IncomingData => HasIncomingData ? _incomingData : null;

        /// <inheritdoc />
        public IObservable<CitrixVirtualChannelEvent> Events => _events;

        /// <summary>Gets a value indicating whether the driver has an incoming data stream.</summary>
        internal bool HasIncomingData { get; init; } = true;

        /// <summary>Gets the status of an open request, or <see langword="null" /> to give no answer.</summary>
        internal CitrixVirtualChannelStatus? OpenStatus { get; init; } = CitrixVirtualChannelStatus.Success;

        /// <summary>Gets the action that runs while a channel opens.</summary>
        internal Action Opening { get; init; } = static () => { };

        /// <summary>Gets the action that runs while a channel closes.</summary>
        internal Action Closing { get; init; } = static () => { };

        /// <summary>Gets the signal set when a channel was closed.</summary>
        internal ManualResetEventSlim Closed { get; } = new();

        /// <summary>Gets the number of close requests.</summary>
        internal int CloseCount { get; private set; }

        /// <inheritdoc />
        public CitrixVirtualChannelOpenResult DriverOpen(CitrixVirtualChannelOpenRequest request, CancellationToken cancellationToken)
        {
            Opening();
            return OpenStatus is { } status ? new(new(Channel), status) : null;
        }

        /// <inheritdoc />
        public CitrixVirtualChannelCloseResult DriverClose(CitrixVirtualChannelHandle channel, CancellationToken cancellationToken)
        {
            Closing();
            CloseCount++;
            Closed.Set();
            return new(channel, CitrixVirtualChannelStatus.Success);
        }

        /// <inheritdoc />
        /// <exception cref="NotSupportedException">The tests do not write.</exception>
        public CitrixVirtualChannelWriteResult DriverWrite(CitrixVirtualChannelWriteRequest request, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        /// <inheritdoc />
        /// <exception cref="NotSupportedException">The tests do not register features.</exception>
        public CitrixVirtualChannelFeatureRegistration VdRegisterFeature(CitrixVirtualChannelFeature feature, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        /// <inheritdoc />
        public void Dispose()
        {
            _incomingData.Dispose();
            _events.Dispose();
            Closed.Dispose();
        }
    }

    /// <summary>Waits for a failure.</summary>
    private sealed class ErrorObserver : IObserver<CitrixVirtualChannelSession>, IDisposable
    {
        /// <summary>Gets the signal set when a failure is reported.</summary>
        internal ManualResetEventSlim Reported { get; } = new();

        /// <summary>Gets the reported failure.</summary>
        internal Exception Error { get; private set; }

        /// <inheritdoc />
        /// <exception cref="NotSupportedException">The tests do not open a channel.</exception>
        public void OnCompleted() => throw new NotSupportedException();

        /// <inheritdoc />
        public void OnError(Exception error)
        {
            Error = error;
            Reported.Set();
        }

        /// <inheritdoc />
        /// <exception cref="NotSupportedException">The tests do not open a channel.</exception>
        public void OnNext(CitrixVirtualChannelSession value) => throw new NotSupportedException();

        /// <inheritdoc />
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Dispose() => Reported.Dispose();
    }

    /// <summary>Counts the registrations that end.</summary>
    private sealed class FakeSessionNotificationApi : IWtsSessionNotificationApi
    {
        /// <summary>Gets the number of registrations that ended.</summary>
        internal int UnregisterCount { get; private set; }

        /// <inheritdoc />
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool WTSRegisterSessionNotification(IntPtr windowHandle, WtsSessionNotificationScope scope) => true;

        /// <inheritdoc />
        public bool WTSUnRegisterSessionNotification(IntPtr windowHandle)
        {
            UnregisterCount++;
            return true;
        }

        /// <inheritdoc />
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int GetLastError() => 0;
    }

    /// <summary>Fails when it receives a registration.</summary>
    private sealed class FailingObserver : IObserver<WtsSessionNotificationRegistration>
    {
        /// <summary>Gets the reported failure.</summary>
        internal Exception Error { get; private set; }

        /// <inheritdoc />
        /// <exception cref="NotSupportedException">The registration never completes.</exception>
        public void OnCompleted() => throw new NotSupportedException();

        /// <inheritdoc />
        public void OnError(Exception error) => Error = error;

        /// <inheritdoc />
        /// <exception cref="InvalidOperationException">Always.</exception>
        public void OnNext(WtsSessionNotificationRegistration value) => throw new InvalidOperationException();
    }
}
