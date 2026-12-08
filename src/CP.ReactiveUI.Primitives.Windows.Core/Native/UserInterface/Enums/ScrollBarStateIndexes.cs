// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace CP.ReactiveUI.Primitives.Windows.Native.UserInterface.Enums;

/// <summary>Identifies the state entries inside a native scroll bar information structure.</summary>
public enum ScrollBarStateIndexes
{
    /// <summary>The scroll bar itself.</summary>
    Scrollbar = 0,

    /// <summary>The top or right arrow button.</summary>
    TopOrRightArrow = 1,

    /// <summary>The page up or page right region.</summary>
    PageUpOrRightRegion = 2,

    /// <summary>The scroll box (thumb).</summary>
    ScrollBox = 3,

    /// <summary>The page down or page left region.</summary>
    PageDownOrLeftRegion = 4,

    /// <summary>The bottom or left arrow button.</summary>
    ButtonOrLeftArrow = 5,
}
