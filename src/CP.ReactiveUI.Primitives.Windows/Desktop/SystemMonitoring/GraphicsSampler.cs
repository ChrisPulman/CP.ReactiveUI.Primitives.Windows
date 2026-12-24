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

/// <summary>Samples GPU counters and keeps the slower adapter inventory between samples.</summary>
/// <param name="counters">The GPU counters, which this sampler owns.</param>
/// <param name="readInventory">Reads the adapter inventory.</param>
/// <param name="timeProvider">The clock that ages the inventory.</param>
internal sealed class GraphicsSampler(
    ISystemSampler<IReadOnlyList<PerformanceCounterSample>> counters,
    Func<WmiQueryResult> readInventory,
    TimeProvider timeProvider) : ISystemSampler<GraphicsSnapshot>
{
    /// <summary>The refresh period for adapter inventory, in minutes.</summary>
    private const int InventoryCacheMinutes = 5;

    /// <summary>The English GPU counter paths.</summary>
    private static readonly string[] CounterPaths =
    [
        @"\GPU Engine(*)\Utilization Percentage",
        @"\GPU Adapter Memory(*)\Dedicated Usage",
        @"\GPU Adapter Memory(*)\Shared Usage",
        @"\GPU Process Memory(*)\Dedicated Usage",
        @"\GPU Process Memory(*)\Shared Usage",
    ];

    /// <summary>Decides when the inventory is out of date.</summary>
    private readonly RefreshWindow _window = new(TimeSpan.FromMinutes(InventoryCacheMinutes));

    /// <summary>The cached adapter inventory.</summary>
    private WmiQueryResult _inventory = new(WmiQueryStatus.Available, []);

    /// <summary>Initializes a new instance of the <see cref="GraphicsSampler"/> class over the Windows providers.</summary>
    internal GraphicsSampler()
        : this(
            new PerformanceCounterQuery(CounterPaths),
            static () => WindowsManagement.Query(@"root\cimv2", "SELECT * FROM Win32_VideoController"),
            TimeProvider.System)
    {
    }

    /// <inheritdoc />
    public GraphicsSnapshot Capture()
    {
        var now = timeProvider.GetUtcNow();
        if (_window.IsDue(now))
        {
            _inventory = readInventory();
            _window.Restart(now);
        }

        return new(_inventory, counters.Capture());
    }

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Dispose() => counters.Dispose();
}
