// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Windows.Enums;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Windows.Enums;
#endif
/// <summary>These flags define which values are retrieved and if they are cached or not.</summary>
[Flags]
public enum InteropWindowRetrieveSettings
{
    /// <summary>No values are retrieved.</summary>
    None = 0,
    /// <summary>Forces an update of the specified flags.</summary>
    ForceUpdate = 1 << 0,
    /// <summary>Retrieve the WindowInfo.</summary>
    Info = 1 << 1,
    /// <summary>Retrieve the caption. For a window of this process, this waits for the thread of the window, as <c>GetCaption</c> does.</summary>
    Caption = 1 << 2,
    /// <summary>Retrieve the class name.</summary>
    Classname = 1 << 3,
    /// <summary>Retrieve the matching process id.</summary>
    ProcessId = 1 << 4,
    /// <summary>Retrieve the parent.</summary>
    Parent = 1 << 5,
    /// <summary>Retrieve the placement.</summary>
    Placement = 1 << 6,
    /// <summary>Retrieve the is visible.</summary>
    Visible = 1 << 7,
    /// <summary>Retrieve the zoom state (maximized).</summary>
    Maximized = 1 << 8,
    /// <summary>Retrieve the icon state (minimized).</summary>
    Minimized = 1 << 9,
    /// <summary>Retrieve the text.</summary>
    Text = 1 << 10,
    /// <summary>Retrieve the scroll info.</summary>
    ScrollInfo = 1 << 11,
    /// <summary>Retrieve the children.</summary>
    Children = 1 << 12,
    /// <summary>Retrieve the children by z-order.</summary>
    ZOrderedChildren = 1 << 13,
    /// <summary>Specify if values are auto corrected, e.g. the WindowInfo bounds are cropped to the parent.</summary>
    AutoCorrectValues = 1 << 14,
    /// <summary>Cache all, except children, don't force reloading.</summary>
    CacheAll = Info | Caption | Classname | ProcessId | Parent | Placement | Visible | Maximized | Minimized | Text | ScrollInfo,
    /// <summary>Cache all, except children, don't force reloading, auto correct certain values.</summary>
    CacheAllAutoCorrect = CacheAll | AutoCorrectValues,
    /// <summary>Cache all, with children, don't force reloading.</summary>
    CacheAllWithChildren = CacheAll | Children,
    /// <summary>Cache all, don't force reloading.</summary>
    CacheAllChildZorder = CacheAll | ZOrderedChildren,
}
