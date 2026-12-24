// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#if REACTIVE_TEST_SHIM
using CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring;
#else
using CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring;
#endif

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies fluent selection, provider isolation, and subscription lifetimes.</summary>
public sealed class SystemMonitorBuilderTests
{
    /// <summary>The expected second sample.</summary>
    private const int SecondSample = 2;

    /// <summary>The expected first subscription history.</summary>
    private static readonly int[] FirstHistory = [1, SecondSample];

    /// <summary>The expected second subscription history.</summary>
    private static readonly int[] SecondHistory = [1];

    /// <summary>Verifies fluent configurations do not modify earlier configurations.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ConfigurationIsImmutableAndEmptyCaptureDoesNotOpenProvidersAsync()
    {
        var empty = WindowsSystem.Monitor();
        var selected = empty.WithCpu().WithMemory();
        var snapshot = empty.Capture();

        await Assert.That(empty.Sections).IsEqualTo(MonitoringSections.None);
        await Assert.That(selected.Sections).IsEqualTo(MonitoringSections.Cpu | MonitoringSections.Memory);
        await Assert.That(snapshot.Sequence).IsEqualTo(1L);
        await Assert.That(snapshot.Cpu.Status).IsEqualTo(MonitoringStatus.NotRequested);
        await Assert.That(snapshot.Memory.Value).IsNull();
        await Assert.That(() => empty.Every(TimeSpan.Zero)).Throws<ArgumentOutOfRangeException>();
        await Assert.That(() => empty.RefreshHardwareEvery(TimeSpan.FromMilliseconds(-1))).Throws<ArgumentOutOfRangeException>();
    }

    /// <summary>Verifies each method selects only its own section, and sections add up.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SectionMethods_EachSection_SelectsItAsync()
    {
        var empty = WindowsSystem.Monitor();
        await Assert.That(empty.WithNetwork().Sections).IsEqualTo(MonitoringSections.Network);
        await Assert.That(empty.WithStorage().Sections).IsEqualTo(MonitoringSections.Storage);
        await Assert.That(empty.WithGraphics().Sections).IsEqualTo(MonitoringSections.Graphics);
        await Assert.That(empty.WithPower().Sections).IsEqualTo(MonitoringSections.Power);
        await Assert.That(empty.WithHardware().Sections).IsEqualTo(MonitoringSections.Hardware);
        await Assert.That(empty.WithThermals().Sections).IsEqualTo(MonitoringSections.Thermals);
        await Assert.That(empty.WithServices().Sections).IsEqualTo(MonitoringSections.Services);

        var every = empty.WithCpu().WithMemory().WithProcesses().WithNetwork().WithStorage().WithGraphics().WithPower().WithHardware().WithThermals().WithServices();
        await Assert.That(every.Sections).IsEqualTo(empty.WithAll().Sections);
        await Assert.That(every.WithoutSections(MonitoringSections.All & ~MonitoringSections.Power).Sections).IsEqualTo(MonitoringSections.Power);
        await Assert.That(every.Sections).IsEqualTo(MonitoringSections.All);
    }

    /// <summary>Verifies arguments that select nothing real are rejected.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Selection_InvalidArguments_ThrowsAsync()
    {
        const MonitoringSections unknown = (MonitoringSections)((int)MonitoringSections.All + 1);
        var empty = WindowsSystem.Monitor();
        await Assert.That(() => empty.WithSections(unknown)).Throws<ArgumentOutOfRangeException>();
        await Assert.That(() => empty.WithoutSections(unknown)).Throws<ArgumentOutOfRangeException>();
        await Assert.That(() => empty.WithProcesses(0)).Throws<ArgumentOutOfRangeException>();
        await Assert.That(() => empty.WithThermals(null)).Throws<ArgumentNullException>();
        await Assert.That(() => empty.RefreshThermalsEvery(TimeSpan.Zero)).Throws<ArgumentOutOfRangeException>();
    }

    /// <summary>Verifies each interval changes only its own setting, and firmware zones keep an earlier vendor provider.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Intervals_AndVendorSensors_AreKeptAsync()
    {
        var interval = TimeSpan.FromSeconds(SecondSample);
        var hardware = TimeSpan.FromHours(1);
        var thermals = TimeSpan.FromMinutes(1);
        Func<IThermalSensorProvider> createProvider = static () => new DisposableSensorProvider();
        var monitor = WindowsSystem.Monitor().WithThermals(createProvider).WithThermals().Every(interval).RefreshHardwareEvery(hardware).RefreshThermalsEvery(thermals);

        await Assert.That(monitor.Interval).IsEqualTo(interval);
        await Assert.That(monitor.Options.HardwareRefreshInterval).IsEqualTo(hardware);
        await Assert.That(monitor.Options.ThermalRefreshInterval).IsEqualTo(thermals);
        await Assert.That(ReferenceEquals(monitor.Options.SensorProviderFactory, createProvider)).IsTrue();
        await Assert.That(monitor.Sections).IsEqualTo(MonitoringSections.Thermals);
        await Assert.That(WindowsSystem.Monitor().Interval).IsEqualTo(TimeSpan.FromSeconds(1));
    }

    /// <summary>Verifies each subscription starts its own snapshot sequence.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Observe_EachSubscription_StartsSequenceAsync()
    {
        var stream = WindowsSystem.Monitor().Observe();
        var first = await FirstSample.ReadAsync(stream);
        var second = await FirstSample.ReadAsync(stream);

        await Assert.That(first.Sequence).IsEqualTo(1L);
        await Assert.That(second.Sequence).IsEqualTo(1L);
        await Assert.That(second.Timestamp >= first.Timestamp).IsTrue();
        await Assert.That(second.Power.Status).IsEqualTo(MonitoringStatus.NotRequested);
    }

    /// <summary>Verifies selecting every process removes a single-process filter and keeps the other choices.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task WithProcesses_AfterSingleProcess_SelectsEveryProcessAsync()
    {
        var single = WindowsSystem.Monitor().WithCpu().WithExtendedProcessIdentity().WithProcesses(SecondSample);
        var every = single.WithProcesses();

        await Assert.That(single.Options.ProcessId).IsEqualTo(SecondSample);
        await Assert.That(every.Options.ProcessId).IsNull();
        await Assert.That(every.Options.IncludeExtendedProcessIdentity).IsTrue();
        await Assert.That(every.Sections).IsEqualTo(MonitoringSections.Cpu | MonitoringSections.Processes);
    }

    /// <summary>Verifies slow providers retain a measured result and stop when disposed.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ProviderCacheUsesIndependentStateAndDisposesOnceAsync()
    {
        var sampler = new CountingSampler();
        var slot = new ProviderSlot<int>(true, () => sampler, TimeSpan.FromSeconds(1));
        var now = TimeProvider.System.GetUtcNow();
        var first = slot.Capture(now);
        var cached = slot.Capture(now);
        var next = slot.Capture(now.AddSeconds(1));

        await Assert.That(first.Value).IsEqualTo(1);
        await Assert.That(cached).IsSameReferenceAs(first);
        await Assert.That(next.Value).IsEqualTo(SecondSample);
        slot.Dispose();
        slot.Dispose();
        await Assert.That(sampler.DisposeCount).IsEqualTo(1);
        await Assert.That(() => slot.Capture(now)).Throws<ObjectDisposedException>();
    }

    /// <summary>Verifies permission and unsupported-provider outcomes do not look like zero measurements.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ProviderFailuresRemainClassifiedAsync()
    {
        var denied = MonitoringResult<int>.Capture(static () => throw new UnauthorizedAccessException());
        var unsupported = MonitoringResult<int>.Capture(static () => throw new NotSupportedException());
        var failure = MonitoringResult<int>.Capture(static () => throw new InvalidOperationException());

        await Assert.That(denied.Status).IsEqualTo(MonitoringStatus.AccessDenied);
        await Assert.That(denied.IsAvailable).IsFalse();
        await Assert.That(unsupported.Status).IsEqualTo(MonitoringStatus.Unavailable);
        await Assert.That(failure.Status).IsEqualTo(MonitoringStatus.Failed);
    }

    /// <summary>Verifies each subscription owns rate history and cannot emit after disposal.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task PollingSubscriptionsOwnIndependentStateAsync()
    {
        var firstObserver = new CoreInteropCoverageTests.RecordingObserver<int>();
        var secondObserver = new CoreInteropCoverageTests.RecordingObserver<int>();
        var first = new PollingSubscription<int>(static () => new CountingSampler(), firstObserver, TimeSpan.FromSeconds(1));
        using var second = new PollingSubscription<int>(static () => new CountingSampler(), secondObserver, TimeSpan.FromSeconds(1));
        first.Tick();
        first.Tick();
        second.Tick();
        first.Dispose();
        first.Tick();

        await Assert.That(firstObserver.Values).IsEquivalentTo(FirstHistory);
        await Assert.That(secondObserver.Values).IsEquivalentTo(SecondHistory);
    }

    /// <summary>Verifies a failed provider terminates only its own subscription and releases its state.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task PollingFailureReleasesSamplerAndReportsErrorAsync()
    {
        var observer = new CoreInteropCoverageTests.RecordingObserver<int>();
        var sampler = new CountingSampler { FailCapture = true };
        using var subscription = new PollingSubscription<int>(() => sampler, observer, TimeSpan.FromSeconds(1));
        subscription.Tick();
        subscription.Tick();

        await Assert.That(observer.Error).IsTypeOf<InvalidOperationException>();
        await Assert.That(observer.Values).IsEmpty();
        await Assert.That(sampler.DisposeCount).IsEqualTo(1);
    }

    /// <summary>Verifies vendor providers are created per subscription and disposed exactly once.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task VendorProviderFactoryHasIndependentOwnedLifetimesAsync()
    {
        var firstProvider = new DisposableSensorProvider();
        var secondProvider = new DisposableSensorProvider();
        var first = new ThermalProviderSampler(() => firstProvider);
        var second = new ThermalProviderSampler(() => secondProvider);
        first.Dispose();
        first.Dispose();

        await Assert.That(firstProvider.DisposeCount).IsEqualTo(1);
        await Assert.That(secondProvider.DisposeCount).IsEqualTo(0);
        await Assert.That(first.Capture).Throws<ObjectDisposedException>();
        second.Dispose();
        await Assert.That(secondProvider.DisposeCount).IsEqualTo(1);
    }

    /// <summary>Provides a resource-owning vendor sensor for lifetime verification.</summary>
    private sealed class DisposableSensorProvider : IThermalSensorProvider, IDisposable
    {
        /// <summary>Gets the number of disposal calls.</summary>
        internal int DisposeCount { get; private set; }

        /// <inheritdoc />
        public IReadOnlyList<ThermalSensorSample> Capture() => [];

        /// <inheritdoc />
        public void Dispose() => DisposeCount++;
    }

    /// <summary>Provides deterministic per-subscription counters.</summary>
    private sealed class CountingSampler : ISystemSampler<int>
    {
        /// <summary>The last returned value.</summary>
        private int _value;

        /// <summary>Gets or sets whether capture fails.</summary>
        internal bool FailCapture { get; init; }

        /// <summary>Gets the number of disposal calls.</summary>
        internal int DisposeCount { get; private set; }

        /// <inheritdoc />
        public int Capture()
        {
            if (FailCapture)
            {
                throw new InvalidOperationException();
            }

            _value++;
            return _value;
        }

        /// <inheritdoc />
        public void Dispose() => DisposeCount++;
    }
}
