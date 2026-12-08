// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace CP.ReactiveUI.Primitives.Windows.Native.UserInterface.Enums;

/// <summary>Identifies the scroll bar affected by scroll bar APIs.</summary>
public enum ScrollBarTypes
{
    /// <summary>The horizontal scroll bar of the specified window.</summary>
    Horizontal = 0,

    /// <summary>The vertical scroll bar of the specified window.</summary>
    Vertical = 1,

    /// <summary>A scroll bar control.</summary>
    Control = 2,

    /// <summary>The horizontal and vertical scroll bars of the specified window.</summary>
    Both = 3,
}
