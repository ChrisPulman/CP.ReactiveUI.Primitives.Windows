// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Pointers;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Input.Pointers;
#endif

/// <summary>The kind of device that a pointer belongs to.</summary>
public enum PointerDeviceKind
{
    /// <summary>Windows did not report the device.</summary>
    Unknown = 0,

    /// <summary>A finger on a touch screen.</summary>
    Touch = 2,

    /// <summary>A pen.</summary>
    Pen = 3,

    /// <summary>A mouse, when the application turned on pointer messages for the mouse.</summary>
    Mouse = 4,

    /// <summary>A precision touchpad.</summary>
    Touchpad = 5,
}
