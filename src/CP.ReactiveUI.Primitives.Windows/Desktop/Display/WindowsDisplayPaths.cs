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

/// <summary>Reads active display paths using generated Windows bindings.</summary>
internal static class WindowsDisplayPaths
{
    /// <summary>The maximum number of attempts during a changing topology.</summary>
    private const int MaximumQueryAttempts = 3;

    /// <summary>Retrieves paths, retrying when the topology changes during enumeration.</summary>
    /// <returns>The active display paths.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static IReadOnlyList<DisplayPath> GetPaths() => Capture(Query);

    /// <summary>Applies the native status and retry contract to a query operation.</summary>
    /// <param name="query">A single enumeration attempt.</param>
    /// <returns>Every active source-to-target connection.</returns>
    /// <exception cref="Win32Exception">The native query failed or topology remained unstable.</exception>
    internal static IReadOnlyList<DisplayPath> Capture(Func<(int Status, IReadOnlyList<DisplayPath> Paths)> query)
    {
        for (var attempt = 0; attempt < MaximumQueryAttempts; attempt++)
        {
            var result = query();
            if (result.Status == (int)WIN32_ERROR.ERROR_SUCCESS)
            {
                return result.Paths;
            }

            if (result.Status != (int)WIN32_ERROR.ERROR_INSUFFICIENT_BUFFER)
            {
                throw new Win32Exception(result.Status);
            }
        }

        throw new Win32Exception((int)WIN32_ERROR.ERROR_INSUFFICIENT_BUFFER);
    }

    /// <summary>Reads one native snapshot, including source and target device metadata.</summary>
    /// <returns>The Win32 status and any complete snapshot.</returns>
    private static (int Status, IReadOnlyList<DisplayPath> Paths) Query()
    {
        const QUERY_DISPLAY_CONFIG_FLAGS flags = QUERY_DISPLAY_CONFIG_FLAGS.QDC_ONLY_ACTIVE_PATHS;
        var status = PInvoke.GetDisplayConfigBufferSizes(flags, out var pathCount, out var modeCount);
        if (status != WIN32_ERROR.ERROR_SUCCESS)
        {
            return ((int)status, []);
        }

        if (pathCount == 0)
        {
            return (0, []);
        }

        var paths = new DISPLAYCONFIG_PATH_INFO[pathCount];
        var modes = new DISPLAYCONFIG_MODE_INFO[modeCount];
        status = PInvoke.QueryDisplayConfig(flags, ref pathCount, paths, ref modeCount, modes);
        if (status != WIN32_ERROR.ERROR_SUCCESS)
        {
            return ((int)status, []);
        }

        var result = new DisplayPath[pathCount];
        for (var index = 0; index < pathCount; index++)
        {
            var path = paths[index];
            var target = ReadPath(path);
            if (target.Status != 0)
            {
                return (target.Status, []);
            }

            result[index] = target.Path;
        }

        return (0, Array.AsReadOnly(result));
    }

    /// <summary>Reads the device metadata for one source-to-target connection.</summary>
    /// <param name="path">The native connection.</param>
    /// <returns>The Win32 status and the complete managed connection on success.</returns>
    private static unsafe (int Status, DisplayPath Path) ReadPath(DISPLAYCONFIG_PATH_INFO path)
    {
        var source = new DISPLAYCONFIG_SOURCE_DEVICE_NAME
        {
            header = new DISPLAYCONFIG_DEVICE_INFO_HEADER
            {
                type = DISPLAYCONFIG_DEVICE_INFO_TYPE.DISPLAYCONFIG_DEVICE_INFO_GET_SOURCE_NAME,
                size = (uint)sizeof(DISPLAYCONFIG_SOURCE_DEVICE_NAME),
                adapterId = path.sourceInfo.adapterId,
                id = path.sourceInfo.id,
            },
        };
        var target = new DISPLAYCONFIG_TARGET_DEVICE_NAME
        {
            header = new DISPLAYCONFIG_DEVICE_INFO_HEADER
            {
                type = DISPLAYCONFIG_DEVICE_INFO_TYPE.DISPLAYCONFIG_DEVICE_INFO_GET_TARGET_NAME,
                size = (uint)sizeof(DISPLAYCONFIG_TARGET_DEVICE_NAME),
                adapterId = path.targetInfo.adapterId,
                id = path.targetInfo.id,
            },
        };
        var deviceStatus = PInvoke.DisplayConfigGetDeviceInfo(&source.header);
        if (deviceStatus != 0)
        {
            return (deviceStatus, null);
        }

        deviceStatus = PInvoke.DisplayConfigGetDeviceInfo(&target.header);
        return deviceStatus != 0 ? (deviceStatus, null) : (0, new DisplayPath(
            ((long)path.sourceInfo.adapterId.HighPart << 32) | path.sourceInfo.adapterId.LowPart,
            path.sourceInfo.id,
            ((long)path.targetInfo.adapterId.HighPart << 32) | path.targetInfo.adapterId.LowPart,
            path.targetInfo.id,
            source.viewGdiDeviceName.ToString(),
            target.monitorFriendlyDeviceName.ToString(),
            target.monitorDevicePath.ToString(),
            path.targetInfo.refreshRate.Numerator,
            path.targetInfo.refreshRate.Denominator,
            (DisplayRotation)path.targetInfo.rotation,
            (int)path.targetInfo.outputTechnology));
    }
}
