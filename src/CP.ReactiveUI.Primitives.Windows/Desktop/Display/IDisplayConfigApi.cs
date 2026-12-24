// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using Windows.Win32.Devices.Display;
using Windows.Win32.Foundation;

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Display;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Display;
#endif

/// <summary>Native methods that read the active display configuration.</summary>
internal interface IDisplayConfigApi
{
    /// <summary>Gets the number of active paths and display modes.</summary>
    /// <param name="pathCount">The number of paths.</param>
    /// <param name="modeCount">The number of modes.</param>
    /// <returns>The Win32 status.</returns>
    WIN32_ERROR GetBufferSizes(out uint pathCount, out uint modeCount);

    /// <summary>Reads the active paths and display modes.</summary>
    /// <param name="paths">The destination of the paths.</param>
    /// <param name="modes">The destination of the modes.</param>
    /// <param name="pathCount">The number of paths that were read.</param>
    /// <returns>The Win32 status.</returns>
    WIN32_ERROR QueryPaths(DISPLAYCONFIG_PATH_INFO[] paths, DISPLAYCONFIG_MODE_INFO[] modes, out uint pathCount);

    /// <summary>Reads the names of a source.</summary>
    /// <param name="source">The request, which receives the names.</param>
    /// <returns>The Win32 status.</returns>
    int GetSourceName(ref DISPLAYCONFIG_SOURCE_DEVICE_NAME source);

    /// <summary>Reads the names of a target.</summary>
    /// <param name="target">The request, which receives the names.</param>
    /// <returns>The Win32 status.</returns>
    int GetTargetName(ref DISPLAYCONFIG_TARGET_DEVICE_NAME target);
}
