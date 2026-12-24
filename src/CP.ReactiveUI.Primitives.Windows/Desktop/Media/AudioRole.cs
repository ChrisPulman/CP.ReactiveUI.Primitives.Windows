// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Media;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Media;
#endif

/// <summary>Defines the use for which Windows selects a default audio device.</summary>
public enum AudioRole
{
    /// <summary>Games, system sounds, and voice commands.</summary>
    Console = 0,

    /// <summary>Music, films, narration, and live music recording.</summary>
    Multimedia = 1,

    /// <summary>Voice communication with another person.</summary>
    Communications = 2,
}
