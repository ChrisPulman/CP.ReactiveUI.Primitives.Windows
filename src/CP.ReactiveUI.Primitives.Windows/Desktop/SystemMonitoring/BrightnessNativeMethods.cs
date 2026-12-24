// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#nullable enable
#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring;
#endif

/// <summary>Enumerates logical monitors and calls the native DDC/CI functions.</summary>
#if NETFRAMEWORK
internal static class BrightnessNativeMethods
#else
internal static partial class BrightnessNativeMethods
#endif
{
#if NETFRAMEWORK
    /// <summary>Receives one logical monitor from Windows.</summary>
    /// <param name="monitor">The logical monitor handle.</param>
    /// <param name="deviceContext">The unused device context.</param>
    /// <param name="rectangle">The unused monitor rectangle.</param>
    /// <param name="data">The unused caller data.</param>
    /// <returns>A nonzero value to continue the enumeration.</returns>
    [UnmanagedFunctionPointer(CallingConvention.Winapi)]
    private delegate int MonitorCallback(IntPtr monitor, IntPtr deviceContext, IntPtr rectangle, IntPtr data);
#endif

    /// <summary>Gets the calls into Windows.</summary>
    internal static IBrightnessMonitorApi Windows { get; } = new WindowsBrightnessMonitorApi();

    /// <summary>Reports a failed native call with its Windows error.</summary>
    /// <param name="succeeded">Whether the native call succeeded.</param>
    /// <exception cref="NativeWin32Exception">The native call failed.</exception>
    internal static void Check(bool succeeded)
    {
        if (!succeeded)
        {
            throw new NativeWin32Exception(Marshal.GetLastWin32Error());
        }
    }

    /// <summary>Captures the DDC/CI brightness of every physical monitor.</summary>
    /// <param name="samples">The sample destination.</param>
    /// <param name="errors">The failure destination.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static void Enumerate(List<BrightnessSample> samples, List<string> errors) => Enumerate(AddMonitors, samples, errors);

    /// <summary>Captures the physical monitors of the listed logical monitors, and records an incomplete list.</summary>
    /// <param name="addMonitors">Lists the logical monitors and returns the native success result.</param>
    /// <param name="samples">The sample destination.</param>
    /// <param name="errors">The failure destination.</param>
    internal static void Enumerate(Func<List<IntPtr>, int> addMonitors, List<BrightnessSample> samples, List<string> errors)
    {
        var monitors = new List<IntPtr>();
        if (addMonitors(monitors) == 0)
        {
            errors.Add(new NativeWin32Exception(Marshal.GetLastWin32Error()).Message);
        }

        Capture(monitors, BrightnessDisplay.OpenForMonitor, samples, errors);
    }

    /// <summary>Captures physical monitors and records the failure of a logical monitor without skipping the others.</summary>
    /// <param name="monitors">The logical monitor handles.</param>
    /// <param name="open">Opens the physical monitors of a logical monitor.</param>
    /// <param name="samples">The sample destination.</param>
    /// <param name="errors">The failure destination.</param>
    internal static void Capture(
        List<IntPtr> monitors,
        Func<IntPtr, IReadOnlyList<ISystemSampler<BrightnessSample>>> open,
        List<BrightnessSample> samples,
        List<string> errors)
    {
        foreach (var monitor in monitors)
        {
            try
            {
                CaptureMonitor(monitor, open(monitor), samples);
            }
            catch (Exception exception) when (exception is NativeWin32Exception or DllNotFoundException or EntryPointNotFoundException)
            {
                errors.Add(exception.Message);
            }
        }
    }

    /// <summary>Captures and closes the physical monitors of one logical monitor.</summary>
    /// <param name="monitor">The logical monitor handle.</param>
    /// <param name="displays">The physical monitors, which this method closes.</param>
    /// <param name="samples">The sample destination.</param>
    private static void CaptureMonitor(IntPtr monitor, IReadOnlyList<ISystemSampler<BrightnessSample>> displays, List<BrightnessSample> samples)
    {
        try
        {
            for (var index = 0; index < displays.Count; index++)
            {
                var sample = displays[index].Capture();
                sample.Id = $"{monitor.ToInt64().ToString(System.Globalization.CultureInfo.InvariantCulture)}:{index.ToString(System.Globalization.CultureInfo.InvariantCulture)}";
                samples.Add(sample);
            }
        }
        finally
        {
            foreach (var display in displays)
            {
                display.Dispose();
            }
        }
    }

    /// <summary>Lists the logical monitors. The callback only stores handles, so no managed exception can cross the native caller.</summary>
    /// <param name="monitors">The destination list.</param>
    /// <returns>The native success result.</returns>
#if NETFRAMEWORK
    private static int AddMonitors(List<IntPtr> monitors)
    {
        MonitorCallback callback = (monitor, _, _, _) =>
        {
            monitors.Add(monitor);
            return 1;
        };
        var result = NativeMethods.EnumDisplayMonitors(IntPtr.Zero, IntPtr.Zero, Marshal.GetFunctionPointerForDelegate(callback), IntPtr.Zero);
        GC.KeepAlive(callback);
        return result;
    }
#else
    private static unsafe int AddMonitors(List<IntPtr> monitors)
    {
        using var destination = new GCHandle<List<IntPtr>>(monitors);
        delegate* unmanaged<IntPtr, IntPtr, IntPtr, IntPtr, int> callback = &AddMonitor;
        return NativeMethods.EnumDisplayMonitors(IntPtr.Zero, IntPtr.Zero, (IntPtr)callback, GCHandle<List<IntPtr>>.ToIntPtr(destination));
    }

    /// <summary>Stores one logical monitor.</summary>
    /// <param name="monitor">The logical monitor handle.</param>
    /// <param name="deviceContext">The unused device context.</param>
    /// <param name="rectangle">The unused monitor rectangle.</param>
    /// <param name="data">The handle of the destination list.</param>
    /// <returns>A nonzero value to continue the enumeration.</returns>
    [UnmanagedCallersOnly]
    private static int AddMonitor(IntPtr monitor, IntPtr deviceContext, IntPtr rectangle, IntPtr data)
    {
        GCHandle<List<IntPtr>>.FromIntPtr(data).Target.Add(monitor);
        return 1;
    }
#endif

    /// <summary>Native Windows API declarations.</summary>
#if NETFRAMEWORK
    internal static class NativeMethods
#else
    internal static partial class NativeMethods
#endif
    {
        /// <summary>Calls the documented EnumDisplayMonitors entry point.</summary>
        /// <param name="deviceContext">The native deviceContext parameter.</param>
        /// <param name="clip">The native clip parameter.</param>
        /// <param name="callback">The native callback parameter.</param>
        /// <param name="data">The native data parameter.</param>
        /// <returns>The native result.</returns>
#if NETFRAMEWORK
        [DllImport("user32.dll", ExactSpelling = true, SetLastError = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static extern int EnumDisplayMonitors(IntPtr deviceContext, IntPtr clip, IntPtr callback, IntPtr data);
#else
        [LibraryImport("user32.dll", SetLastError = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static partial int EnumDisplayMonitors(IntPtr deviceContext, IntPtr clip, IntPtr callback, IntPtr data);
#endif

        /// <summary>Calls the documented GetNumberOfPhysicalMonitorsFromHMONITOR entry point.</summary>
        /// <param name="monitor">The native monitor parameter.</param>
        /// <param name="count">The native count parameter.</param>
        /// <returns>The native result.</returns>
#if NETFRAMEWORK
        [DllImport("dxva2.dll", ExactSpelling = true, SetLastError = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static extern int GetNumberOfPhysicalMonitorsFromHMONITOR(IntPtr monitor, out uint count);
#else
        [LibraryImport("dxva2.dll", SetLastError = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static partial int GetNumberOfPhysicalMonitorsFromHMONITOR(IntPtr monitor, out uint count);
#endif

        /// <summary>Calls the documented GetPhysicalMonitorsFromHMONITOR entry point.</summary>
        /// <param name="monitor">The native monitor parameter.</param>
        /// <param name="count">The native count parameter.</param>
        /// <param name="monitors">The native monitors parameter.</param>
        /// <returns>The native result.</returns>
#if NETFRAMEWORK
        [DllImport("dxva2.dll", ExactSpelling = true, SetLastError = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static extern int GetPhysicalMonitorsFromHMONITOR(IntPtr monitor, uint count, IntPtr monitors);
#else
        [LibraryImport("dxva2.dll", SetLastError = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static partial int GetPhysicalMonitorsFromHMONITOR(IntPtr monitor, uint count, IntPtr monitors);
#endif

        /// <summary>Calls the documented DestroyPhysicalMonitor entry point.</summary>
        /// <param name="monitor">The native monitor parameter.</param>
        /// <returns>The native result.</returns>
#if NETFRAMEWORK
        [DllImport("dxva2.dll", ExactSpelling = true, SetLastError = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static extern int DestroyPhysicalMonitor(IntPtr monitor);
#else
        [LibraryImport("dxva2.dll", SetLastError = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static partial int DestroyPhysicalMonitor(IntPtr monitor);
#endif

        /// <summary>Calls the documented GetMonitorCapabilities entry point.</summary>
        /// <param name="monitor">The native monitor parameter.</param>
        /// <param name="capabilities">The native capabilities parameter.</param>
        /// <param name="colorTemperatures">The native colorTemperatures parameter.</param>
        /// <returns>The native result.</returns>
#if NETFRAMEWORK
        [DllImport("dxva2.dll", ExactSpelling = true, SetLastError = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static extern int GetMonitorCapabilities(BrightnessMonitorHandle monitor, out uint capabilities, out uint colorTemperatures);
#else
        [LibraryImport("dxva2.dll", SetLastError = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static partial int GetMonitorCapabilities(BrightnessMonitorHandle monitor, out uint capabilities, out uint colorTemperatures);
#endif

        /// <summary>Calls the documented GetMonitorBrightness entry point.</summary>
        /// <param name="monitor">The native monitor parameter.</param>
        /// <param name="minimum">The native minimum parameter.</param>
        /// <param name="current">The native current parameter.</param>
        /// <param name="maximum">The native maximum parameter.</param>
        /// <returns>The native result.</returns>
#if NETFRAMEWORK
        [DllImport("dxva2.dll", ExactSpelling = true, SetLastError = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static extern int GetMonitorBrightness(BrightnessMonitorHandle monitor, out uint minimum, out uint current, out uint maximum);
#else
        [LibraryImport("dxva2.dll", SetLastError = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static partial int GetMonitorBrightness(BrightnessMonitorHandle monitor, out uint minimum, out uint current, out uint maximum);
#endif

        /// <summary>Calls the documented SetMonitorBrightness entry point.</summary>
        /// <param name="monitor">The native monitor parameter.</param>
        /// <param name="value">The native value parameter.</param>
        /// <returns>The native result.</returns>
#if NETFRAMEWORK
        [DllImport("dxva2.dll", ExactSpelling = true, SetLastError = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static extern int SetMonitorBrightness(BrightnessMonitorHandle monitor, uint value);
#else
        [LibraryImport("dxva2.dll", SetLastError = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static partial int SetMonitorBrightness(BrightnessMonitorHandle monitor, uint value);
#endif
    }

    /// <summary>Calls Windows.</summary>
    private sealed class WindowsBrightnessMonitorApi : IBrightnessMonitorApi
    {
        /// <inheritdoc />
        public bool TryCount(IntPtr monitor, out uint count) => NativeMethods.GetNumberOfPhysicalMonitorsFromHMONITOR(monitor, out count) != 0;

        /// <inheritdoc />
        public bool TryOpen(IntPtr monitor, uint count, IntPtr entries) => NativeMethods.GetPhysicalMonitorsFromHMONITOR(monitor, count, entries) != 0;

        /// <inheritdoc />
        public bool TryReadCapabilities(BrightnessMonitorHandle monitor, out uint capabilities) => NativeMethods.GetMonitorCapabilities(monitor, out capabilities, out _) != 0;

        /// <inheritdoc />
        public bool TryRead(BrightnessMonitorHandle monitor, out uint minimum, out uint current, out uint maximum) =>
            NativeMethods.GetMonitorBrightness(monitor, out minimum, out current, out maximum) != 0;

        /// <inheritdoc />
        public bool TryWrite(BrightnessMonitorHandle monitor, uint value) => NativeMethods.SetMonitorBrightness(monitor, value) != 0;

        /// <inheritdoc />
        public bool TryClose(IntPtr monitor) => NativeMethods.DestroyPhysicalMonitor(monitor) != 0;
    }
}
