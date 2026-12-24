// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Enums;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Input.Enums;
#endif
/// <summary>
///     The mouse state. This member can be any reasonable combination of the following.
///     See <a href="https://msdn.microsoft.com/en-us/library/windows/desktop/ms645578.aspx">RAWMOUSE structure</a>
/// </summary>
[Flags]
public enum MouseStates
{
    /// <summary>No mouse state flags are set.</summary>
    None = 0,
    /// <summary>Mouse movement data is based on absolute position.</summary>
    MoveAbsolute = 1 << 0,
    /// <summary>Mouse coordinates are mapped to the virtual desktop (for a multiple monitor system).</summary>
    VirtualDesktop = 1 << 1,
    /// <summary>The mouse attributes changed. The application has to query them again.</summary>
    AttributesChanged = 1 << 2,
    /// <summary>This mouse movement event was not coalesced. Mouse movement events can be coalesced by default.</summary>
    NoCoalesce = 1 << 3,
}
