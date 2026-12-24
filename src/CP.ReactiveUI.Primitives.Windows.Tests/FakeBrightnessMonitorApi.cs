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

/// <summary>Simulates DDC/CI physical monitors and records how they are used.</summary>
/// <param name="monitors">The handle and description of each physical monitor.</param>
internal sealed class FakeBrightnessMonitorApi(params (int Handle, string Description)[] monitors) : IBrightnessMonitorApi
{
    /// <summary>The number of characters in a native description.</summary>
    internal const int DescriptionLength = 128;

    /// <summary>Gets the name of the native call that fails.</summary>
    internal string? FailedCall { get; init; }

    /// <summary>Gets the reported capability flags. Two means brightness.</summary>
    internal uint Capabilities { get; init; } = 2U;

    /// <summary>Gets the lowest accepted brightness.</summary>
    internal uint Minimum { get; init; } = 10U;

    /// <summary>Gets the highest accepted brightness.</summary>
    internal uint Maximum { get; init; } = 90U;

    /// <summary>Gets the current brightness, which a successful write changes.</summary>
    internal uint Current { get; private set; } = 40U;

    /// <summary>Gets the closed handles, in order.</summary>
    internal List<int> ClosedHandles { get; } = [];

    /// <inheritdoc />
    public bool TryCount(IntPtr monitor, out uint count)
    {
        count = (uint)monitors.Length;
        return FailedCall != nameof(TryCount);
    }

    /// <inheritdoc />
    public bool TryOpen(IntPtr monitor, uint count, IntPtr entries)
    {
        foreach (var (handle, description) in monitors)
        {
            // Windows ends a short description with a null character and leaves the rest of the buffer undefined.
            var characters = (description.Length < DescriptionLength ? $"{description}\0" : description).PadRight(DescriptionLength, '?');
            Marshal.WriteIntPtr(entries, new(handle));
            entries = IntPtr.Add(entries, IntPtr.Size);
            Marshal.Copy(characters.ToCharArray(), 0, entries, DescriptionLength);
            entries = IntPtr.Add(entries, DescriptionLength * sizeof(char));
        }

        return FailedCall != nameof(TryOpen);
    }

    /// <inheritdoc />
    public bool TryReadCapabilities(BrightnessMonitorHandle monitor, out uint capabilities)
    {
        capabilities = Capabilities;
        return FailedCall != nameof(TryReadCapabilities);
    }

    /// <inheritdoc />
    public bool TryRead(BrightnessMonitorHandle monitor, out uint minimum, out uint current, out uint maximum)
    {
        (minimum, current, maximum) = (Minimum, Current, Maximum);
        return FailedCall != nameof(TryRead);
    }

    /// <inheritdoc />
    public bool TryWrite(BrightnessMonitorHandle monitor, uint value)
    {
        if (FailedCall == nameof(TryWrite))
        {
            return false;
        }

        Current = value;
        return true;
    }

    /// <inheritdoc />
    public bool TryClose(IntPtr monitor)
    {
        ClosedHandles.Add(monitor.ToInt32());
        return true;
    }
}
