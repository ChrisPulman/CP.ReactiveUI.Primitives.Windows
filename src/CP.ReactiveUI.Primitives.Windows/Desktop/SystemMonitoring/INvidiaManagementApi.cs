// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring;
#endif

/// <summary>Provides the NVML calls that read GPU sensors. Every call throws when the driver does not install the library or the function.</summary>
internal interface INvidiaManagementApi
{
    /// <summary>Starts an NVML session, which <see cref="Shutdown"/> ends.</summary>
    /// <returns>The NVML result code.</returns>
    int Initialize();

    /// <summary>Ends an NVML session.</summary>
    /// <returns>The NVML result code.</returns>
    int Shutdown();

    /// <summary>Counts the GPUs.</summary>
    /// <param name="count">Receives the number of GPUs.</param>
    /// <returns>The NVML result code.</returns>
    int GetCount(out uint count);

    /// <summary>Finds a GPU by its index.</summary>
    /// <param name="index">The zero-based index.</param>
    /// <param name="device">Receives the GPU handle, which needs no release.</param>
    /// <returns>The NVML result code.</returns>
    int GetHandle(uint index, out IntPtr device);

    /// <summary>Reads the product name of a GPU.</summary>
    /// <param name="device">The GPU handle.</param>
    /// <param name="name">The buffer for the null-terminated ASCII text.</param>
    /// <param name="length">The buffer size in bytes.</param>
    /// <returns>The NVML result code.</returns>
    int GetName(IntPtr device, IntPtr name, uint length);

    /// <summary>Reads the globally unique identifier of a GPU.</summary>
    /// <param name="device">The GPU handle.</param>
    /// <param name="uuid">The buffer for the null-terminated ASCII text.</param>
    /// <param name="length">The buffer size in bytes.</param>
    /// <returns>The NVML result code.</returns>
    int GetUuid(IntPtr device, IntPtr uuid, uint length);

    /// <summary>Reads a temperature.</summary>
    /// <param name="device">The GPU handle.</param>
    /// <param name="sensor">The NVML sensor; zero is the GPU die.</param>
    /// <param name="temperature">Receives degrees Celsius.</param>
    /// <returns>The NVML result code.</returns>
    int GetTemperature(IntPtr device, uint sensor, out uint temperature);

    /// <summary>Reads the power draw.</summary>
    /// <param name="device">The GPU handle.</param>
    /// <param name="power">Receives milliwatts.</param>
    /// <returns>The NVML result code.</returns>
    int GetPower(IntPtr device, out uint power);

    /// <summary>Reads a clock speed.</summary>
    /// <param name="device">The GPU handle.</param>
    /// <param name="clockType">The NVML clock domain.</param>
    /// <param name="clock">Receives megahertz.</param>
    /// <returns>The NVML result code.</returns>
    int GetClock(IntPtr device, uint clockType, out uint clock);

    /// <summary>Reads the intended fan speed.</summary>
    /// <param name="device">The GPU handle.</param>
    /// <param name="speed">Receives a percentage of the maximum speed.</param>
    /// <returns>The NVML result code.</returns>
    int GetFan(IntPtr device, out uint speed);

    /// <summary>Reads the utilization rates.</summary>
    /// <param name="device">The GPU handle.</param>
    /// <param name="utilization">Receives the percentages.</param>
    /// <returns>The NVML result code.</returns>
    int GetUtilization(IntPtr device, out NvidiaSensorProvider.NvidiaUtilization utilization);

    /// <summary>Reads the memory use.</summary>
    /// <param name="device">The GPU handle.</param>
    /// <param name="memory">Receives the byte counts.</param>
    /// <returns>The NVML result code.</returns>
    int GetMemory(IntPtr device, out NvidiaSensorProvider.NvidiaMemory memory);
}
