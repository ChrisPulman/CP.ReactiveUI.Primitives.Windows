// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Media;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Media;
#endif

/// <summary>Defines the direction of an audio device.</summary>
public enum AudioDeviceKind
{
    /// <summary>The device plays sound, for example speakers or headphones.</summary>
    Output = 0,

    /// <summary>The device records sound, for example a microphone.</summary>
    Input = 1,
}
