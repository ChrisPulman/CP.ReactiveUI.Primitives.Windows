// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Controllers;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Input.Controllers;
#endif

/// <summary>Reads one controller, and waits before it looks for a missing controller again, because that search is slow.</summary>
/// <param name="read">Reads the controller.</param>
/// <param name="timeProvider">The time provider.</param>
internal sealed class GameControllerSampler(Func<GameControllerState> read, TimeProvider timeProvider) : ISystemSampler<GameControllerState>
{
    /// <summary>The time between two searches for a missing controller.</summary>
    private static readonly TimeSpan SearchDelay = TimeSpan.FromSeconds(2);

    /// <summary>The time of the last search that found no controller, or <see langword="null"/> while the controller is connected.</summary>
    private long? _missingSince;

    /// <inheritdoc />
    public GameControllerState Capture()
    {
        if (_missingSince is { } timestamp && timeProvider.GetElapsedTime(timestamp) < SearchDelay)
        {
            return default;
        }

        var state = read();
        _missingSince = state.IsConnected ? null : timeProvider.GetTimestamp();
        return state;
    }

    /// <inheritdoc />
    public void Dispose()
    {
    }
}
