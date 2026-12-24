// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Pointers;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Input.Pointers;
#endif

/// <summary>What a pointer did.</summary>
public enum PointerAction
{
    /// <summary>The pointer moved, or its pressure, tilt or buttons changed.</summary>
    Update = 0,

    /// <summary>The pointer touched the screen.</summary>
    Down = 1,

    /// <summary>The pointer left the screen surface.</summary>
    Up = 2,

    /// <summary>The pointer came into range of the window.</summary>
    Enter = 3,

    /// <summary>The pointer left the range of the window.</summary>
    Leave = 4,

    /// <summary>Another window took the pointer. Usually no other value for this pointer follows.</summary>
    CaptureLost = 5,
}
