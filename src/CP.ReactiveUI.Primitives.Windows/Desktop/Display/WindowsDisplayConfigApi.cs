// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using Windows.Win32;
using Windows.Win32.Devices.Display;
using Windows.Win32.Foundation;

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Display;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Display;
#endif

/// <summary>Windows-backed display configuration API.</summary>
internal sealed class WindowsDisplayConfigApi : IDisplayConfigApi
{
    /// <summary>Limits the queries to active paths.</summary>
    private const QUERY_DISPLAY_CONFIG_FLAGS Flags = QUERY_DISPLAY_CONFIG_FLAGS.QDC_ONLY_ACTIVE_PATHS;

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public WIN32_ERROR GetBufferSizes(out uint pathCount, out uint modeCount) =>
        PInvoke.GetDisplayConfigBufferSizes(Flags, out pathCount, out modeCount);

    /// <inheritdoc />
    public WIN32_ERROR QueryPaths(DISPLAYCONFIG_PATH_INFO[] paths, DISPLAYCONFIG_MODE_INFO[] modes, out uint pathCount)
    {
        pathCount = (uint)paths.Length;
        var modeCount = (uint)modes.Length;
        return PInvoke.QueryDisplayConfig(Flags, ref pathCount, paths, ref modeCount, modes);
    }

    /// <inheritdoc />
    public unsafe int GetSourceName(ref DISPLAYCONFIG_SOURCE_DEVICE_NAME source)
    {
        fixed (DISPLAYCONFIG_DEVICE_INFO_HEADER* header = &source.header)
        {
            return PInvoke.DisplayConfigGetDeviceInfo(header);
        }
    }

    /// <inheritdoc />
    public unsafe int GetTargetName(ref DISPLAYCONFIG_TARGET_DEVICE_NAME target)
    {
        fixed (DISPLAYCONFIG_DEVICE_INFO_HEADER* header = &target.header)
        {
            return PInvoke.DisplayConfigGetDeviceInfo(header);
        }
    }
}
