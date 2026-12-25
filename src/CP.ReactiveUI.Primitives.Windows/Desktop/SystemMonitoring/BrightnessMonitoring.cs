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

/// <summary>Read-only internal panel and DDC/CI brightness monitoring.</summary>
public static class BrightnessMonitoring
{
    /// <summary>The bounded WMI query timeout.</summary>
    private const int QueryTimeoutSeconds = 5;

    /// <summary>Captures display brightness and provider failures.</summary>
    /// <returns>The brightness inventory.</returns>
    public static BrightnessSnapshot Capture()
    {
        var samples = new List<BrightnessSample>();
        var errors = new List<string>();
        AddPanels(QueryPanels(), samples, errors);
        BrightnessNativeMethods.Enumerate(samples, errors);
        return new BrightnessSnapshot { Timestamp = TimeProvider.System.GetUtcNow(), Displays = samples.ToArray(), Errors = errors.ToArray() };
    }

    /// <summary>Gets the current display inventory. Capture also exposes inventory errors.</summary>
    /// <returns>The discovered displays.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static BrightnessSample[] GetDisplays() => Capture().Displays;

    /// <summary>Observes brightness with an independent sampler per subscription.</summary>
    /// <param name="interval">The positive polling interval.</param>
    /// <returns>The brightness stream.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="interval"/> is shorter than one millisecond or too long for a Windows timer.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static IObservable<BrightnessSnapshot> Observe(TimeSpan interval) => SystemPolling.Observe(static () => new BrightnessSampler(), interval);

    /// <summary>Adds the active internal panels, or the reason they are unavailable.</summary>
    /// <param name="panels">The panel query result.</param>
    /// <param name="samples">The sample destination.</param>
    /// <param name="errors">The failure destination.</param>
    internal static void AddPanels(WmiQueryResult panels, List<BrightnessSample> samples, List<string> errors)
    {
        foreach (var panel in panels.Rows)
        {
            if (panel.Boolean("Active") != true)
            {
                continue;
            }

            samples.Add(new()
            {
                Id = panel.String("InstanceName") ?? string.Empty,
                Description = "Internal panel",
                Transport = BrightnessTransport.Wmi,
                IsSupported = true,
                Current = panel.UInt32("CurrentBrightness"),
                Minimum = 0,
                Maximum = BrightnessPanel.MaximumPercentage,
            });
        }

        if (panels.Error is not null)
        {
            errors.Add(panels.Error);
        }
    }

    /// <summary>Reads internal panel brightness from the display driver provider.</summary>
    /// <returns>The panel rows and provider availability.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static WmiQueryResult QueryPanels() =>
        WindowsManagement.Query(
            BrightnessPanel.PanelNamespace,
            "SELECT InstanceName, CurrentBrightness, Active FROM WmiMonitorBrightness",
            TimeSpan.FromSeconds(QueryTimeoutSeconds));

    /// <summary>Provides BrightnessSampler operations.</summary>
    private sealed class BrightnessSampler : ISystemSampler<BrightnessSnapshot>
    {
        /// <summary>Provides Capture operations.</summary>
        /// <returns>The operation result.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public BrightnessSnapshot Capture() => BrightnessMonitoring.Capture();

        /// <summary>Provides Dispose operations.</summary>
        public void Dispose()
        {
        }
    }
}
