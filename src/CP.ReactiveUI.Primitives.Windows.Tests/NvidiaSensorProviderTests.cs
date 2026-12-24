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

/// <summary>Verifies NVIDIA measurement conversion, identity and optional native availability.</summary>
public class NvidiaSensorProviderTests
{
    /// <summary>The number of measurements of each GPU.</summary>
    private const int MeasurementCount = 11;

    /// <summary>The NVML code for a missing GPU.</summary>
    private const int NotFound = 6;

    /// <summary>The NVML code for a missing library.</summary>
    private const int LibraryNotFound = 12;

    /// <summary>The unit of power.</summary>
    private const string WattsUnit = "Watts";

    /// <summary>The unit of a rate.</summary>
    private const string PercentUnit = "Percent";

    /// <summary>The unit of a memory size.</summary>
    private const string BytesUnit = "Bytes";

    /// <summary>Verifies every measurement of a GPU keeps its value, unit, and hardware identity.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task Capture_Gpu_ReadsEveryMeasurement()
    {
        const double Watts = 125.5;
        var api = new FakeNvidiaManagementApi();
        using var provider = new NvidiaSensorProvider(api);
        ThermalSensorSample[] samples = [.. provider.Capture()];
        var readings = Array.ConvertAll(samples, static sample => $"{sample.Name}={sample.Value?.ToString(CultureInfo.InvariantCulture)} {sample.Unit}");
        string[] expected =
        [
            Describe("Temperature", FakeNvidiaManagementApi.Temperature, "Celsius"),
            Describe("Power", Watts, WattsUnit),
            Describe("Graphics clock", FakeNvidiaManagementApi.Clock, "MHz"),
            Describe("SM clock", FakeNvidiaManagementApi.Clock + 1, "MHz"),
            Describe("Memory clock", FakeNvidiaManagementApi.Clock + 1 + 1, "MHz"),
            Describe("Fan speed", FakeNvidiaManagementApi.Fan, PercentUnit),
            Describe("GPU utilization", FakeNvidiaManagementApi.GpuUtilization, PercentUnit),
            Describe("Memory utilization", FakeNvidiaManagementApi.MemoryUtilization, PercentUnit),
            Describe("Memory total", FakeNvidiaManagementApi.TotalMemory, BytesUnit),
            Describe("Memory free", FakeNvidiaManagementApi.FreeMemory, BytesUnit),
            Describe("Memory used", FakeNvidiaManagementApi.UsedMemory, BytesUnit),
        ];

        await Assert.That(string.Join("|", readings)).IsEqualTo(string.Join("|", expected));
        await Assert.That(Array.TrueForAll(samples, static sample => sample.Status == WmiQueryStatus.Available)).IsTrue();
        await Assert.That(Array.TrueForAll(samples, static sample => sample.SensorId.StartsWith($"NVML:{FakeNvidiaManagementApi.Uuid}:", StringComparison.Ordinal))).IsTrue();

        static string Describe(string sensor, double value, string unit) =>
            $"{FakeNvidiaManagementApi.Name} {sensor}={value.ToString(CultureInfo.InvariantCulture)} {unit}";
    }

    /// <summary>Verifies a GPU that cannot be opened stays listed and does not hide the others.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task Capture_LostGpu_KeepsOtherMeasurements()
    {
        const int GpuIsLost = 15;
        const uint GpuCount = 2;
        using var provider = new NvidiaSensorProvider(new FakeNvidiaManagementApi { Count = GpuCount, OtherHandleResult = GpuIsLost });
        ThermalSensorSample[] samples = [.. provider.Capture()];
        var available = Array.FindAll(samples, static sample => sample.Status == WmiQueryStatus.Available);
        var lost = Array.FindAll(samples, static sample => sample.Status != WmiQueryStatus.Available);

        await Assert.That(available.Length).IsEqualTo(MeasurementCount);
        await Assert.That(lost.Length).IsEqualTo(MeasurementCount);
        await Assert.That(lost[0].SensorId).IsEqualTo("NVML:index-1:Temperature");
        await Assert.That(lost[0].Name).IsEqualTo("NVIDIA GPU 1 Temperature");
        await Assert.That(Array.TrueForAll(lost, static sample => sample.Value is null && sample.Status == WmiQueryStatus.Failed && sample.Error == "NVML error 15")).IsTrue();
    }

    /// <summary>Verifies an older driver loses only the function that it does not have, and unreadable text falls back to the index.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task Capture_MissingFunction_LosesOneMeasurement()
    {
        const int Unknown = 999;
        using var provider = new NvidiaSensorProvider(new FakeNvidiaManagementApi { HasNoFanFunction = true, TextResult = Unknown });
        ThermalSensorSample[] samples = [.. provider.Capture()];
        var missing = Array.FindAll(samples, static sample => sample.Status != WmiQueryStatus.Available);

        await Assert.That(samples.Length).IsEqualTo(MeasurementCount);
        await Assert.That(missing.Length).IsEqualTo(1);
        await Assert.That(missing[0].SensorId).IsEqualTo("NVML:index-0:Fan speed");
        await Assert.That(missing[0].Name).IsEqualTo("NVIDIA GPU 0 Fan speed");
        await Assert.That(missing[0].Status).IsEqualTo(WmiQueryStatus.Unavailable);
        await Assert.That(missing[0].Error).IsEqualTo("NVML error 13");
        await Assert.That(missing[0].Value).IsNull();
    }

    /// <summary>Verifies a library that is missing or built for another architecture is unavailable, and has no session to end.</summary>
    /// <param name="isInstalled">Whether a library with the wrong architecture is installed.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task Capture_UnusableLibrary_IsUnavailable(bool isInstalled)
    {
        var api = new FakeNvidiaManagementApi { Initialization = () => throw (isInstalled ? new BadImageFormatException() : new DllNotFoundException()) };
        var provider = new NvidiaSensorProvider(api);
        ThermalSensorSample[] samples = [.. provider.Capture()];
        provider.Dispose();

        await Assert.That(samples.Length).IsEqualTo(MeasurementCount);
        await Assert.That(samples[0].SensorId).IsEqualTo("NVML:provider:Temperature");
        await Assert.That(Array.TrueForAll(samples, static sample => sample.Status == WmiQueryStatus.Unavailable && sample.Error == "NVML error 12")).IsTrue();
        await Assert.That(api.ShutdownCount).IsEqualTo(0);
    }

    /// <summary>Verifies a computer without a readable GPU reports why.</summary>
    /// <param name="countResult">The result of counting GPUs.</param>
    /// <param name="expected">The reported NVML code.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(0, NotFound)]
    [Arguments(4, 4)]
    public async Task Capture_NoGpu_ReportsReason(int countResult, int expected)
    {
        using var provider = new NvidiaSensorProvider(new FakeNvidiaManagementApi { Count = 0, CountResult = countResult });
        var samples = provider.Capture();

        await Assert.That(samples.Count).IsEqualTo(MeasurementCount);
        await Assert.That(samples[0].Value).IsNull();
        await Assert.That(samples[0].Error).IsEqualTo($"NVML error {expected.ToString(CultureInfo.InvariantCulture)}");
    }

    /// <summary>Verifies one NVML session serves every capture and is ended once, and a failed session is started again.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task Dispose_AfterCaptures_EndsSessionOnce()
    {
        const int DriverNotLoaded = 9;
        var result = DriverNotLoaded;
        var api = new FakeNvidiaManagementApi { Initialization = () => result };
        var provider = new NvidiaSensorProvider(api);
        var failed = provider.Capture();
        result = 0;
        var started = provider.Capture();
        _ = provider.Capture();
        provider.Dispose();
        provider.Dispose();

        await Assert.That(failed[0].Status).IsEqualTo(WmiQueryStatus.Unavailable);
        await Assert.That(started[0].Status).IsEqualTo(WmiQueryStatus.Available);
        await Assert.That(api.InitializeCount).IsEqualTo(1 + 1);
        await Assert.That(api.ShutdownCount).IsEqualTo(1);
    }

    /// <summary>Verifies the installed library answers session calls consistently, and never reads from a GPU that does not exist.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task InstalledLibrary_MissingGpu_ReadsNothing()
    {
        const uint TextLength = 96;
        var api = new NvidiaManagementApi();
        var text = Marshal.AllocHGlobal(checked((int)TextLength));
        try
        {
            var hasDriver = Call(api.Initialize) == 0;
            await Assert.That(Call(() => api.GetCount(out _)) == 0).IsEqualTo(hasDriver);
            int[] results =
            [
                Call(() => api.GetHandle(uint.MaxValue, out _)),
                Call(() => api.GetName(IntPtr.Zero, text, TextLength)),
                Call(() => api.GetUuid(IntPtr.Zero, text, TextLength)),
                Call(() => api.GetTemperature(IntPtr.Zero, 0, out _)),
                Call(() => api.GetPower(IntPtr.Zero, out _)),
                Call(() => api.GetClock(IntPtr.Zero, 0, out _)),
                Call(() => api.GetFan(IntPtr.Zero, out _)),
                Call(() => api.GetUtilization(IntPtr.Zero, out _)),
                Call(() => api.GetMemory(IntPtr.Zero, out _)),
            ];

            await Assert.That(results).DoesNotContain(0);
            await Assert.That(Call(api.Shutdown) == 0).IsEqualTo(hasDriver);
        }
        finally
        {
            Marshal.FreeHGlobal(text);
        }

        static int Call(Func<int> call)
        {
            try
            {
                return call();
            }
            catch (DllNotFoundException)
            {
                return LibraryNotFound;
            }
        }
    }

    /// <summary>Verifies milliwatts are converted without truncation.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task PowerConvertsMilliwattsToWatts()
    {
        const uint Milliwatts = 125_500;
        const double Expected = 125.5;
        await Assert.That(NvidiaSensorProvider.Watts(Milliwatts)).IsEqualTo(Expected);
    }

    /// <summary>Verifies NVML errors retain their code and never publish a value.</summary>
    /// <param name="code">The NVML result code.</param>
    /// <param name="expected">The expected availability.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(3, WmiQueryStatus.Unavailable)]
    [Arguments(4, WmiQueryStatus.AccessDenied)]
    [Arguments(10, WmiQueryStatus.TimedOut)]
    [Arguments(12, WmiQueryStatus.Unavailable)]
    [Arguments(999, WmiQueryStatus.Failed)]
    public async Task NativeErrorPreservesUnavailableReading(int code, WmiQueryStatus expected)
    {
        const double DiscardedNativeValue = 123;
        var sample = NvidiaSensorProvider.Measurement("GPU-test", "GPU", "Power", WattsUnit, code, DiscardedNativeValue);
        await Assert.That(sample.Value).IsNull();
        await Assert.That(sample.Status).IsEqualTo(expected);
        await Assert.That(sample.Error).IsEqualTo($"NVML error {code.ToString(CultureInfo.InvariantCulture)}");
    }

    /// <summary>Verifies UUID identity and a fan percentage cannot be mistaken for RPM.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SuccessfulFanPreservesUuidAndPercentage()
    {
        const double Percent = 42;
        var sample = NvidiaSensorProvider.Measurement("GPU-test", "GPU", "Fan speed", PercentUnit, 0, Percent);
        await Assert.That(sample.SensorId).IsEqualTo("NVML:GPU-test:Fan speed");
        await Assert.That(sample.Unit).IsEqualTo("Percent");
        await Assert.That(sample.Value).IsEqualTo(Percent);
        await Assert.That(sample.Status).IsEqualTo(WmiQueryStatus.Available);
        await Assert.That(sample.Error).IsNull();
    }

    /// <summary>Verifies real read-only capture supplies measurements or explicit unavailability.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CaptureReturnsTypedReadingsWithoutRequiringNvidiaHardware()
    {
        using var provider = new NvidiaSensorProvider();
        var samples = provider.Capture();
        await Assert.That(samples.Count > 0).IsTrue();
        var hasTemperature = false;
        var hasPower = false;
        foreach (var sample in samples)
        {
            hasTemperature |= sample.Unit == "Celsius";
            hasPower |= sample.Unit == "Watts";
            await Assert.That(sample.Provider).IsEqualTo("NVIDIA NVML");
            await Assert.That(sample.SensorId.StartsWith("NVML:", StringComparison.Ordinal)).IsTrue();
            if (sample.Status == WmiQueryStatus.Available)
            {
                await Assert.That(sample.Value.HasValue).IsTrue();
                await Assert.That(double.IsNaN(sample.Value.GetValueOrDefault())).IsFalse();
                await Assert.That(sample.Error).IsNull();
            }
            else
            {
                await Assert.That(sample.Value).IsNull();
                await Assert.That(string.IsNullOrEmpty(sample.Error)).IsFalse();
            }
        }

        await Assert.That(hasTemperature).IsTrue();
        await Assert.That(hasPower).IsTrue();
    }

    /// <summary>Verifies disposal prevents a subsequent native query.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CaptureAfterDisposeThrows()
    {
        var provider = new NvidiaSensorProvider();
        provider.Dispose();
        await Assert.That(() => provider.Capture()).Throws<ObjectDisposedException>();
    }

    /// <summary>Verifies the exact NVML v1 structure sizes and field order.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NativeLayoutsMatchNvmlHeader()
    {
        const int UtilizationBytes = 8;
        const int MemoryBytes = 24;
        await Assert.That(Marshal.SizeOf<NvidiaSensorProvider.NvidiaUtilization>()).IsEqualTo(UtilizationBytes);
        await Assert.That(Marshal.SizeOf<NvidiaSensorProvider.NvidiaMemory>()).IsEqualTo(MemoryBytes);
    }
}
