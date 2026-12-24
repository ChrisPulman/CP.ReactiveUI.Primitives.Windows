// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using Windows.Win32.Foundation;

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Processes;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Processes;
#endif

/// <summary>
/// The native SHELLEXECUTEINFOW structure. The Windows header packs it to one byte on x86 processors, but all fields have four bytes
/// there, so the natural layout is right on every processor: 60 bytes in a 32-bit process and 112 bytes in a 64-bit process.
/// </summary>
/// <param name="Size">The size of the structure in bytes (cbSize).</param>
/// <param name="Mask">The flags (fMask).</param>
/// <param name="Owner">The window that owns the dialogs (hwnd).</param>
/// <param name="Verb">The action (lpVerb).</param>
/// <param name="File">The target (lpFile).</param>
/// <param name="Parameters">The arguments (lpParameters).</param>
/// <param name="Directory">The working folder (lpDirectory).</param>
/// <param name="Show">The state of the window (nShow).</param>
/// <param name="Instance">Receives an old form of the result (hInstApp).</param>
/// <param name="IdentifierList">The target as an identifier list (lpIDList), which this library does not use.</param>
/// <param name="ClassName">The name of a file type (lpClass), which this library does not use.</param>
/// <param name="ClassKey">The registry key of a file type (hkeyClass), which this library does not use.</param>
/// <param name="HotKey">A hot key for the application (dwHotKey), which this library does not use.</param>
/// <param name="IconOrMonitor">An icon or a display (hIcon or hMonitor), which this library does not use.</param>
/// <param name="Process">Receives the handle of the process (hProcess), or zero when Windows returns none.</param>
[StructLayout(LayoutKind.Sequential)]
internal readonly record struct ShellExecuteInfo(
    uint Size,
    uint Mask,
    HWND Owner,
    PCWSTR Verb,
    PCWSTR File,
    PCWSTR Parameters,
    PCWSTR Directory,
    int Show,
    HANDLE Instance,
    HANDLE IdentifierList,
    PCWSTR ClassName,
    HANDLE ClassKey,
    uint HotKey,
    HANDLE IconOrMonitor,
    HANDLE Process);
