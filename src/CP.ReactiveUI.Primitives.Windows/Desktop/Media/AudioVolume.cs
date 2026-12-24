// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Media;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Media;
#endif

/// <summary>The volume of an audio device.</summary>
/// <param name="DeviceId">The device that has this volume.</param>
/// <param name="Level">The position of the volume slider, from 0 to 1.</param>
/// <param name="IsMuted">Whether the device is muted.</param>
[DebuggerDisplay("{Percent} %, muted: {IsMuted}")]
public readonly record struct AudioVolume(string DeviceId, float Level, bool IsMuted)
{
    /// <summary>The factor between a level and a percentage.</summary>
    private const float PercentFactor = 100F;

    /// <summary>Gets the level as the percentage that Windows shows.</summary>
    public int Percent => (int)Math.Round(Level * PercentFactor, MidpointRounding.AwayFromZero);
}
