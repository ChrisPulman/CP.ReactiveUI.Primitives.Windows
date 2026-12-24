// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#if REACTIVE_TEST_SHIM
using CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring;
#else
using CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring;
#endif

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies combined snapshots and the lifetime of their providers.</summary>
public sealed class SystemSnapshotSamplerTests
{
    /// <summary>Verifies snapshots are numbered, and a released sampler takes no more of them.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task Capture_AfterDispose_ThrowsAsync()
    {
        var sampler = new SystemSnapshotSampler(new SystemMonitorOptions());
        var first = sampler.Capture();
        var second = sampler.Capture();
        sampler.Dispose();
        sampler.Dispose();

        await Assert.That(first.Sequence).IsEqualTo(1L);
        await Assert.That(second.Sequence).IsEqualTo(1L + 1);
        await Assert.That(second.Timestamp >= first.Timestamp).IsTrue();
        await Assert.That(sampler.Capture).Throws<ObjectDisposedException>();
    }

    /// <summary>Verifies the thermal section reports its query with and without vendor sensors.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task Capture_Thermals_ReportsQueryAndVendorSensorsAsync()
    {
        const string SensorId = "fixture";
        var firmware = WindowsSystem.Monitor().WithThermals();
        var provider = new VendorSensors(SensorId);
        var vendor = firmware.WithThermals(() => provider);
        var plain = firmware.Capture().Thermals;
        var enriched = vendor.Capture().Thermals;

        await Assert.That(plain.Status).IsEqualTo(MonitoringStatus.Available);
        await Assert.That(plain.Value.ThermalZones.Rows.Count).IsEqualTo(plain.Value.Sensors.Count);
        await Assert.That(enriched.Status).IsEqualTo(MonitoringStatus.Available);
        await Assert.That(enriched.Value.Sensors[enriched.Value.Sensors.Count - 1].SensorId).IsEqualTo(SensorId);
        await Assert.That(provider.DisposeCount).IsEqualTo(1);
    }

    /// <summary>Reports one vendor sensor.</summary>
    /// <param name="sensorId">The sensor identifier.</param>
    private sealed class VendorSensors(string sensorId) : IThermalSensorProvider, IDisposable
    {
        /// <summary>Gets the number of releases.</summary>
        internal int DisposeCount { get; private set; }

        /// <inheritdoc />
        public IReadOnlyList<ThermalSensorSample> Capture() => [new() { SensorId = sensorId }];

        /// <inheritdoc />
        public void Dispose() => DisposeCount++;
    }
}
