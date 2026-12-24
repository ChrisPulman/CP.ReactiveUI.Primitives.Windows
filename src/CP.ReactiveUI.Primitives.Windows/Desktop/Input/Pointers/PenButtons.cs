// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Pointers;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Input.Pointers;
#endif

/// <summary>The buttons of a pen.</summary>
[Flags]
public enum PenButtons
{
    /// <summary>No button is pressed.</summary>
    None = 0,

    /// <summary>The button on the side of the pen is pressed.</summary>
    Barrel = 1 << 0,

    /// <summary>The pen is held upside down.</summary>
    Inverted = 1 << 1,

    /// <summary>The eraser is pressed.</summary>
    Eraser = 1 << 2,
}
