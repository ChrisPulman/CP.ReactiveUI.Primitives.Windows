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

/// <summary>Reports scripted GPUs, whose handles are their indexes plus one, and counts NVML sessions.</summary>
internal sealed class FakeNvidiaManagementApi : INvidiaManagementApi
{
    /// <summary>The identifier of the first GPU.</summary>
    internal const string Uuid = "GPU-fixture";

    /// <summary>The product name of the first GPU.</summary>
    internal const string Name = "Fixture RTX";

    /// <summary>The temperature in degrees Celsius.</summary>
    internal const uint Temperature = 61;

    /// <summary>The power draw in milliwatts.</summary>
    internal const uint Milliwatts = 125_500;

    /// <summary>The clock speed of domain zero in megahertz. Each following domain is one megahertz faster.</summary>
    internal const uint Clock = 1_500;

    /// <summary>The fan speed percentage.</summary>
    internal const uint Fan = 42;

    /// <summary>The GPU utilization percentage.</summary>
    internal const uint GpuUtilization = 73;

    /// <summary>The memory controller utilization percentage.</summary>
    internal const uint MemoryUtilization = 31;

    /// <summary>The total memory in bytes, which needs more than 32 bits.</summary>
    internal const ulong TotalMemory = 25_769_803_776;

    /// <summary>The free memory in bytes.</summary>
    internal const ulong FreeMemory = 17_179_869_184;

    /// <summary>The used memory in bytes.</summary>
    internal const ulong UsedMemory = 8_589_934_592;

    /// <summary>Gets the result of starting a session, or the exception that a missing library causes.</summary>
    internal Func<int> Initialization { get; init; } = static () => 0;

    /// <summary>Gets the result of counting GPUs.</summary>
    internal int CountResult { get; init; }

    /// <summary>Gets the number of GPUs.</summary>
    internal uint Count { get; init; } = 1;

    /// <summary>Gets the result of opening every GPU after the first.</summary>
    internal int OtherHandleResult { get; init; }

    /// <summary>Gets the result of reading text.</summary>
    internal int TextResult { get; init; }

    /// <summary>Gets a value indicating whether the driver has no fan function.</summary>
    internal bool HasNoFanFunction { get; init; }

    /// <summary>Gets the number of started sessions.</summary>
    internal int InitializeCount { get; private set; }

    /// <summary>Gets the number of ended sessions.</summary>
    internal int ShutdownCount { get; private set; }

    /// <inheritdoc />
    public int Initialize()
    {
        InitializeCount++;
        return Initialization();
    }

    /// <inheritdoc />
    public int Shutdown()
    {
        ShutdownCount++;
        return 0;
    }

    /// <inheritdoc />
    public int GetCount(out uint count)
    {
        count = Count;
        return CountResult;
    }

    /// <inheritdoc />
    public int GetHandle(uint index, out IntPtr device)
    {
        device = new(checked((int)index + 1));
        return index == 0 ? 0 : OtherHandleResult;
    }

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int GetName(IntPtr device, IntPtr name, uint length) => WriteText(Name, name, length);

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int GetUuid(IntPtr device, IntPtr uuid, uint length) => WriteText(Uuid, uuid, length);

    /// <inheritdoc />
    public int GetTemperature(IntPtr device, uint sensor, out uint temperature)
    {
        temperature = Temperature;
        return checked((int)sensor);
    }

    /// <inheritdoc />
    public int GetPower(IntPtr device, out uint power)
    {
        power = Milliwatts;
        return 0;
    }

    /// <inheritdoc />
    public int GetClock(IntPtr device, uint clockType, out uint clock)
    {
        clock = Clock + clockType;
        return 0;
    }

    /// <inheritdoc />
    public int GetFan(IntPtr device, out uint speed)
    {
        speed = Fan;
        return HasNoFanFunction ? throw new EntryPointNotFoundException() : 0;
    }

    /// <inheritdoc />
    public int GetUtilization(IntPtr device, out NvidiaSensorProvider.NvidiaUtilization utilization)
    {
        utilization = new() { Gpu = GpuUtilization, Memory = MemoryUtilization };
        return 0;
    }

    /// <inheritdoc />
    public int GetMemory(IntPtr device, out NvidiaSensorProvider.NvidiaMemory memory)
    {
        memory = new() { Total = TotalMemory, Free = FreeMemory, Used = UsedMemory };
        return 0;
    }

    /// <summary>Writes null-terminated ASCII text.</summary>
    /// <param name="text">The text.</param>
    /// <param name="buffer">The destination.</param>
    /// <param name="length">The destination size in bytes.</param>
    /// <returns>The scripted result.</returns>
    private int WriteText(string text, IntPtr buffer, uint length)
    {
        var bytes = Encoding.ASCII.GetBytes(text + '\0');
        Marshal.Copy(bytes, 0, buffer, Math.Min(bytes.Length, checked((int)length)));
        return TextResult;
    }
}
