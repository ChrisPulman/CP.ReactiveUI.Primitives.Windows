// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring;
#endif

/// <summary>Calls the NVML library in System32, which the NVIDIA driver installs.</summary>
internal sealed
#if !NETFRAMEWORK
partial
#endif
class NvidiaManagementApi : INvidiaManagementApi
{
    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int Initialize() => NativeMethods.Initialize();

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int Shutdown() => NativeMethods.Shutdown();

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int GetCount(out uint count) => NativeMethods.GetCount(out count);

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int GetHandle(uint index, out IntPtr device) => NativeMethods.GetHandle(index, out device);

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int GetName(IntPtr device, IntPtr name, uint length) => NativeMethods.GetName(device, name, length);

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int GetUuid(IntPtr device, IntPtr uuid, uint length) => NativeMethods.GetUuid(device, uuid, length);

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int GetTemperature(IntPtr device, uint sensor, out uint temperature) => NativeMethods.GetTemperature(device, sensor, out temperature);

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int GetPower(IntPtr device, out uint power) => NativeMethods.GetPower(device, out power);

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int GetClock(IntPtr device, uint clockType, out uint clock) => NativeMethods.GetClock(device, clockType, out clock);

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int GetFan(IntPtr device, out uint speed) => NativeMethods.GetFan(device, out speed);

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int GetUtilization(IntPtr device, out NvidiaSensorProvider.NvidiaUtilization utilization) => NativeMethods.GetUtilization(device, out utilization);

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int GetMemory(IntPtr device, out NvidiaSensorProvider.NvidiaMemory memory) => NativeMethods.GetMemory(device, out memory);

    // ABI: NVIDIA/go-nvml/pkg/nvml/nvml.h; unsigned int is 32 bits,
    // unsigned long long is 64 bits, nvmlDevice_t is an opaque pointer, C calling convention.
    /// <summary>Native NVML C declarations.</summary>
#if NETFRAMEWORK
    private static class NativeMethods
#else
    private static partial class NativeMethods
#endif
    {
        /// <summary>Calls the documented nvmlInit_v2 read or lifecycle entry point.</summary>
        /// <returns>The NVML return code.</returns>
#if NETFRAMEWORK
        [DllImport("nvml.dll", EntryPoint = "nvmlInit_v2", ExactSpelling = true, CallingConvention = CallingConvention.Cdecl)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static extern int Initialize();
#else
        [LibraryImport("nvml.dll", EntryPoint = "nvmlInit_v2")]
        [UnmanagedCallConv(CallConvs = new[] { typeof(CallConvCdecl) })]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static partial int Initialize();
#endif

        /// <summary>Calls the documented nvmlShutdown read or lifecycle entry point.</summary>
        /// <returns>The NVML return code.</returns>
#if NETFRAMEWORK
        [DllImport("nvml.dll", EntryPoint = "nvmlShutdown", ExactSpelling = true, CallingConvention = CallingConvention.Cdecl)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static extern int Shutdown();
#else
        [LibraryImport("nvml.dll", EntryPoint = "nvmlShutdown")]
        [UnmanagedCallConv(CallConvs = new[] { typeof(CallConvCdecl) })]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static partial int Shutdown();
#endif

        /// <summary>Calls the documented nvmlDeviceGetCount_v2 read or lifecycle entry point.</summary>
        /// <param name="count">The native count parameter.</param>
        /// <returns>The NVML return code.</returns>
#if NETFRAMEWORK
        [DllImport("nvml.dll", EntryPoint = "nvmlDeviceGetCount_v2", ExactSpelling = true, CallingConvention = CallingConvention.Cdecl)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static extern int GetCount(out uint count);
#else
        [LibraryImport("nvml.dll", EntryPoint = "nvmlDeviceGetCount_v2")]
        [UnmanagedCallConv(CallConvs = new[] { typeof(CallConvCdecl) })]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static partial int GetCount(out uint count);
#endif

        /// <summary>Calls the documented nvmlDeviceGetHandleByIndex_v2 read or lifecycle entry point.</summary>
        /// <param name="index">The native index parameter.</param>
        /// <param name="device">The native device parameter.</param>
        /// <returns>The NVML return code.</returns>
#if NETFRAMEWORK
        [DllImport("nvml.dll", EntryPoint = "nvmlDeviceGetHandleByIndex_v2", ExactSpelling = true, CallingConvention = CallingConvention.Cdecl)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static extern int GetHandle(uint index, out IntPtr device);
#else
        [LibraryImport("nvml.dll", EntryPoint = "nvmlDeviceGetHandleByIndex_v2")]
        [UnmanagedCallConv(CallConvs = new[] { typeof(CallConvCdecl) })]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static partial int GetHandle(uint index, out IntPtr device);
#endif

        /// <summary>Calls the documented nvmlDeviceGetName read or lifecycle entry point.</summary>
        /// <param name="device">The native device parameter.</param>
        /// <param name="name">The native name parameter.</param>
        /// <param name="length">The native length parameter.</param>
        /// <returns>The NVML return code.</returns>
#if NETFRAMEWORK
        [DllImport("nvml.dll", EntryPoint = "nvmlDeviceGetName", ExactSpelling = true, CallingConvention = CallingConvention.Cdecl)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static extern int GetName(IntPtr device, IntPtr name, uint length);
#else
        [LibraryImport("nvml.dll", EntryPoint = "nvmlDeviceGetName")]
        [UnmanagedCallConv(CallConvs = new[] { typeof(CallConvCdecl) })]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static partial int GetName(IntPtr device, IntPtr name, uint length);
#endif

        /// <summary>Calls the documented nvmlDeviceGetUUID read or lifecycle entry point.</summary>
        /// <param name="device">The native device parameter.</param>
        /// <param name="uuid">The native uuid parameter.</param>
        /// <param name="length">The native length parameter.</param>
        /// <returns>The NVML return code.</returns>
#if NETFRAMEWORK
        [DllImport("nvml.dll", EntryPoint = "nvmlDeviceGetUUID", ExactSpelling = true, CallingConvention = CallingConvention.Cdecl)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static extern int GetUuid(IntPtr device, IntPtr uuid, uint length);
#else
        [LibraryImport("nvml.dll", EntryPoint = "nvmlDeviceGetUUID")]
        [UnmanagedCallConv(CallConvs = new[] { typeof(CallConvCdecl) })]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static partial int GetUuid(IntPtr device, IntPtr uuid, uint length);
#endif

        /// <summary>Calls the documented nvmlDeviceGetTemperature read or lifecycle entry point.</summary>
        /// <param name="device">The native device parameter.</param>
        /// <param name="sensor">The native sensor parameter.</param>
        /// <param name="temperature">The native temperature parameter.</param>
        /// <returns>The NVML return code.</returns>
#if NETFRAMEWORK
        [DllImport("nvml.dll", EntryPoint = "nvmlDeviceGetTemperature", ExactSpelling = true, CallingConvention = CallingConvention.Cdecl)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static extern int GetTemperature(IntPtr device, uint sensor, out uint temperature);
#else
        [LibraryImport("nvml.dll", EntryPoint = "nvmlDeviceGetTemperature")]
        [UnmanagedCallConv(CallConvs = new[] { typeof(CallConvCdecl) })]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static partial int GetTemperature(IntPtr device, uint sensor, out uint temperature);
#endif

        /// <summary>Calls the documented nvmlDeviceGetPowerUsage read or lifecycle entry point.</summary>
        /// <param name="device">The native device parameter.</param>
        /// <param name="power">The native power parameter.</param>
        /// <returns>The NVML return code.</returns>
#if NETFRAMEWORK
        [DllImport("nvml.dll", EntryPoint = "nvmlDeviceGetPowerUsage", ExactSpelling = true, CallingConvention = CallingConvention.Cdecl)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static extern int GetPower(IntPtr device, out uint power);
#else
        [LibraryImport("nvml.dll", EntryPoint = "nvmlDeviceGetPowerUsage")]
        [UnmanagedCallConv(CallConvs = new[] { typeof(CallConvCdecl) })]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static partial int GetPower(IntPtr device, out uint power);
#endif

        /// <summary>Calls the documented nvmlDeviceGetClockInfo read or lifecycle entry point.</summary>
        /// <param name="device">The native device parameter.</param>
        /// <param name="clockType">The native clockType parameter.</param>
        /// <param name="clock">The native clock parameter.</param>
        /// <returns>The NVML return code.</returns>
#if NETFRAMEWORK
        [DllImport("nvml.dll", EntryPoint = "nvmlDeviceGetClockInfo", ExactSpelling = true, CallingConvention = CallingConvention.Cdecl)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static extern int GetClock(IntPtr device, uint clockType, out uint clock);
#else
        [LibraryImport("nvml.dll", EntryPoint = "nvmlDeviceGetClockInfo")]
        [UnmanagedCallConv(CallConvs = new[] { typeof(CallConvCdecl) })]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static partial int GetClock(IntPtr device, uint clockType, out uint clock);
#endif

        /// <summary>Calls the documented nvmlDeviceGetFanSpeed read or lifecycle entry point.</summary>
        /// <param name="device">The native device parameter.</param>
        /// <param name="speed">The native speed parameter.</param>
        /// <returns>The NVML return code.</returns>
#if NETFRAMEWORK
        [DllImport("nvml.dll", EntryPoint = "nvmlDeviceGetFanSpeed", ExactSpelling = true, CallingConvention = CallingConvention.Cdecl)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static extern int GetFan(IntPtr device, out uint speed);
#else
        [LibraryImport("nvml.dll", EntryPoint = "nvmlDeviceGetFanSpeed")]
        [UnmanagedCallConv(CallConvs = new[] { typeof(CallConvCdecl) })]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static partial int GetFan(IntPtr device, out uint speed);
#endif

        /// <summary>Calls the documented nvmlDeviceGetUtilizationRates read or lifecycle entry point.</summary>
        /// <param name="device">The native device parameter.</param>
        /// <param name="utilization">The native utilization parameter.</param>
        /// <returns>The NVML return code.</returns>
#if NETFRAMEWORK
        [DllImport("nvml.dll", EntryPoint = "nvmlDeviceGetUtilizationRates", ExactSpelling = true, CallingConvention = CallingConvention.Cdecl)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static extern int GetUtilization(IntPtr device, out NvidiaSensorProvider.NvidiaUtilization utilization);
#else
        [LibraryImport("nvml.dll", EntryPoint = "nvmlDeviceGetUtilizationRates")]
        [UnmanagedCallConv(CallConvs = new[] { typeof(CallConvCdecl) })]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static partial int GetUtilization(IntPtr device, out NvidiaSensorProvider.NvidiaUtilization utilization);
#endif

        /// <summary>Calls the documented nvmlDeviceGetMemoryInfo read or lifecycle entry point.</summary>
        /// <param name="device">The native device parameter.</param>
        /// <param name="memory">The native memory parameter.</param>
        /// <returns>The NVML return code.</returns>
#if NETFRAMEWORK
        [DllImport("nvml.dll", EntryPoint = "nvmlDeviceGetMemoryInfo", ExactSpelling = true, CallingConvention = CallingConvention.Cdecl)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static extern int GetMemory(IntPtr device, out NvidiaSensorProvider.NvidiaMemory memory);
#else
        [LibraryImport("nvml.dll", EntryPoint = "nvmlDeviceGetMemoryInfo")]
        [UnmanagedCallConv(CallConvs = new[] { typeof(CallConvCdecl) })]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static partial int GetMemory(IntPtr device, out NvidiaSensorProvider.NvidiaMemory memory);
#endif
    }
}
