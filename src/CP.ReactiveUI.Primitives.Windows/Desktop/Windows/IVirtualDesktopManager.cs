// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Windows;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Windows;
#endif

/// <summary>COM contract of Windows 10 and later that relates windows to virtual desktops.</summary>
#if NET
[GeneratedComInterface]
[Guid("A5CD92FF-29BE-454C-8D04-D82879FB3F1B")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal partial interface IVirtualDesktopManager
#else
[ComImport]
[Guid("A5CD92FF-29BE-454C-8D04-D82879FB3F1B")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface IVirtualDesktopManager
#endif
{
    /// <summary>Determines whether a window is on the virtual desktop that the user sees.</summary>
    /// <param name="topLevelWindow">The window handle.</param>
    /// <param name="onCurrentDesktop">The result.</param>
    /// <returns>The native HRESULT.</returns>
    [PreserveSig]
    int IsWindowOnCurrentVirtualDesktop(IntPtr topLevelWindow, [MarshalAs(UnmanagedType.Bool)] out bool onCurrentDesktop);

    /// <summary>Gets the virtual desktop of a window.</summary>
    /// <param name="topLevelWindow">The window handle.</param>
    /// <param name="desktopId">The identifier of the virtual desktop.</param>
    /// <returns>The native HRESULT.</returns>
    [PreserveSig]
    int GetWindowDesktopId(IntPtr topLevelWindow, out Guid desktopId);

    /// <summary>Moves a window of this process to a virtual desktop.</summary>
    /// <param name="topLevelWindow">The window handle.</param>
    /// <param name="desktopId">The identifier of the virtual desktop.</param>
    /// <returns>The native HRESULT.</returns>
    [PreserveSig]
    int MoveWindowToDesktop(IntPtr topLevelWindow, ref Guid desktopId);
}
