// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Windows;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Windows;
#endif

/// <summary>Decides where a restored window can be, without calling Windows.</summary>
internal static class VisiblePlacement
{
    /// <summary>The height in pixels of the upper part of a window that the user can drag.</summary>
    private const int CaptionHeight = 32;

    /// <summary>The height in pixels of that part that must be visible.</summary>
    private const int MinimumVisibleHeight = 16;

    /// <summary>The width in pixels of that part that must be visible.</summary>
    private const int MinimumVisibleWidth = 100;

    /// <summary>Determines whether a placement has no content. Reading the placement of a closed window gives such a value.</summary>
    /// <param name="placement">The placement.</param>
    /// <returns><see langword="true" /> when the placement has no position and would hide the window.</returns>
    internal static bool IsEmpty(WindowPlacement placement) => placement.ShowCmd == ShowWindowCommands.Hide && placement.NormalPosition.IsEmpty;

    /// <summary>
    /// Prepares a saved placement. The minimized state is replaced, because an app that starts minimized looks as if it did not start. The position of
    /// a maximized window is corrected here, because the window gets it only when the user restores the window later.
    /// </summary>
    /// <param name="placement">The saved placement.</param>
    /// <param name="displays">The displays.</param>
    /// <returns>The placement to apply.</returns>
    internal static WindowPlacement Open(WindowPlacement placement, IReadOnlyList<DisplayInfo> displays)
    {
        if (placement.ShowCmd is ShowWindowCommands.ShowMinimized or ShowWindowCommands.Minimize or ShowWindowCommands.ShowMinNoActivation or ShowWindowCommands.ForceMinimize)
        {
            placement.ShowCmd = (placement.Flags & WindowPlacementFlags.RestoreToMaximized) != 0 ? ShowWindowCommands.Maximize : ShowWindowCommands.Normal;
        }

        if (placement.ShowCmd == ShowWindowCommands.Maximize)
        {
            placement.NormalPosition = FindReachableBounds(placement.NormalPosition, ToWorkspace(displays)) ?? placement.NormalPosition;
        }

        placement.Flags = WindowPlacementFlags.None;
        return placement;
    }

    /// <summary>Finds bounds in which the user can reach the title bar.</summary>
    /// <param name="bounds">The current bounds in the coordinates of the working areas.</param>
    /// <param name="displays">The displays.</param>
    /// <returns>The new bounds, or <see langword="null" /> when the current ones can stay.</returns>
    internal static NativeRect? FindReachableBounds(NativeRect bounds, IReadOnlyList<DisplayInfo> displays)
    {
        NativeRect caption = new(bounds.Left, bounds.Top, bounds.Width, Math.Min(bounds.Height, CaptionHeight));
        NativeRect? target = null;
        var largestArea = 0L;
        foreach (var display in displays)
        {
            var workingArea = display.WorkingArea;
            var (width, height) = GetOverlap(caption, workingArea);
            if (width >= Math.Min(bounds.Width, MinimumVisibleWidth) && height >= Math.Min(bounds.Height, MinimumVisibleHeight))
            {
                return null;
            }

            var (overlapWidth, overlapHeight) = GetOverlap(bounds, workingArea);
            var area = (long)overlapWidth * overlapHeight;
            if (area <= largestArea && (target is not null || !display.IsPrimary))
            {
                continue;
            }

            target = workingArea;
            largestArea = area;
        }

        return target is { } place ? MoveInside(bounds, place) : null;
    }

    /// <summary>
    /// Converts working areas to the workspace coordinates of a placement, which begin at the edge of each display. They differ from screen coordinates
    /// when a taskbar is at the top or on the left side of the display.
    /// </summary>
    /// <param name="displays">The displays.</param>
    /// <returns>The displays with working areas in workspace coordinates.</returns>
    private static List<DisplayInfo> ToWorkspace(IReadOnlyList<DisplayInfo> displays)
    {
        List<DisplayInfo> workspaces = [with(capacity: displays.Count)];
        foreach (var display in displays)
        {
            workspaces.Add(new() { WorkingArea = new(display.Bounds.Location, display.WorkingArea.Size), IsPrimary = display.IsPrimary });
        }

        return workspaces;
    }

    /// <summary>Gets the size of the area that two rectangles share.</summary>
    /// <param name="first">The first rectangle.</param>
    /// <param name="second">The second rectangle.</param>
    /// <returns>The width and height, which are zero when the rectangles do not overlap.</returns>
    private static (int Width, int Height) GetOverlap(NativeRect first, NativeRect second)
    {
        var width = Math.Min(first.Right, second.Right) - Math.Max(first.Left, second.Left);
        var height = Math.Min(first.Bottom, second.Bottom) - Math.Max(first.Top, second.Top);
        return width > 0 && height > 0 ? (width, height) : (0, 0);
    }

    /// <summary>Moves a rectangle into another one and makes it smaller when it does not fit.</summary>
    /// <param name="bounds">The rectangle to move.</param>
    /// <param name="place">The rectangle that must contain it.</param>
    /// <returns>The moved rectangle.</returns>
    private static NativeRect MoveInside(NativeRect bounds, NativeRect place)
    {
        var width = Math.Min(bounds.Width, place.Width);
        var height = Math.Min(bounds.Height, place.Height);
        return new(
            Math.Max(place.Left, Math.Min(bounds.Left, place.Right - width)),
            Math.Max(place.Top, Math.Min(bounds.Top, place.Bottom - height)),
            width,
            height);
    }
}
