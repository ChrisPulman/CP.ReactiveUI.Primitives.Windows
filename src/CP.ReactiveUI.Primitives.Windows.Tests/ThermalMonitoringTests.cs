// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
#if REACTIVE_TEST_SHIM
using CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring;
#else
using CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring;
#endif

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Tests ACPI unit conversion without equating thermal zones to CPU cores.</summary>
public class ThermalMonitoringTests
{
    /// <summary>The identifier of the vendor sensor.</summary>
    private const string VendorSensorId = "vendor";

    /// <summary>Verifies zones keep missing readings unavailable, and vendor sensors follow them.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task Combine_ZonesAndProvider_PreservesAvailability()
    {
        const uint Reading = 3000;
        const string ZoneName = @"ACPI\ThermalZone\TZ00_0";
        const string TemperatureProperty = "CurrentTemperature";
        var zones = new WmiQueryResult(
            WmiQueryStatus.Available,
            [FakeWmiConnection.CreateRow(("InstanceName", ZoneName), (TemperatureProperty, Reading)), FakeWmiConnection.CreateRow((TemperatureProperty, 0U))]);
        var before = TimeProvider.System.GetUtcNow();
        var snapshot = ThermalMonitoring.Combine(zones, new VendorSensors());
        var firmware = ThermalMonitoring.Combine(zones, null);
        ThermalSensorSample[] sensors = [.. snapshot.Sensors];

        await Assert.That(snapshot.Timestamp >= before).IsTrue();
        await Assert.That(snapshot.ThermalZones).IsSameReferenceAs(zones);
        await Assert.That(string.Join("|", Array.ConvertAll(sensors, static sensor => sensor.SensorId))).IsEqualTo($"{ZoneName}||{VendorSensorId}");
        await Assert.That(firmware.Sensors.Count).IsEqualTo(zones.Rows.Count);
        await Assert.That(firmware.Sensors[0].Value).IsEqualTo(ThermalMonitoring.Celsius(Reading));
        await Assert.That(firmware.Sensors[0].Unit).IsEqualTo("Celsius");
        await Assert.That(firmware.Sensors[0].Provider).IsEqualTo("MSAcpi_ThermalZoneTemperature");
        await Assert.That(firmware.Sensors[0].Status).IsEqualTo(WmiQueryStatus.Available);
        await Assert.That(firmware.Sensors[1].Value).IsNull();
        await Assert.That(firmware.Sensors[1].Status).IsEqualTo(WmiQueryStatus.Unavailable);
    }

    /// <summary>Verifies Windows answers the zone query, and every zone becomes a sensor.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task Capture_Windows_ReportsZones()
    {
        var snapshot = ThermalMonitoring.Capture();
        using var sampler = new ThermalProviderSampler(static () => new VendorSensors());
        var sampled = sampler.Capture();

        await Assert.That(snapshot.Sensors.Count).IsEqualTo(snapshot.ThermalZones.Rows.Count);
        await Assert.That(sampled.Sensors[sampled.Sensors.Count - 1].SensorId).IsEqualTo(VendorSensorId);
    }

    /// <summary>Verifies streams start with a sample and leave the provider to its caller.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task Observe_Windows_EmitsSample()
    {
        var provider = new VendorSensors();
        var firmware = await FirstSample.ReadAsync(ThermalMonitoring.Observe(TimeSpan.FromMinutes(1)));
        var vendor = await FirstSample.ReadAsync(ThermalMonitoring.Observe(TimeSpan.FromMinutes(1), provider));

        await Assert.That(firmware.Sensors.Count).IsEqualTo(firmware.ThermalZones.Rows.Count);
        await Assert.That(vendor.Sensors[vendor.Sensors.Count - 1].SensorId).IsEqualTo(VendorSensorId);
        await Assert.That(provider.DisposeCount).IsEqualTo(0);
    }

    /// <summary>Verifies a factory that creates no provider is rejected.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ThermalProviderSampler_NoProvider_Throws() =>
        await Assert.That(static () => new ThermalProviderSampler(static () => null!)).Throws<InvalidOperationException>();

    /// <summary>Verifies ACPI tenths Kelvin convert to Celsius.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task AcpiTemperatureConvertsTenthsKelvin()
    {
        const uint Reading = 3000;
        const double Expected = 26.85D;
        const double Tolerance = 0.00001D;
        var value = ThermalMonitoring.Celsius(Reading);
        await Assert.That(value.HasValue).IsTrue();
        await Assert.That(Math.Abs(value.GetValueOrDefault() - Expected) < Tolerance).IsTrue();
    }

    /// <summary>Verifies absent and zero readings remain unavailable.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task MissingThermalTemperatureDoesNotCreateReading()
    {
        await Assert.That(ThermalMonitoring.Celsius(null)).IsNull();
        await Assert.That(ThermalMonitoring.Celsius(0)).IsNull();
    }

    /// <summary>Reports one vendor sensor.</summary>
    private sealed class VendorSensors : IThermalSensorProvider, IDisposable
    {
        /// <summary>Gets the number of releases.</summary>
        internal int DisposeCount { get; private set; }

        /// <inheritdoc />
        public IReadOnlyList<ThermalSensorSample> Capture() => [new() { SensorId = VendorSensorId }];

        /// <inheritdoc />
        public void Dispose() => DisposeCount++;
    }
}
