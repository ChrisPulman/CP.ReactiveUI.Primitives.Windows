// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CP.ReactiveUI.Primitives.Windows.Integrations.Citrix.Ipc;

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies the values, sessions and streams of Citrix virtual channels.</summary>
public sealed class CitrixVirtualChannelTests
{
    /// <summary>The identifier of the observed channel.</summary>
    private const long ChannelValue = 7L;

    /// <summary>The name of every feature.</summary>
    private const string FeatureName = "feature";

    /// <summary>The longest time that a test waits for a background operation.</summary>
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(5);

    /// <summary>Verifies that handles are equal when their identifiers are.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task HandlesCompareTheirIdentifiersAsync()
    {
        CitrixVirtualChannelHandle channel = new(ChannelValue);
        CitrixVirtualChannelHandle same = new(ChannelValue);
        object boxed = same;

        await Assert.That(channel != same).IsFalse();
        await Assert.That(channel != CitrixVirtualChannelHandle.Empty).IsTrue();
        await Assert.That(channel.Equals(boxed)).IsTrue();
        await Assert.That(channel.Equals((object)ChannelValue)).IsFalse();
        await Assert.That(channel.GetHashCode()).IsEqualTo(same.GetHashCode());
        await Assert.That(channel.ToString()).IsEqualTo("7");
        await Assert.That(channel.HasValue).IsTrue();
        await Assert.That(CitrixVirtualChannelHandle.Empty.HasValue).IsFalse();
        await Assert.That(CitrixVirtualChannelHandle.Empty.Value).IsEqualTo(0L);
    }

    /// <summary>Verifies that received data and feature metadata keep their own copy of the bytes.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task PayloadsAreIndependentCopiesAsync()
    {
        byte[] source = [One, Two, Three];
        var data = new CitrixVirtualChannelData(new(ChannelValue), source);
        var feature = new CitrixVirtualChannelFeature(FeatureName, new(One, Two), source);
        source[0] = Ten;
        data.CopyPayload()[1] = Ten;
        feature.CopyMetadata()[1] = Ten;

        await Assert.That(data.PayloadLength).IsEqualTo(Three);
        await Assert.That(string.Join(",", data.CopyPayload())).IsEqualTo("1,2,3");
        await Assert.That(feature.MetadataLength).IsEqualTo(Three);
        await Assert.That(string.Join(",", feature.CopyMetadata())).IsEqualTo("1,2,3");
    }

    /// <summary>Verifies that a feature without metadata has none.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task FeatureWithoutMetadataIsEmptyAsync()
    {
        var feature = new CitrixVirtualChannelFeature(FeatureName, new(One, Two));

        await Assert.That(feature.Name).IsEqualTo(FeatureName);
        await Assert.That(feature.Version).IsEqualTo(new(One, Two));
        await Assert.That(feature.MetadataLength).IsEqualTo(0);
        await Assert.That(feature.CopyMetadata().Length).IsEqualTo(0);
    }

    /// <summary>Verifies that a session without a channel has nothing to close.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SessionWithoutChannelIsNotClosedByTheDriverAsync()
    {
        var driver = new FakeVirtualDriver();
        using var session = new CitrixVirtualChannelSession(driver, new(CitrixVirtualChannelHandle.Empty, CitrixVirtualChannelStatus.Success));

        var result = session.Close();

        await Assert.That(result.Status).IsEqualTo(CitrixVirtualChannelStatus.InvalidParameter);
        await Assert.That(result.Channel).IsEqualTo(CitrixVirtualChannelHandle.Empty);
        await Assert.That(session.IsOpen).IsTrue();
        await Assert.That(driver.Calls.Count).IsEqualTo(0);
    }

    /// <summary>Verifies that the disposal of a session that did not open does not reach the driver.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SessionThatDidNotOpenIsNotClosedByDisposalAsync()
    {
        var driver = new FakeVirtualDriver();
        var session = new CitrixVirtualChannelSession(driver, new(new(ChannelValue), CitrixVirtualChannelStatus.Failed));

        session.Dispose();

        await Assert.That(session.IsOpen).IsFalse();
        await Assert.That(session.OpenResult.Status).IsEqualTo(CitrixVirtualChannelStatus.Failed);
        await Assert.That(driver.Calls.Count).IsEqualTo(0);
    }

    /// <summary>Verifies that a driver without a stream is reported, and that its opened channel is closed.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DriverWithoutEventStreamIsReportedAsync()
    {
        var driver = new FakeVirtualDriver { Events = null };

        await Assert.That(() => CitrixVirtualChannelIpc.ObserveEvents(driver)).Throws<InvalidOperationException>();
        await Assert.That(() => CitrixVirtualChannelIpc.OpenSession(driver, new("CPTEST"), CancellationToken.None)).Throws<InvalidOperationException>();
        await Assert.That(string.Join("|", driver.Calls)).IsEqualTo("open CPTEST|close 7");
    }

    /// <summary>Verifies that the end of the driver stream ends the stream of a channel.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ChannelStreamEndsWithTheDriverStreamAsync()
    {
        using var source = new ManualObservable<CitrixVirtualChannelData>();
        var driver = new FakeVirtualDriver { IncomingData = source };
        var observer = new CoreInteropCoverageTests.RecordingObserver<CitrixVirtualChannelData>();
        using var subscription = CitrixVirtualChannelIpc.ObserveIncomingData(driver, new(ChannelValue)).Subscribe(observer);

        source.OnNext(new(new(ChannelValue + 1L), [One]));
        source.OnNext(new(new(ChannelValue), [Two]));
        await Assert.That(observer.Completed).IsFalse();
        source.Complete();

        await Assert.That(observer.Completed).IsTrue();
        await Assert.That(observer.Error).IsNull();
        await Assert.That(observer.Values.Count).IsEqualTo(1);
        await Assert.That(observer.Values[0].CopyPayload()[0]).IsEqualTo((byte)Two);
    }

    /// <summary>Verifies that the failure of the driver stream reaches the observer of a channel.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ChannelStreamFailsWithTheDriverStreamAsync()
    {
        var failure = new InvalidOperationException("The driver was unloaded.");
        var driver = new FakeVirtualDriver { Events = new FailingStream(failure) };
        var observer = new CoreInteropCoverageTests.RecordingObserver<CitrixVirtualChannelEvent>();

        using var subscription = CitrixVirtualChannelIpc.ObserveEvents(driver, new(ChannelValue)).Subscribe(observer);

        await Assert.That(observer.Error).IsSameReferenceAs(failure);
        await Assert.That(observer.Completed).IsFalse();
        await Assert.That(observer.Values.Count).IsEqualTo(0);
    }

    /// <summary>Verifies that the second disposal of a subscription is ignored while its canceled operation still runs.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SecondDisposalOfASubscriptionIsIgnoredAsync()
    {
        using var entered = new ManualResetEventSlim();
        using var release = new ManualResetEventSlim();
        var driver = new FakeVirtualDriver { Writing = () => Hold(entered, release) };
        var observer = new CoreInteropCoverageTests.RecordingObserver<CitrixVirtualChannelWriteResult>();
        var subscription = CitrixVirtualChannelIpc.DriverWrite(driver, new(new(ChannelValue), [One])).Subscribe(observer);
        await Assert.That(entered.Wait(Timeout)).IsTrue();
        var token = driver.LastToken;

        await Assert.That(token.IsCancellationRequested).IsFalse();
        subscription.Dispose();
        await Assert.That(token.IsCancellationRequested).IsTrue();
        await Assert.That(subscription.Dispose).ThrowsNothing();
        await Assert.That(IsReleased(token)).IsFalse();
        release.Set();

        await Assert.That(SpinWait.SpinUntil(() => IsReleased(token), Timeout)).IsTrue();
        await Assert.That(observer.Values.Count).IsEqualTo(0);
        await Assert.That(observer.Completed).IsFalse();
        await Assert.That(observer.Error).IsNull();
    }

    /// <summary>Determines whether the source of a token was disposed, which is the last step of an operation.</summary>
    /// <param name="token">The cancellation token of the operation.</param>
    /// <returns><see langword="true" /> when the operation ended.</returns>
    private static bool IsReleased(CancellationToken token)
    {
        try
        {
            _ = token.WaitHandle;
            return false;
        }
        catch (ObjectDisposedException)
        {
            return true;
        }
    }

    /// <summary>Reports that an operation started and holds it.</summary>
    /// <param name="entered">Signals the start.</param>
    /// <param name="release">Lets the operation continue.</param>
    private static void Hold(ManualResetEventSlim entered, ManualResetEventSlim release)
    {
        entered.Set();
        _ = release.Wait(Timeout);
    }

    /// <summary>Fails every subscription.</summary>
    /// <param name="failure">The failure.</param>
    private sealed class FailingStream(Exception failure) : IObservable<CitrixVirtualChannelEvent>
    {
        /// <inheritdoc />
        public IDisposable Subscribe(IObserver<CitrixVirtualChannelEvent> observer)
        {
            observer.OnError(failure);
            return Scope.Empty;
        }
    }
}
