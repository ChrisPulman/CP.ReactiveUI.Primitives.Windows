// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring;
#endif

/// <summary>Owns a physical monitor handle. Windows numbers these handles from zero, so zero is a valid handle.</summary>
internal sealed class BrightnessMonitorHandle : SafeHandleMinusOneIsInvalid
{
    /// <summary>The native calls that close the handle.</summary>
    private readonly IBrightnessMonitorApi _api;

    /// <summary>Initializes a new instance of the <see cref="BrightnessMonitorHandle"/> class.</summary>
    /// <param name="value">The native handle.</param>
    /// <param name="api">The native calls that close the handle.</param>
    internal BrightnessMonitorHandle(IntPtr value, IBrightnessMonitorApi api)
        : base(true)
    {
        _api = api;
        SetHandle(value);
    }

    /// <summary>Closes the physical monitor.</summary>
    /// <returns><see langword="true"/> when Windows closed the handle.</returns>
    protected override bool ReleaseHandle() => _api.TryClose(handle);
}
