// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring;
#endif

/// <summary>Reads optional NVIDIA GPU sensors through the installed System32 NVML library.</summary>
[System.Diagnostics.DebuggerDisplay("NvidiaSensorProvider: {_gate}")]
public sealed class NvidiaSensorProvider : IThermalSensorProvider, IDisposable
{
    /// <summary>The ProviderIdentity value.</summary>
    private const string ProviderIdentity = "provider";

    /// <summary>The GpuName value.</summary>
    private const string GpuName = "NVIDIA GPU";

    /// <summary>The PercentUnit value.</summary>
    private const string PercentUnit = "Percent";

    /// <summary>The BytesUnit value.</summary>
    private const string BytesUnit = "Bytes";

    /// <summary>The NVML NotFound code.</summary>
    private const int NotFound = 6;

    /// <summary>The NVML NoPermission code.</summary>
    private const int NoPermission = 4;

    /// <summary>The NVML DriverNotLoaded code.</summary>
    private const int DriverNotLoaded = 9;

    /// <summary>The NVML LibraryNotFound code.</summary>
    private const int LibraryNotFound = 12;

    /// <summary>The NVML NotSupported code.</summary>
    private const int NotSupported = 3;

    /// <summary>The NVML MemoryClockDomain code.</summary>
    private const int MemoryClockDomain = 2;

    /// <summary>The NVML Timeout code.</summary>
    private const int Timeout = 10;

    /// <summary>The NVML FunctionNotFound code.</summary>
    private const int FunctionNotFound = 13;

    /// <summary>Milliwatts in one Watt.</summary>
    private const double MilliwattsPerWatt = 1000D;

    /// <summary>The NVML calls.</summary>
    private readonly INvidiaManagementApi _api;

    /// <summary>Serializes reads with shutdown.</summary>
    private readonly Lock _gate = new();

    /// <summary>Tracks successful initialization.</summary>
    private bool _initialized;

    /// <summary>Tracks disposal.</summary>
    private bool _disposed;

    /// <summary>Initializes a new instance of the <see cref="NvidiaSensorProvider"/> class. NVML is loaded by the first capture.</summary>
    public NvidiaSensorProvider()
        : this(new NvidiaManagementApi())
    {
    }

    /// <summary>Initializes a new instance of the <see cref="NvidiaSensorProvider"/> class.</summary>
    /// <param name="api">The NVML calls.</param>
    internal NvidiaSensorProvider(INvidiaManagementApi api) => _api = api;

    /// <summary>Reads GPU measurements, retaining unavailable measurements and native error codes.</summary>
    /// <returns>GPU sensor measurements with explicit units and availability.</returns>
    /// <exception cref="ObjectDisposedException">Thrown when <c>_disposed</c>.</exception>
    public IReadOnlyList<ThermalSensorSample> Capture()
    {
        lock (_gate)
        {
            Throw.IfDisposed(_disposed, this);
            var samples = new List<ThermalSensorSample>();
            if (!_initialized)
            {
                var initialization = Invoke(_api.Initialize);
                if (initialization != 0)
                {
                    AddUnavailable(samples, ProviderIdentity, GpuName, initialization);
                    return samples;
                }

                _initialized = true;
            }

            uint count = 0;
            var result = Invoke(() => _api.GetCount(out count));
            if (result != 0 || count == 0)
            {
                AddUnavailable(samples, ProviderIdentity, GpuName, result == 0 ? NotFound : result);
                return samples;
            }

            for (uint index = 0; index < count; index++)
            {
                CaptureDevice(samples, index);
            }

            return samples;
        }
    }

    /// <summary>Releases this provider's successful NVML initialization after pending reads finish.</summary>
    public void Dispose()
    {
        lock (_gate)
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            if (_initialized)
            {
                _initialized = false;
                _ = Invoke(_api.Shutdown);
            }
        }
    }

    /// <summary>Creates a measurement without converting native errors into zero readings.</summary>
    /// <param name="identity">The NVML GPU identity.</param>
    /// <param name="name">The GPU description.</param>
    /// <param name="sensor">The measurement identity.</param>
    /// <param name="unit">The measurement unit.</param>
    /// <param name="result">The native NVML return code.</param>
    /// <param name="value">The reported value.</param>
    /// <returns>The typed measurement.</returns>
    internal static ThermalSensorSample Measurement(string identity, string name, string sensor, string unit, int result, double value) => new()
    {
        SensorId = $"NVML:{identity}:{sensor}",
        Name = $"{name} {sensor}",
        Provider = "NVIDIA NVML",
        Unit = unit,
        Value = result == 0 ? value : null,
        Status = result switch
        {
            0 => WmiQueryStatus.Available,
            NoPermission => WmiQueryStatus.AccessDenied,
            Timeout => WmiQueryStatus.TimedOut,
            1 or NotSupported or NotFound or DriverNotLoaded or LibraryNotFound or FunctionNotFound => WmiQueryStatus.Unavailable,
            _ => WmiQueryStatus.Failed,
        },
        Error = result == 0 ? null : $"NVML error {result.ToString(System.Globalization.CultureInfo.InvariantCulture)}",
    };

    /// <summary>Converts NVML milliwatts into Watts.</summary>
    /// <param name="milliwatts">The native milliwatt reading.</param>
    /// <returns>The power in Watts.</returns>
    internal static double Watts(uint milliwatts) => milliwatts / MilliwattsPerWatt;

    /// <summary>Calls NVML, reporting a library or function that the driver did not install as its NVML result code.</summary>
    /// <param name="call">The NVML call.</param>
    /// <returns>The NVML result code.</returns>
    private static int Invoke(Func<int> call)
    {
        try
        {
            return call();
        }
        catch (EntryPointNotFoundException)
        {
            return FunctionNotFound;
        }
        catch (DllNotFoundException)
        {
            return LibraryNotFound;
        }
        catch (BadImageFormatException)
        {
            return LibraryNotFound;
        }
    }

    /// <summary>Reads the text that describes a GPU.</summary>
    /// <param name="read">Writes null-terminated text to a buffer of the given size.</param>
    /// <param name="fallback">The text for a failed read.</param>
    /// <returns>The text.</returns>
    private static unsafe string ReadText(Func<IntPtr, uint, int> read, string fallback)
    {
        const int BufferSize = 256;
        sbyte* buffer = stackalloc sbyte[BufferSize];
        var address = (IntPtr)buffer;
        return Invoke(() => read(address, BufferSize)) == 0 ? new string(buffer) : fallback;
    }

    /// <summary>Records every measurement of a GPU as unavailable.</summary>
    /// <param name="samples">The destination samples.</param>
    /// <param name="identity">The GPU identity.</param>
    /// <param name="name">The GPU description.</param>
    /// <param name="result">The NVML result code that prevents the measurements.</param>
    private static void AddUnavailable(List<ThermalSensorSample> samples, string identity, string name, int result)
    {
        samples.Add(Measurement(identity, name, "Temperature", "Celsius", result, 0));
        samples.Add(Measurement(identity, name, "Power", "Watts", result, 0));
        samples.Add(Measurement(identity, name, "Graphics clock", "MHz", result, 0));
        samples.Add(Measurement(identity, name, "SM clock", "MHz", result, 0));
        samples.Add(Measurement(identity, name, "Memory clock", "MHz", result, 0));
        samples.Add(Measurement(identity, name, "Fan speed", PercentUnit, result, 0));
        samples.Add(Measurement(identity, name, "GPU utilization", PercentUnit, result, 0));
        samples.Add(Measurement(identity, name, "Memory utilization", PercentUnit, result, 0));
        samples.Add(Measurement(identity, name, "Memory total", BytesUnit, result, 0));
        samples.Add(Measurement(identity, name, "Memory free", BytesUnit, result, 0));
        samples.Add(Measurement(identity, name, "Memory used", BytesUnit, result, 0));
    }

    /// <summary>Records the measurements of one GPU.</summary>
    /// <param name="samples">The destination samples.</param>
    /// <param name="index">The zero-based GPU index.</param>
    private void CaptureDevice(List<ThermalSensorSample> samples, uint index)
    {
        var identity = $"index-{index.ToString(System.Globalization.CultureInfo.InvariantCulture)}";
        var name = $"NVIDIA GPU {index.ToString(System.Globalization.CultureInfo.InvariantCulture)}";
        var device = IntPtr.Zero;
        var result = Invoke(() => _api.GetHandle(index, out device));
        if (result != 0)
        {
            AddUnavailable(samples, identity, name, result);
            return;
        }

        identity = ReadText((buffer, length) => _api.GetUuid(device, buffer, length), identity);
        name = ReadText((buffer, length) => _api.GetName(device, buffer, length), name);

        uint reading = 0;
        result = Invoke(() => _api.GetTemperature(device, 0, out reading));
        samples.Add(Measurement(identity, name, "Temperature", "Celsius", result, reading));
        result = Invoke(() => _api.GetPower(device, out reading));
        samples.Add(Measurement(identity, name, "Power", "Watts", result, Watts(reading)));
        result = Invoke(() => _api.GetClock(device, 0, out reading));
        samples.Add(Measurement(identity, name, "Graphics clock", "MHz", result, reading));
        result = Invoke(() => _api.GetClock(device, 1, out reading));
        samples.Add(Measurement(identity, name, "SM clock", "MHz", result, reading));
        result = Invoke(() => _api.GetClock(device, MemoryClockDomain, out reading));
        samples.Add(Measurement(identity, name, "Memory clock", "MHz", result, reading));
        result = Invoke(() => _api.GetFan(device, out reading));
        samples.Add(Measurement(identity, name, "Fan speed", PercentUnit, result, reading));
        NvidiaUtilization utilization = default;
        result = Invoke(() => _api.GetUtilization(device, out utilization));
        samples.Add(Measurement(identity, name, "GPU utilization", PercentUnit, result, utilization.Gpu));
        samples.Add(Measurement(identity, name, "Memory utilization", PercentUnit, result, utilization.Memory));
        NvidiaMemory memory = default;
        result = Invoke(() => _api.GetMemory(device, out memory));
        samples.Add(Measurement(identity, name, "Memory total", BytesUnit, result, memory.Total));
        samples.Add(Measurement(identity, name, "Memory free", BytesUnit, result, memory.Free));
        samples.Add(Measurement(identity, name, "Memory used", BytesUnit, result, memory.Used));
    }

    /// <summary>Sequential NVML native measurement layout.</summary>
    [StructLayout(LayoutKind.Sequential)]
    internal readonly record struct NvidiaUtilization
    {
        /// <summary>Gets the native Gpu reading.</summary>
        internal uint Gpu { get; init; }

        /// <summary>Gets the native Memory reading.</summary>
        internal uint Memory { get; init; }
    }

    /// <summary>Sequential NVML native measurement layout.</summary>
    [StructLayout(LayoutKind.Sequential)]
    internal readonly record struct NvidiaMemory
    {
        /// <summary>Gets the native Total reading.</summary>
        internal ulong Total { get; init; }

        /// <summary>Gets the native Free reading.</summary>
        internal ulong Free { get; init; }

        /// <summary>Gets the native Used reading.</summary>
        internal ulong Used { get; init; }
    }
}
