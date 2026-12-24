// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Media;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Media;
#endif

/// <summary>Signals volume notifications. The volume itself is read again on the delivery thread.</summary>
/// <param name="post">Stores a change; null means the volume changed.</param>
#if NET
[System.Runtime.InteropServices.Marshalling.GeneratedComClass]
internal sealed partial class AudioVolumeNotifications(Action<AudioDeviceChange?> post) : IAudioVolumeNotifications
#else
internal sealed class AudioVolumeNotifications(Action<AudioDeviceChange?> post) : IAudioVolumeNotifications
#endif
{
    /// <inheritdoc />
    public int OnNotify(IntPtr data)
    {
        post(null);
        return 0;
    }
}
