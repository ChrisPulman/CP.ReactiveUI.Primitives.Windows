// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using System.Net.NetworkInformation;
#if REACTIVE_TEST_SHIM
using CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring;
#else
using CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring;
#endif

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies the shared network change streams through supplied event hooks.</summary>
public sealed class NetworkChangeStreamTests
{
    /// <summary>The number of snapshots after two successful captures.</summary>
    private const int TwoSnapshots = 2;

    /// <summary>The number of hooks after every subscriber left and a new one arrived.</summary>
    private const int SecondHook = 2;

    /// <summary>The BCL data for a lost network, which has no public constructor.</summary>
    private static readonly NetworkAvailabilityEventArgs Unavailable = (NetworkAvailabilityEventArgs)
#if NETFRAMEWORK
        System.Runtime.Serialization.FormatterServices.GetUninitializedObject(typeof(NetworkAvailabilityEventArgs));
#else
        RuntimeHelpers.GetUninitializedObject(typeof(NetworkAvailabilityEventArgs));
#endif

    /// <summary>Verifies subscribers share one event hook, which exists only while there is a subscriber.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CreateAddressChanges_Subscribers_ShareOneHookAsync()
    {
        var source = new EventSource<NetworkAddressChangedEventHandler>();
        var snapshot = new NetworkSnapshot();
        var stream = NetworkMonitoring.CreateAddressChanges(source.Hook, source.Unhook, () => snapshot);
        var first = new CoreInteropCoverageTests.RecordingObserver<NetworkSnapshot>();
        var second = new CoreInteropCoverageTests.RecordingObserver<NetworkSnapshot>();
        await Assert.That(source.HookCount).IsEqualTo(0);

        var firstSubscription = stream.Subscribe(first);
        var secondSubscription = stream.Subscribe(second);
        source.Handler!(this, EventArgs.Empty);
        firstSubscription.Dispose();
        source.Handler!(this, EventArgs.Empty);

        await Assert.That(source.HookCount).IsEqualTo(1);
        await Assert.That(first.Values.Count).IsEqualTo(1);
        await Assert.That(first.Values[0]).IsSameReferenceAs(snapshot);
        await Assert.That(second.Values.Count).IsEqualTo(TwoSnapshots);

        secondSubscription.Dispose();
        await Assert.That(source.Handler).IsNull();
        using var later = stream.Subscribe(first);
        await Assert.That(source.HookCount).IsEqualTo(SecondHook);
    }

    /// <summary>Verifies a failed capture is skipped and does not end the shared stream.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CreateAddressChanges_FailedCapture_KeepsStreamAliveAsync()
    {
        var source = new EventSource<NetworkAddressChangedEventHandler>();
        var fail = true;
        var stream = NetworkMonitoring.CreateAddressChanges(
            source.Hook,
            source.Unhook,
            () => fail ? throw new NetworkInformationException() : new NetworkSnapshot());
        var observer = new CoreInteropCoverageTests.RecordingObserver<NetworkSnapshot>();
        using var subscription = stream.Subscribe(observer);

        source.Handler!(this, EventArgs.Empty);
        await Assert.That(observer.Values).IsEmpty();
        fail = false;
        source.Handler!(this, EventArgs.Empty);

        await Assert.That(observer.Values.Count).IsEqualTo(1);
        await Assert.That(observer.Error).IsNull();
    }

    /// <summary>Verifies availability changes reach every subscriber through one event hook.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CreateAvailabilityChanges_Subscribers_ReceiveAvailabilityAsync()
    {
        var source = new EventSource<NetworkAvailabilityChangedEventHandler>();
        var stream = NetworkMonitoring.CreateAvailabilityChanges(source.Hook, source.Unhook);
        var first = new CoreInteropCoverageTests.RecordingObserver<bool>();
        var second = new CoreInteropCoverageTests.RecordingObserver<bool>();
        using (stream.Subscribe(first))
        using (stream.Subscribe(second))
        {
            source.Handler!(this, Unavailable);
            source.Handler!(this, Unavailable);
        }

        await Assert.That(source.HookCount).IsEqualTo(1);
        await Assert.That(source.Handler).IsNull();
        await Assert.That(first.Values).IsEquivalentTo([false, false]);
        await Assert.That(second.Values).IsEquivalentTo([false, false]);
    }

    /// <summary>Verifies that observers that throw end alone, and that nothing is thrown on the thread that raises the network event.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ThrowingObservers_EndAloneAsync()
    {
        var addresses = new EventSource<NetworkAddressChangedEventHandler>();
        var availability = new EventSource<NetworkAvailabilityChangedEventHandler>();

        await SharedStreamAssertions.ThrowingObserversEndAloneAsync(
            NetworkMonitoring.CreateAddressChanges(addresses.Hook, addresses.Unhook, static () => new()),
            () => addresses.Handler!(this, EventArgs.Empty));
        await SharedStreamAssertions.ThrowingObserversEndAloneAsync(
            NetworkMonitoring.CreateAvailabilityChanges(availability.Hook, availability.Unhook),
            () => availability.Handler!(this, Unavailable));

        await Assert.That(addresses.HookCount).IsEqualTo(1);
        await Assert.That(addresses.Handler).IsNull();
        await Assert.That(availability.HookCount).IsEqualTo(1);
        await Assert.That(availability.Handler).IsNull();
    }

    /// <summary>Verifies that an unexpected capture failure reaches the observers, and that the next observer starts the stream again.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CreateAddressChanges_UnexpectedFailure_EndsTheStreamWithItsErrorAsync()
    {
        var source = new EventSource<NetworkAddressChangedEventHandler>();
        var failure = new InvalidOperationException("capture");
        var fail = true;
        var stream = NetworkMonitoring.CreateAddressChanges(source.Hook, source.Unhook, () => fail ? throw failure : new NetworkSnapshot());
        var first = new CoreInteropCoverageTests.RecordingObserver<NetworkSnapshot>();
        var second = new CoreInteropCoverageTests.RecordingObserver<NetworkSnapshot>();
        using var firstSubscription = stream.Subscribe(first);

        source.Handler!(this, EventArgs.Empty);
        await Assert.That(first.Error).IsSameReferenceAs(failure);
        await Assert.That(source.Handler).IsNull();

        fail = false;
        using var secondSubscription = stream.Subscribe(second);
        source.Handler!(this, EventArgs.Empty);
        await Assert.That(second.Values.Count).IsEqualTo(1);
        await Assert.That(source.HookCount).IsEqualTo(SecondHook);
    }

    /// <summary>Verifies the public streams hook and unhook the BCL events without an initial value.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task PublicStreams_WithoutChange_EmitNothingAsync()
    {
        var addresses = new CoreInteropCoverageTests.RecordingObserver<NetworkSnapshot>();
        var availability = new CoreInteropCoverageTests.RecordingObserver<bool>();
        using (NetworkMonitoring.ObserveAddressChanges().Subscribe(addresses))
        using (NetworkMonitoring.ObserveAvailabilityChanges().Subscribe(availability))
        {
            await Assert.That(addresses.Error).IsNull();
            await Assert.That(availability.Error).IsNull();
        }

        await Assert.That(addresses.Completed).IsFalse();
        await Assert.That(availability.Completed).IsFalse();
    }

    /// <summary>Records the handler of a fixture event.</summary>
    /// <typeparam name="T">The handler type.</typeparam>
    private sealed class EventSource<T>
        where T : Delegate
    {
        /// <summary>Gets the hooked handler, or null when nothing is hooked.</summary>
        internal T? Handler { get; private set; }

        /// <summary>Gets the number of hooks.</summary>
        internal int HookCount { get; private set; }

        /// <summary>Hooks a handler.</summary>
        /// <param name="handler">The handler.</param>
        internal void Hook(T handler)
        {
            Handler = handler;
            HookCount++;
        }

        /// <summary>Unhooks the current handler.</summary>
        /// <param name="handler">The handler.</param>
        internal void Unhook(T handler) => Handler = Handler == handler ? null : Handler;
    }
}
