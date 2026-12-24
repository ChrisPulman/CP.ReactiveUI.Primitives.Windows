// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring;
#endif

/// <summary>Decides when a cached reading is out of date. A system clock that moves back ends the window, so it cannot freeze a reading.</summary>
/// <param name="interval">How long a reading is current, or zero to refresh every time.</param>
internal sealed class RefreshWindow(TimeSpan interval)
{
    /// <summary>The time of the last reading, or null before the first one.</summary>
    private DateTimeOffset? _readAt;

    /// <summary>Checks whether a new reading is needed.</summary>
    /// <param name="now">The current time.</param>
    /// <returns><see langword="true"/> when the last reading is missing or out of date.</returns>
    internal bool IsDue(DateTimeOffset now) => _readAt is not { } readAt || now < readAt || now - readAt >= interval;

    /// <summary>Starts a new window.</summary>
    /// <param name="now">The time of the reading.</param>
    internal void Restart(DateTimeOffset now) => _readAt = now;
}
