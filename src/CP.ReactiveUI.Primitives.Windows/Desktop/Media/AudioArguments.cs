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

    /// <summary>Checks device states.</summary>
    /// <param name="states">The states.</param>
    /// <returns>The checked states.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="states"/> contains no state or an unknown one.</exception>
    internal static AudioDeviceStates CheckStates(AudioDeviceStates states) =>
        states is > AudioDeviceStates.None and <= AudioDeviceStates.All
            ? states
            : throw new ArgumentOutOfRangeException(nameof(states), states, "At least one defined state is required.");
}
