// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Enums;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Input.Enums;
#endif
/// <summary>Defines which mouse buttons to use.</summary>
[Flags]
public enum MouseButtons
{
    /// <summary>No button.</summary>
    None = 0,
    /// <summary>Left mouse button.</summary>
    Left = 1 << 20,
    /// <summary>Right mouse button.</summary>
    Right = 1 << 21,
    /// <summary>Middle mouse button.</summary>
    Middle = 1 << 22,
    /// <summary>Extra button 1.</summary>
    XButton1 = 1 << 23,
    /// <summary>Extra button 2.</summary>
    XButton2 = 1 << 24,
}
