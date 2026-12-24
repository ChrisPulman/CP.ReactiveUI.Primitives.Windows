// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using Windows.Win32.UI.Shell;

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Taskbar;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Taskbar;
#endif

/// <summary>Calls the taskbar functions of Windows for the button of one window. Each method tells whether Windows accepted the call.</summary>
internal interface ITaskbarListApi
{
    /// <summary>Lets the window receive a message from Explorer, also when this process is elevated and Explorer is not.</summary>
    /// <param name="windowHandle">The window.</param>
    /// <param name="message">The message number.</param>
    /// <returns><see langword="true"/> when Windows changed the filter of the window.</returns>
    bool AllowMessage(IntPtr windowHandle, uint message);

    /// <summary>Shows progress.</summary>
    /// <param name="windowHandle">The window.</param>
    /// <param name="state">The state.</param>
    /// <param name="completed">The completed part.</param>
    /// <param name="total">The value of <paramref name="completed"/> for work that is complete.</param>
    /// <returns><see langword="true"/> when Windows accepted the call.</returns>
    bool SetProgress(IntPtr windowHandle, TaskbarProgressState state, ulong completed, ulong total);

    /// <summary>Shows or removes the small icon.</summary>
    /// <param name="windowHandle">The window.</param>
    /// <param name="iconHandle">The icon, or zero to remove it.</param>
    /// <param name="description">The text for screen readers.</param>
    /// <returns><see langword="true"/> when Windows accepted the call.</returns>
    bool SetOverlayIcon(IntPtr windowHandle, IntPtr iconHandle, string description);

    /// <summary>Adds the buttons of the thumbnail toolbar. Windows accepts this once for each taskbar button.</summary>
    /// <param name="windowHandle">The window.</param>
    /// <param name="buttons">The buttons.</param>
    /// <returns><see langword="true"/> when Windows accepted the call.</returns>
    bool AddThumbnailButtons(IntPtr windowHandle, THUMBBUTTON[] buttons);

    /// <summary>Changes the buttons of the thumbnail toolbar.</summary>
    /// <param name="windowHandle">The window.</param>
    /// <param name="buttons">The buttons.</param>
    /// <returns><see langword="true"/> when Windows accepted the call.</returns>
    bool UpdateThumbnailButtons(IntPtr windowHandle, THUMBBUTTON[] buttons);

    /// <summary>Sets the tooltip of the thumbnail.</summary>
    /// <param name="windowHandle">The window.</param>
    /// <param name="toolTip">The text, or null for the title of the window.</param>
    /// <returns><see langword="true"/> when Windows accepted the call.</returns>
    bool SetThumbnailToolTip(IntPtr windowHandle, string? toolTip);

    /// <summary>Limits the thumbnail to a part of the window.</summary>
    /// <param name="windowHandle">The window.</param>
    /// <param name="clip">The part in client coordinates, or null for the whole window.</param>
    /// <returns><see langword="true"/> when Windows accepted the call.</returns>
    bool SetThumbnailClip(IntPtr windowHandle, NativeRect? clip);
}
