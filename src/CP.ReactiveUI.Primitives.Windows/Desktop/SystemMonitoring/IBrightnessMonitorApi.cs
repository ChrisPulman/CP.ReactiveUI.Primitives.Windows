// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring;
#endif

/// <summary>Provides the native calls that open, read, control, and close DDC/CI physical monitors.</summary>
internal interface IBrightnessMonitorApi
{
    /// <summary>Counts the physical monitors of a logical monitor.</summary>
    /// <param name="monitor">The logical monitor handle.</param>
    /// <param name="count">Receives the number of physical monitors.</param>
    /// <returns><see langword="true"/> when the call succeeds.</returns>
    bool TryCount(IntPtr monitor, out uint count);

    /// <summary>Opens the physical monitors of a logical monitor.</summary>
    /// <param name="monitor">The logical monitor handle.</param>
    /// <param name="count">The number of physical monitors.</param>
    /// <param name="entries">The destination for the packed handles and descriptions.</param>
    /// <returns><see langword="true"/> when the call succeeds.</returns>
    bool TryOpen(IntPtr monitor, uint count, IntPtr entries);

    /// <summary>Reads the DDC/CI capabilities of a physical monitor.</summary>
    /// <param name="monitor">The physical monitor handle.</param>
    /// <param name="capabilities">Receives the capability flags.</param>
    /// <returns><see langword="true"/> when the call succeeds.</returns>
    bool TryReadCapabilities(BrightnessMonitorHandle monitor, out uint capabilities);

    /// <summary>Reads the brightness of a physical monitor.</summary>
    /// <param name="monitor">The physical monitor handle.</param>
    /// <param name="minimum">Receives the minimum brightness.</param>
    /// <param name="current">Receives the current brightness.</param>
    /// <param name="maximum">Receives the maximum brightness.</param>
    /// <returns><see langword="true"/> when the call succeeds.</returns>
    bool TryRead(BrightnessMonitorHandle monitor, out uint minimum, out uint current, out uint maximum);

    /// <summary>Sets the brightness of a physical monitor.</summary>
    /// <param name="monitor">The physical monitor handle.</param>
    /// <param name="value">The brightness in native monitor units.</param>
    /// <returns><see langword="true"/> when the call succeeds.</returns>
    bool TryWrite(BrightnessMonitorHandle monitor, uint value);

    /// <summary>Closes a physical monitor handle.</summary>
    /// <param name="monitor">The physical monitor handle.</param>
    /// <returns><see langword="true"/> when the call succeeds.</returns>
    bool TryClose(IntPtr monitor);
}
