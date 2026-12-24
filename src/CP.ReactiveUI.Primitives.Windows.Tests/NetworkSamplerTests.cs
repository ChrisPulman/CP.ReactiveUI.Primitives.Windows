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

/// <summary>Verifies rates between captures and isolated adapter failures through supplied interfaces.</summary>
public sealed class NetworkSamplerTests
{
    /// <summary>The identifier of the readable adapter.</summary>
    private const string AdapterId = "adapter";

    /// <summary>The identifier of the adapter that cannot be read.</summary>
    private const string RemovedId = "removed";

    /// <summary>The link speed of the readable adapter in bits per second.</summary>
    private const long LinkSpeed = 8_000L;

    /// <summary>The seconds between two captures.</summary>
    private const int ElapsedSeconds = 2;

    /// <summary>The bytes received between two captures.</summary>
    private const long ReceivedBytes = 1_000L;

    /// <summary>The bytes sent between two captures.</summary>
    private const long SentBytes = 200L;

    /// <summary>The expected incoming bytes per second.</summary>
    private const double ReceiveRate = 500D;

    /// <summary>The expected outgoing bytes per second.</summary>
    private const double SendRate = 100D;

    /// <summary>The expected incoming link utilization.</summary>
    private const double ReceivePercent = 50D;

    /// <summary>The expected outgoing link utilization.</summary>
    private const double SendPercent = 10D;

    /// <summary>Verifies the second capture derives rates and utilization from the elapsed time.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task Capture_SecondSample_CalculatesRatesAsync()
    {
        var (first, second) = CaptureTwice(LinkSpeed);

        await Assert.That(first.ReceiveBytesPerSecond).IsNull();
        await Assert.That(first.ReceiveUtilizationPercent).IsNull();
        await Assert.That(second.ReceiveBytesPerSecond).IsEqualTo(ReceiveRate);
        await Assert.That(second.SendBytesPerSecond).IsEqualTo(SendRate);
        await Assert.That(second.ReceiveUtilizationPercent).IsEqualTo(ReceivePercent);
        await Assert.That(second.SendUtilizationPercent).IsEqualTo(SendPercent);
    }

    /// <summary>Verifies an adapter without a known speed reports rates and no utilization.</summary>
    /// <param name="speed">The reported link speed.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(0L)]
    [Arguments(-1L)]
    public async Task Capture_UnknownSpeed_HasNoUtilizationAsync(long speed)
    {
        var (_, second) = CaptureTwice(speed);

        await Assert.That(second.ReceiveBytesPerSecond).IsEqualTo(ReceiveRate);
        await Assert.That(second.ReceiveUtilizationPercent).IsNull();
        await Assert.That(second.SendUtilizationPercent).IsNull();
    }

    /// <summary>Verifies a wireless adapter that changes its link speed keeps its rates, with the utilization of the current speed.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task Capture_ChangedSpeed_KeepsRatesAsync()
    {
        const long factor = 2;
        var (_, second) = CaptureTwice(CreateSample(LinkSpeed, 0, 0), CreateSample(LinkSpeed * factor, ReceivedBytes, SentBytes));

        await Assert.That(second.ReceiveBytesPerSecond).IsEqualTo(ReceiveRate);
        await Assert.That(second.SendBytesPerSecond).IsEqualTo(SendRate);
        await Assert.That(second.ReceiveUtilizationPercent).IsEqualTo(ReceivePercent / factor);
        await Assert.That(second.SendUtilizationPercent).IsEqualTo(SendPercent / factor);
    }

    /// <summary>Verifies an adapter whose counters restart reports neither rates nor utilization.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task Capture_RestartedCounters_HasNoRatesAsync()
    {
        var (_, second) = CaptureTwice(CreateSample(LinkSpeed, ReceivedBytes, SentBytes), CreateSample(LinkSpeed, 0, 0));

        await Assert.That(second.ReceiveBytesPerSecond).IsNull();
        await Assert.That(second.SendBytesPerSecond).IsNull();
        await Assert.That(second.ReceiveUtilizationPercent).IsNull();
        await Assert.That(second.SendUtilizationPercent).IsNull();
    }

    /// <summary>Verifies an adapter that cannot be read is reported without hiding the others.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task Capture_UnreadableAdapter_RecordsErrorAsync()
    {
        var failure = new NetworkInformationException();
        using var sampler = new NetworkSampler(
            static () => [new FakeAdapter(RemovedId), new FakeAdapter(AdapterId)],
            adapter => adapter.Id == RemovedId ? throw failure : new() { Id = adapter.Id },
            new ManualClock());
        var snapshot = sampler.Capture();

        await Assert.That(snapshot.Errors.Count).IsEqualTo(1);
        await Assert.That(snapshot.Errors[0]).IsEqualTo($"{RemovedId}: {failure.Message}");
        await Assert.That(snapshot.Interfaces.Count).IsEqualTo(1);
        await Assert.That(snapshot.Interfaces[0].Id).IsEqualTo(AdapterId);
    }

    /// <summary>Verifies DHCP is unknown without IPv4 support or IPv4 properties.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ReadDhcpEnabled_WithoutIpv4Properties_IsUnknownAsync()
    {
        await Assert.That(NetworkSampler.ReadDhcpEnabled(false, static () => throw new NetworkInformationException())).IsNull();
        await Assert.That(NetworkSampler.ReadDhcpEnabled(true, static () => null!)).IsNull();
    }

    /// <summary>Captures an adapter before and after its counters advance.</summary>
    /// <param name="speed">The link speed in bits per second.</param>
    /// <returns>Both adapter snapshots.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static (NetworkInterfaceSnapshot First, NetworkInterfaceSnapshot Second) CaptureTwice(long speed) =>
        CaptureTwice(CreateSample(speed, 0, 0), CreateSample(speed, ReceivedBytes, SentBytes));

    /// <summary>Captures an adapter twice.</summary>
    /// <param name="first">The first sample of the adapter.</param>
    /// <param name="second">The second sample of the adapter.</param>
    /// <returns>Both adapter snapshots, with their rates.</returns>
    private static (NetworkInterfaceSnapshot First, NetworkInterfaceSnapshot Second) CaptureTwice(NetworkInterfaceSnapshot first, NetworkInterfaceSnapshot second)
    {
        var clock = new ManualClock();
        var samples = new Queue<NetworkInterfaceSnapshot>([first, second]);
        using var sampler = new NetworkSampler(static () => [new FakeAdapter(AdapterId)], _ => samples.Dequeue(), clock);
        var before = sampler.Capture();
        clock.Elapsed = TimeSpan.FromSeconds(ElapsedSeconds);
        return (before.Interfaces[0], sampler.Capture().Interfaces[0]);
    }

    /// <summary>Creates a sample of a connected adapter.</summary>
    /// <param name="speed">The link speed in bits per second.</param>
    /// <param name="received">The bytes received.</param>
    /// <param name="sent">The bytes sent.</param>
    /// <returns>The sample.</returns>
    private static NetworkInterfaceSnapshot CreateSample(long speed, long received, long sent) => new()
    {
        Id = AdapterId,
        Status = OperationalStatus.Up,
        LinkSpeedBitsPerSecond = speed,
        BytesReceived = received,
        BytesSent = sent,
    };

    /// <summary>Provides an adapter that only has an identifier.</summary>
    /// <param name="id">The identifier.</param>
    private sealed class FakeAdapter(string id) : NetworkInterface
    {
        /// <inheritdoc />
        public override string Id => id;
    }

    /// <summary>Supplies the elapsed time that a test sets.</summary>
    private sealed class ManualClock : TimeProvider
    {
        /// <inheritdoc />
        public override long TimestampFrequency => TimeSpan.TicksPerSecond;

        /// <summary>Gets or sets the time since the clock started.</summary>
        internal TimeSpan Elapsed { get; set; }

        /// <inheritdoc />
        public override long GetTimestamp() => Elapsed.Ticks;
    }
}
