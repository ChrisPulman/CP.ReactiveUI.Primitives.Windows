// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Media;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Media;
#endif

/// <summary>Defines the physical form of an audio device.</summary>
public enum AudioFormFactor
{
    /// <summary>A device that is reached through a network, such as Remote Desktop audio.</summary>
    RemoteNetworkDevice = 0,

    /// <summary>Loudspeakers in any arrangement.</summary>
    Speakers = 1,

    /// <summary>A line-level connection.</summary>
    LineLevel = 2,

    /// <summary>Headphones without a microphone.</summary>
    Headphones = 3,

    /// <summary>A microphone.</summary>
    Microphone = 4,

    /// <summary>The earphone or microphone of a headset.</summary>
    Headset = 5,

    /// <summary>The earphone or microphone of a telephone handset.</summary>
    Handset = 6,

    /// <summary>A digital connection of unknown format.</summary>
    DigitalPassthrough = 7,

    /// <summary>A Sony/Philips digital interface.</summary>
    Spdif = 8,

    /// <summary>An audio connection of a display, such as HDMI or DisplayPort.</summary>
    DigitalDisplay = 9,

    /// <summary>Windows does not know the form.</summary>
    Unknown = 10,
}
