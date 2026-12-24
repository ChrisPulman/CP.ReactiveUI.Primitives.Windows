// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Media;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Media;
#endif

/// <summary>Rejects arguments that Windows does not accept.</summary>
internal static class AudioArguments
{
    /// <summary>Checks a direction.</summary>
    /// <param name="kind">The direction.</param>
    /// <returns>The checked direction.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="kind"/> is not defined.</exception>
    internal static AudioDeviceKind CheckKind(AudioDeviceKind kind) =>
        kind is AudioDeviceKind.Output or AudioDeviceKind.Input ? kind : throw new ArgumentOutOfRangeException(nameof(kind), kind, "The audio direction is not defined.");

    /// <summary>Checks a role.</summary>
    /// <param name="role">The role.</param>
    /// <returns>The checked role.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="role"/> is not defined.</exception>
    internal static AudioRole CheckRole(AudioRole role) =>
        role is >= AudioRole.Console and <= AudioRole.Communications ? role : throw new ArgumentOutOfRangeException(nameof(role), role, "The audio role is not defined.");

    /// <summary>Checks a volume level.</summary>
    /// <param name="level">The level.</param>
    /// <returns>The checked level.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="level"/> is not a number from 0 to 1.</exception>
    internal static float CheckLevel(float level) =>
        level is >= 0F and <= 1F ? level : throw new ArgumentOutOfRangeException(nameof(level), level, "The level must be from 0 to 1.");

    /// <summary>Checks device states.</summary>
    /// <param name="states">The states.</param>
    /// <returns>The checked states.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="states"/> contains no state or an unknown one.</exception>
    internal static AudioDeviceStates CheckStates(AudioDeviceStates states) =>
        states is > AudioDeviceStates.None and <= AudioDeviceStates.All
            ? states
            : throw new ArgumentOutOfRangeException(nameof(states), states, "At least one defined state is required.");
}
