// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#if REACTIVE_TEST_SHIM
using CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring;
#else
using CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring;
#endif

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies native power status sentinel interpretation.</summary>
public sealed class PowerMonitoringTests
{
    /// <summary>Verifies Windows reports a coherent power state and the active scheme.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task Capture_Windows_ReportsActiveSchemeAsync()
    {
        const byte fullCharge = 100;
        var sample = PowerMonitoring.Capture();

        await Assert.That(sample.ActivePlanId).IsEqualTo(PowerPlans.GetActive().Id);
        await Assert.That(sample.BatteryChargePercent is null or <= fullCharge).IsTrue();
        await Assert.That(sample.Timestamp.Offset).IsEqualTo(TimeSpan.Zero);
    }

    /// <summary>Verifies the stream starts with a current sample.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task Observe_Windows_EmitsSampleAsync()
    {
        var before = TimeProvider.System.GetUtcNow();
        var sample = await FirstSample.ReadAsync(PowerMonitoring.Observe(TimeSpan.FromSeconds(1)));

        await Assert.That(sample.Timestamp >= before).IsTrue();
        await Assert.That(sample.ActivePlanId).IsNotEqualTo(Guid.Empty);
    }

    /// <summary>Verifies a failed status read keeps its Windows error, and the error of an earlier call is ignored after success.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task ThrowIfFailed_NativeResult_ReportsErrorAsync()
    {
        const int accessDenied = 5;
        var error = await Assert.That(static () => PowerMonitoring.ThrowIfFailed(0, accessDenied)).Throws<NativeWin32Exception>();

        await Assert.That(error.NativeErrorCode).IsEqualTo(accessDenied);
        await Assert.That(static () => PowerMonitoring.ThrowIfFailed(1, accessDenied)).ThrowsNothing();
    }

    /// <summary>Unknown native battery fields remain unavailable.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task Convert_UnknownBatteryFields_RemainUnavailable()
    {
        var sample = PowerMonitoring.Convert(
            new PowerStatus { AcLineStatus = byte.MaxValue, BatteryFlag = byte.MaxValue, BatteryLifePercent = byte.MaxValue, BatteryLifeTime = uint.MaxValue, BatteryFullLifeTime = uint.MaxValue },
            Guid.Empty);
        await Assert.That(sample.Connection).IsEqualTo(PowerConnection.Unknown);
        await Assert.That(sample.BatteryFlags).IsNull();
        await Assert.That(sample.BatteryChargePercent).IsNull();
        await Assert.That(sample.BatteryLifeRemaining).IsNull();
        await Assert.That(sample.BatteryFullLifetime).IsNull();
        await Assert.That(sample.HasBattery).IsNull();
        await Assert.That(sample.IsCharging).IsNull();
    }

    /// <summary>Reported charge and lifetime retain their native units.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task Convert_ReportedBatteryFields_PreserveValues()
    {
        const byte charge = 50;
        const uint seconds = 3600;
        var id = Guid.NewGuid();
        var sample = PowerMonitoring.Convert(
            new PowerStatus { AcLineStatus = 1, BatteryLifePercent = charge, BatteryFlag = (byte)PowerBatteryFlags.Charging, BatteryLifeTime = seconds, SystemStatusFlag = 1 },
            id);
        await Assert.That(sample.Connection).IsEqualTo(PowerConnection.Online);
        await Assert.That(sample.BatteryChargePercent).IsEqualTo(charge);
        await Assert.That(sample.BatteryLifeRemaining).IsEqualTo(TimeSpan.FromSeconds(seconds));
        await Assert.That(sample.IsEnergySaverEnabled).IsTrue();
        await Assert.That(sample.HasBattery).IsTrue();
        await Assert.That(sample.IsCharging).IsTrue();
        await Assert.That(sample.ActivePlanId).IsEqualTo(id);
    }
}
