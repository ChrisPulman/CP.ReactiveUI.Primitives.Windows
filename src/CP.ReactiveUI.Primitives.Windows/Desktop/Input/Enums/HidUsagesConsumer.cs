// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Enums;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Input.Enums;
#endif
/// <summary>The different consumer HID usages See <a href="http://www.usb.org/developers/hidpage/Hut1_12v2.pdf">here</a></summary>
public enum HidUsagesConsumer
{
    /// <summary>No HID usage.</summary>
    None = 0,
    /// <summary>Consumer Control.</summary>
    ConsumerControl = 1,
}
