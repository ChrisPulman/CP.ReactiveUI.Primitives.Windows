// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Media;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Media;
#endif

#if NET
/// <summary>Receives the volume notifications of an audio device (IAudioEndpointVolumeCallback). The method returns immediately.</summary>
[GeneratedComInterface]
[Guid(InterfaceId)]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal partial interface IAudioVolumeNotifications
#else
/// <summary>Receives the volume notifications of an audio device (IAudioEndpointVolumeCallback). The method returns immediately.</summary>
[ComImport]
[Guid(InterfaceId)]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface IAudioVolumeNotifications
#endif
{
    /// <summary>The interface identifier.</summary>
    internal const string InterfaceId = "657804FA-D6AD-4496-8A60-352752AF4F89";

    /// <summary>Reports a new volume or mute state.</summary>
    /// <param name="data">The AUDIO_VOLUME_NOTIFICATION_DATA structure, which is only valid during the call.</param>
    /// <returns>The native status.</returns>
    [PreserveSig]
    int OnNotify(IntPtr data);
}
