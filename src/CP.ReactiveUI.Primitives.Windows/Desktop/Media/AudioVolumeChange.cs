// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Media;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Media;
#endif

/// <summary>Describes one volume command. Exactly one member is set.</summary>
/// <param name="Level">The new level.</param>
/// <param name="IsMuted">The new mute state.</param>
/// <param name="Step">One to step up, or minus one to step down.</param>
internal readonly record struct AudioVolumeChange(float? Level, bool? IsMuted, int Step)
{
    /// <summary>Gets the command that increases the volume by one step.</summary>
    internal static AudioVolumeChange StepUp { get; } = new(null, null, 1);

    /// <summary>Gets the command that decreases the volume by one step.</summary>
    internal static AudioVolumeChange StepDown { get; } = new(null, null, -1);

    /// <summary>Creates the command that sets the level.</summary>
    /// <param name="level">The new level.</param>
    /// <returns>The command.</returns>
    internal static AudioVolumeChange ToLevel(float level) => new(level, null, 0);

    /// <summary>Creates the command that sets the mute state.</summary>
    /// <param name="isMuted">The new mute state.</param>
    /// <returns>The command.</returns>
    internal static AudioVolumeChange ToMuted(bool isMuted) => new(null, isMuted, 0);
}
