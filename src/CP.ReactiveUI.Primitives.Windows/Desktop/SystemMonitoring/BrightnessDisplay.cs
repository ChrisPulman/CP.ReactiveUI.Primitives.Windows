// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.CompilerServices;

#nullable enable
#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring;
#endif

/// <summary>A DDC/CI physical monitor session owning its native handle.</summary>
[System.Diagnostics.DebuggerDisplay("BrightnessDisplay: {Description}")]
public sealed class BrightnessDisplay : ISystemSampler<BrightnessSample>
{
    /// <summary>The number of characters in a native description.</summary>
    private const int NativeDescriptionLength = 128;

    /// <summary>The DDC/CI brightness capability flag.</summary>
    private const uint BrightnessCapability = 2;

    /// <summary>Synchronizes disposal and native requests.</summary>
    private readonly Lock _gate = new();

    /// <summary>The native calls.</summary>
    private readonly IBrightnessMonitorApi _api;

    /// <summary>The physical monitor handle.</summary>
    private readonly BrightnessMonitorHandle _handle;

    /// <summary>Initializes a new instance of the <see cref="BrightnessDisplay"/> class.</summary>
    /// <param name="handle">The physical monitor handle, which this session closes.</param>
    /// <param name="description">The physical monitor description.</param>
    /// <param name="api">The native calls.</param>
    internal BrightnessDisplay(IntPtr handle, string description, IBrightnessMonitorApi api)
    {
        _api = api;
        _handle = new(handle, api);
        Description = description;
    }

    /// <summary>Gets the physical monitor description.</summary>
    public string Description { get; }

    /// <summary>Opens physical monitors for a logical monitor. Dispose every returned session.</summary>
    /// <param name="monitor">The logical monitor handle.</param>
    /// <returns>The owned sessions.</returns>
    /// <exception cref="ArgumentException">Thrown when <c>monitor == IntPtr.Zero</c>.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static BrightnessDisplay[] OpenForMonitor(IntPtr monitor) => OpenForMonitor(monitor, BrightnessNativeMethods.Windows);

    /// <summary>Captures capability and brightness, retaining native failure information.</summary>
    /// <returns>The physical monitor brightness sample.</returns>
    public BrightnessSample Capture()
    {
        lock (_gate)
        {
            EnsureOpen();
            if (!_api.TryReadCapabilities(_handle, out var capabilities))
            {
                return new BrightnessSample { Description = Description, Transport = BrightnessTransport.DdcCi, Error = new NativeWin32Exception(Marshal.GetLastWin32Error()).Message, };
            }

            var supported = (capabilities & BrightnessCapability) != 0;
            if (!supported)
            {
                return new BrightnessSample { Description = Description, Transport = BrightnessTransport.DdcCi, Error = "The monitor does not report DDC/CI brightness capability." };
            }

            return _api.TryRead(_handle, out var minimum, out var current, out var maximum)
                ? new BrightnessSample { Description = Description, Transport = BrightnessTransport.DdcCi, IsSupported = true, Minimum = minimum, Current = current, Maximum = maximum }
                : new BrightnessSample { Description = Description, Transport = BrightnessTransport.DdcCi, IsSupported = true, Error = new NativeWin32Exception(Marshal.GetLastWin32Error()).Message };
        }
    }

    /// <summary>Immediately sets native brightness within the monitor's reported range.</summary>
    /// <param name="value">The brightness in native monitor units.</param>
    /// <returns>This session.</returns>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when <c>value &lt; minimum || value &gt; maximum</c>.</exception>
    public BrightnessDisplay SetBrightness(uint value)
    {
        lock (_gate)
        {
            EnsureOpen();
            BrightnessNativeMethods.Check(_api.TryRead(_handle, out var minimum, out _, out var maximum));
            if (value < minimum || value > maximum)
            {
                throw new ArgumentOutOfRangeException(nameof(value), "The value is outside this monitor's brightness range.");
            }

            BrightnessNativeMethods.Check(_api.TryWrite(_handle, value));
            return this;
        }
    }

    /// <summary>Closes the owned physical monitor handle.</summary>
    public void Dispose()
    {
        lock (_gate)
        {
            _handle.Dispose();
        }
    }

    /// <summary>Opens the physical monitors of a logical monitor through the supplied native calls.</summary>
    /// <param name="monitor">The logical monitor handle.</param>
    /// <param name="api">The native calls.</param>
    /// <returns>The owned sessions.</returns>
    /// <exception cref="ArgumentException">Thrown when <c>monitor == IntPtr.Zero</c>.</exception>
    internal static BrightnessDisplay[] OpenForMonitor(IntPtr monitor, IBrightnessMonitorApi api)
    {
        if (monitor == IntPtr.Zero)
        {
            throw new ArgumentException("A logical monitor handle is required.", nameof(monitor));
        }

        BrightnessNativeMethods.Check(api.TryCount(monitor, out var count));
        if (count == 0)
        {
            return [];
        }

        var stride = IntPtr.Size + (NativeDescriptionLength * sizeof(char));
        var sessions = new BrightnessDisplay[checked((int)count)];
        var buffer = Marshal.AllocHGlobal(checked(sessions.Length * stride));
        try
        {
            BrightnessNativeMethods.Check(api.TryOpen(monitor, count, buffer));
            for (var index = 0; index < sessions.Length; index++)
            {
                var entry = IntPtr.Add(buffer, index * stride);
                sessions[index] = new(Marshal.ReadIntPtr(entry), ReadDescription(IntPtr.Add(entry, IntPtr.Size)), api);
            }

            return sessions;
        }
        finally
        {
            Marshal.FreeHGlobal(buffer);
        }
    }

    /// <summary>Reads a description that ends at its first null character or fills the native buffer.</summary>
    /// <param name="address">The address of the native buffer.</param>
    /// <returns>The description.</returns>
    private static string ReadDescription(IntPtr address)
    {
        var characters = Marshal.PtrToStringUni(address, NativeDescriptionLength);
        var end = characters.IndexOf('\0');
        return end < 0 ? characters : characters.Remove(end);
    }

    /// <summary>Rejects a closed session.</summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private void EnsureOpen() => Throw.IfDisposed(_handle.IsClosed, this);
}
