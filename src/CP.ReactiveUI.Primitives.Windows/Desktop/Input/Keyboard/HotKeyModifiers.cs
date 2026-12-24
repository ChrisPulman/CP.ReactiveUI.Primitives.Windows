// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Keyboard;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Input.Keyboard;
#endif

/// <summary>The modifier keys of a <see cref="HotKey"/>. The values are those of the Windows function RegisterHotKey.</summary>
[Flags]
public enum HotKeyModifiers
{
    /// <summary>No modifier key.</summary>
    None = 0,

    /// <summary>Either Alt key.</summary>
    Alt = 1 << 0,

    /// <summary>Either Ctrl key.</summary>
    Control = 1 << 1,

    /// <summary>Either Shift key.</summary>
    Shift = 1 << 2,

    /// <summary>Either Windows key. Microsoft reserves the combinations with this key for Windows.</summary>
    Windows = 1 << 3,
}
