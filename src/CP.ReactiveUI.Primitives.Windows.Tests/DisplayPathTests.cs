// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using Windows.Win32.Devices.Display;
using Windows.Win32.Foundation;
#if REACTIVE_TEST_SHIM
using DisplayPath = CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Display.DisplayPath;
using DisplayRotation = CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Display.DisplayRotation;
using IDisplayConfigApi = CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Display.IDisplayConfigApi;
using WindowsDisplayConfigApi = CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Display.WindowsDisplayConfigApi;
using WindowsDisplayPaths = CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Display.WindowsDisplayPaths;
#else
using DisplayPath = CP.ReactiveUI.Primitives.Windows.Desktop.Display.DisplayPath;
using DisplayRotation = CP.ReactiveUI.Primitives.Windows.Desktop.Display.DisplayRotation;
using IDisplayConfigApi = CP.ReactiveUI.Primitives.Windows.Desktop.Display.IDisplayConfigApi;
using WindowsDisplayConfigApi = CP.ReactiveUI.Primitives.Windows.Desktop.Display.WindowsDisplayConfigApi;
using WindowsDisplayPaths = CP.ReactiveUI.Primitives.Windows.Desktop.Display.WindowsDisplayPaths;
#endif

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies display path enumeration status handling and exact connection data.</summary>
public sealed class DisplayPathTests
{
    /// <summary>The native insufficient-buffer status.</summary>
    private const int InsufficientBuffer = 122;

    /// <summary>The native access-denied status.</summary>
    private const int AccessDenied = 5;

    /// <summary>The native status of a display driver that does not describe its configuration.</summary>
    private const int NotSupported = 50;

    /// <summary>The native status of an unspecified failure.</summary>
    private const int GeneralFailure = 31;

    /// <summary>The expected successful query attempt count.</summary>
    private const int SuccessfulAttemptCount = 2;

    /// <summary>The maximum retry count.</summary>
    private const int MaximumAttemptCount = 3;

    /// <summary>The second mirrored target identifier.</summary>
    private const uint SecondTargetId = 2U;

    /// <summary>The shared adapter identifier.</summary>
    private const long AdapterId = 10;

    /// <summary>The exact test refresh rate numerator.</summary>
    private const uint RefreshNumerator = 60_000U;

    /// <summary>The exact test refresh rate denominator.</summary>
    private const uint RefreshDenominator = 1_001U;

    /// <summary>The identifier of a source that belongs to the source adapter.</summary>
    private const uint SourceId = 3U;

    /// <summary>The source adapter, whose low part has its highest bit set.</summary>
    private static readonly LUID SourceAdapter = new() { HighPart = 1, LowPart = 0x80000001U };

    /// <summary>The target adapter.</summary>
    private static readonly LUID TargetAdapter = new() { HighPart = 0, LowPart = 7U };

    /// <summary>Verifies the retry keeps every mirrored target and the exact rational refresh rate.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task Capture_RetriesAndPreservesMirroredConnectionsAsync()
    {
        var calls = 0;
        var first = CreatePath(1);
        var second = CreatePath(SecondTargetId);
        IReadOnlyList<DisplayPath> paths = [first, second];
        var result = WindowsDisplayPaths.Capture(() =>
        {
            calls++;
            return calls == 1 ? (InsufficientBuffer, []) : (0, paths);
        });

        await Assert.That(calls).IsEqualTo(SuccessfulAttemptCount);
        await Assert.That(result.Count).IsEqualTo(SuccessfulAttemptCount);
        await Assert.That(result[0].SourceId).IsEqualTo(result[1].SourceId);
        await Assert.That(result[0].TargetId).IsEqualTo(1U);
        await Assert.That(result[1].TargetId).IsEqualTo(SecondTargetId);
        await Assert.That(result[0].RefreshRateNumerator).IsEqualTo(RefreshNumerator);
        await Assert.That(result[0].RefreshRateDenominator).IsEqualTo(RefreshDenominator);
        await Assert.That(result[0].Rotation).IsEqualTo(DisplayRotation.Rotate90);
        await Assert.That(result[0].OutputTechnology).IsEqualTo(-1);
    }

    /// <summary>Verifies a failure is explicit and retains the Windows error code.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task Capture_ReportsNativeFailureAsync()
    {
        Win32Exception failure = null;
        try
        {
            _ = WindowsDisplayPaths.Capture(static () => (AccessDenied, []));
        }
        catch (Win32Exception error)
        {
            failure = error;
        }

        await Assert.That(failure).IsNotNull();
        await Assert.That(failure.NativeErrorCode).IsEqualTo(AccessDenied);
    }

    /// <summary>Verifies continuously changing topology stops after three attempts.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task Capture_BoundsRetriesAsync()
    {
        var calls = 0;
        Win32Exception failure = null;
        try
        {
            _ = WindowsDisplayPaths.Capture(() =>
            {
                calls++;
                return (InsufficientBuffer, []);
            });
        }
        catch (Win32Exception error)
        {
            failure = error;
        }

        await Assert.That(calls).IsEqualTo(MaximumAttemptCount);
        await Assert.That(failure).IsNotNull();
        await Assert.That(failure.NativeErrorCode).IsEqualTo(InsufficientBuffer);
    }

    /// <summary>Verifies successful empty snapshots remain successful.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task Capture_ReturnsEmptySnapshotAsync()
    {
        var result = WindowsDisplayPaths.Capture(static () => (0, []));
        await Assert.That(result.Count).IsEqualTo(0);
    }

    /// <summary>Verifies that a connection holds the identifiers, names and timing that Windows reports.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task GetPaths_ReadsConnectionsAndTheirNamesAsync()
    {
        var api = new FakeDisplayConfigApi(CreateNativePath(1U), CreateNativePath(SecondTargetId));

        var paths = WindowsDisplayPaths.GetPaths(api);

        await Assert.That(paths.Count).IsEqualTo(Two);
        await Assert.That(paths[0]).IsEqualTo(new(
            0x1_8000_0001,
            SourceId,
            TargetAdapter.LowPart,
            1U,
            "DISPLAY3",
            "Monitor 1",
            "Path 1",
            RefreshNumerator,
            RefreshDenominator,
            DisplayRotation.Rotate90,
            (int)DISPLAYCONFIG_VIDEO_OUTPUT_TECHNOLOGY.DISPLAYCONFIG_OUTPUT_TECHNOLOGY_HDMI));
        await Assert.That(paths[1].TargetId).IsEqualTo(SecondTargetId);
        await Assert.That(paths[1].TargetFriendlyName).IsEqualTo("Monitor 2");
    }

    /// <summary>Verifies that every native failure is reported with its status.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task GetPaths_ReportsEveryNativeFailureAsync()
    {
        var path = CreateNativePath(1U);
        FakeDisplayConfigApi[] apis =
        [
            new(path) { SizeStatus = WIN32_ERROR.ERROR_ACCESS_DENIED },
            new(path) { QueryStatus = WIN32_ERROR.ERROR_ACCESS_DENIED },
            new(path) { SourceStatus = AccessDenied },
            new(path) { TargetStatus = AccessDenied },
        ];

        foreach (var api in apis)
        {
            var failure = await Assert.That(() => WindowsDisplayPaths.GetPaths(api)).Throws<Win32Exception>();
            await Assert.That(failure.NativeErrorCode).IsEqualTo(AccessDenied);
        }
    }

    /// <summary>Verifies that the paths are read again when connections were added after their number was read.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task GetPaths_ReadsAgainAfterConnectionsWereAddedAsync()
    {
        var api = new FakeDisplayConfigApi(CreateNativePath(1U)) { LateConnections = [CreateNativePath(SecondTargetId)] };

        var paths = WindowsDisplayPaths.GetPaths(api);

        await Assert.That(api.Queries).IsEqualTo(Two);
        await Assert.That(paths.Count).IsEqualTo(Two);
        await Assert.That(paths[1].TargetId).IsEqualTo(SecondTargetId);
    }

    /// <summary>Verifies that only the remaining paths are returned when connections were removed after their number was read.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task GetPaths_LeavesOutRemovedConnectionsAsync()
    {
        var api = new FakeDisplayConfigApi(CreateNativePath(1U), CreateNativePath(SecondTargetId)) { RemovedConnections = 1 };

        var paths = WindowsDisplayPaths.GetPaths(api);

        await Assert.That(paths.Count).IsEqualTo(1);
        await Assert.That(paths[0].TargetId).IsEqualTo(1U);
    }

    /// <summary>Verifies that no paths are queried when there is no connection.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task GetPaths_ReturnsNothingWithoutConnectionsAsync()
    {
        var api = new FakeDisplayConfigApi();

        await Assert.That(WindowsDisplayPaths.GetPaths(api).Count).IsEqualTo(0);
        await Assert.That(api.Queries).IsEqualTo(0);
    }

    /// <summary>Verifies that the paths of this computer start at the displays that Windows lists, or that Windows reports why it has none.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task GetPaths_StartAtTheDisplaysOfThisComputerAsync()
    {
        IReadOnlyList<DisplayPath> paths;
        try
        {
            paths = DisplayTopology.GetPaths();
        }
        catch (Win32Exception error)
        {
            await Assert.That(error.NativeErrorCode is AccessDenied or NotSupported or GeneralFailure).IsTrue();
            return;
        }

        List<string> displays = [];
        foreach (var display in DisplayTopology.GetSnapshot())
        {
            displays.Add(display.DeviceName);
        }

        foreach (var path in paths)
        {
            await Assert.That(displays).Contains(path.SourceDeviceName);
        }
    }

    /// <summary>Verifies that Windows gives no names for an unknown adapter and no paths for an empty buffer.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task NativeApi_RejectsUnknownAdaptersAndEmptyBuffersAsync()
    {
        var api = new WindowsDisplayConfigApi();
        var source = default(DISPLAYCONFIG_SOURCE_DEVICE_NAME);
        var target = default(DISPLAYCONFIG_TARGET_DEVICE_NAME);
        source.header = CreateHeader(DISPLAYCONFIG_DEVICE_INFO_TYPE.DISPLAYCONFIG_DEVICE_INFO_GET_SOURCE_NAME, FakeDisplayConfigApi.SourceNameSize);
        target.header = CreateHeader(DISPLAYCONFIG_DEVICE_INFO_TYPE.DISPLAYCONFIG_DEVICE_INFO_GET_TARGET_NAME, FakeDisplayConfigApi.TargetNameSize);

        var status = api.QueryPaths([], [], out var pathCount);

        await Assert.That(api.GetSourceName(ref source)).IsNotEqualTo(0);
        await Assert.That(api.GetTargetName(ref target)).IsNotEqualTo(0);
        await Assert.That(status == WIN32_ERROR.ERROR_SUCCESS && pathCount != 0).IsFalse();
    }

    /// <summary>Creates the header of a request for an adapter that does not exist.</summary>
    /// <param name="type">The requested information.</param>
    /// <param name="size">The size of the request.</param>
    /// <returns>The header.</returns>
    private static DISPLAYCONFIG_DEVICE_INFO_HEADER CreateHeader(DISPLAYCONFIG_DEVICE_INFO_TYPE type, uint size) =>
        new() { type = type, size = size, adapterId = new() { HighPart = int.MaxValue, LowPart = uint.MaxValue }, id = uint.MaxValue };

    /// <summary>Creates a native connection of the test adapters.</summary>
    /// <param name="targetId">The target identifier.</param>
    /// <returns>The native connection.</returns>
    private static DISPLAYCONFIG_PATH_INFO CreateNativePath(uint targetId)
    {
        var path = default(DISPLAYCONFIG_PATH_INFO);
        path.sourceInfo.adapterId = SourceAdapter;
        path.sourceInfo.id = SourceId;
        path.targetInfo.adapterId = TargetAdapter;
        path.targetInfo.id = targetId;
        path.targetInfo.refreshRate.Numerator = RefreshNumerator;
        path.targetInfo.refreshRate.Denominator = RefreshDenominator;
        path.targetInfo.rotation = DISPLAYCONFIG_ROTATION.DISPLAYCONFIG_ROTATION_ROTATE90;
        path.targetInfo.outputTechnology = DISPLAYCONFIG_VIDEO_OUTPUT_TECHNOLOGY.DISPLAYCONFIG_OUTPUT_TECHNOLOGY_HDMI;
        return path;
    }

    /// <summary>Creates a mirrored target with an exact refresh rate.</summary>
    /// <param name="targetId">The target identifier.</param>
    /// <returns>The managed path.</returns>
    private static DisplayPath CreatePath(uint targetId) =>
        new(AdapterId, 0, AdapterId, targetId, "DISPLAY1", "Sample monitor", "device", RefreshNumerator, RefreshDenominator, DisplayRotation.Rotate90, -1);

    /// <summary>Answers display configuration queries as Windows does.</summary>
    /// <param name="paths">The active connections.</param>
    private sealed class FakeDisplayConfigApi(params DISPLAYCONFIG_PATH_INFO[] paths) : IDisplayConfigApi
    {
        /// <summary>The size of the native DISPLAYCONFIG_SOURCE_DEVICE_NAME structure.</summary>
        internal const uint SourceNameSize = 84U;

        /// <summary>The size of the native DISPLAYCONFIG_TARGET_DEVICE_NAME structure.</summary>
        internal const uint TargetNameSize = 420U;

        /// <summary>The active connections.</summary>
        private DISPLAYCONFIG_PATH_INFO[] _paths = paths;

        /// <summary>Gets the status of the size query.</summary>
        internal WIN32_ERROR SizeStatus { get; init; }

        /// <summary>Gets the status of the path query.</summary>
        internal WIN32_ERROR QueryStatus { get; init; }

        /// <summary>Gets the status of the source name query.</summary>
        internal int SourceStatus { get; init; }

        /// <summary>Gets the status of the target name query.</summary>
        internal int TargetStatus { get; init; }

        /// <summary>Gets the connections that are added after the first size query.</summary>
        internal DISPLAYCONFIG_PATH_INFO[] LateConnections { get; init; } = [];

        /// <summary>Gets the number of connections that are removed after the size query.</summary>
        internal int RemovedConnections { get; init; }

        /// <summary>Gets the number of path queries.</summary>
        internal int Queries { get; private set; }

        /// <inheritdoc />
        public WIN32_ERROR GetBufferSizes(out uint pathCount, out uint modeCount)
        {
            pathCount = (uint)_paths.Length;
            modeCount = (uint)(_paths.Length * Two);
            return SizeStatus;
        }

        /// <inheritdoc />
        public WIN32_ERROR QueryPaths(DISPLAYCONFIG_PATH_INFO[] paths, DISPLAYCONFIG_MODE_INFO[] modes, out uint pathCount)
        {
            Queries++;
            if (Queries == 1)
            {
                _paths = [.. _paths.AsSpan(0, _paths.Length - RemovedConnections), .. LateConnections];
            }

            pathCount = (uint)_paths.Length;
            if (paths.Length < _paths.Length || modes.Length < _paths.Length * Two)
            {
                return WIN32_ERROR.ERROR_INSUFFICIENT_BUFFER;
            }

            _paths.CopyTo(paths, 0);
            return QueryStatus;
        }

        /// <inheritdoc />
        public int GetSourceName(ref DISPLAYCONFIG_SOURCE_DEVICE_NAME source)
        {
            if (!IsRequest(source.header, DISPLAYCONFIG_DEVICE_INFO_TYPE.DISPLAYCONFIG_DEVICE_INFO_GET_SOURCE_NAME, SourceNameSize, SourceAdapter))
            {
                return (int)WIN32_ERROR.ERROR_INVALID_PARAMETER;
            }

            source.viewGdiDeviceName = $"DISPLAY{source.header.id}";
            return SourceStatus;
        }

        /// <inheritdoc />
        public int GetTargetName(ref DISPLAYCONFIG_TARGET_DEVICE_NAME target)
        {
            if (!IsRequest(target.header, DISPLAYCONFIG_DEVICE_INFO_TYPE.DISPLAYCONFIG_DEVICE_INFO_GET_TARGET_NAME, TargetNameSize, TargetAdapter))
            {
                return (int)WIN32_ERROR.ERROR_INVALID_PARAMETER;
            }

            target.monitorFriendlyDeviceName = $"Monitor {target.header.id}";
            target.monitorDevicePath = $"Path {target.header.id}";
            return TargetStatus;
        }

        /// <summary>Determines whether a request is complete.</summary>
        /// <param name="header">The header of the request.</param>
        /// <param name="type">The expected request type.</param>
        /// <param name="size">The expected size.</param>
        /// <param name="adapter">The expected adapter.</param>
        /// <returns><see langword="true" /> when Windows would accept the request.</returns>
        private static bool IsRequest(DISPLAYCONFIG_DEVICE_INFO_HEADER header, DISPLAYCONFIG_DEVICE_INFO_TYPE type, uint size, LUID adapter) =>
            header.type == type
            && header.size == size
            && header.adapterId.HighPart == adapter.HighPart
            && header.adapterId.LowPart == adapter.LowPart;
    }
}
