// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

using Windows.Win32.UI.Input.Pointer;

namespace CP.ReactiveUI.Primitives.Windows.Native;

/// <summary>Provides access to the native information about touch and pen pointers.</summary>
/// <remarks>The calls work only while the thread of the window handles the pointer message. They exist since Windows 8.</remarks>
#if NETFRAMEWORK
internal static class PointerNative
#else
internal static partial class PointerNative
#endif
{
    /// <summary>Gets the information that all pointers have.</summary>
    /// <param name="pointerId">The pointer identifier.</param>
    /// <param name="information">The information.</param>
    /// <returns><see langword="true"/> when Windows has information for the current message.</returns>
    internal static unsafe bool TryGetInfo(uint pointerId, out POINTER_INFO information)
    {
        fixed (POINTER_INFO* buffer = &information)
        {
            return NativeMethods.GetPointerInfo(pointerId, buffer) != 0;
        }
    }

    /// <summary>Gets the information of a pen.</summary>
    /// <param name="pointerId">The pointer identifier.</param>
    /// <param name="information">The information.</param>
    /// <returns><see langword="true"/> when the pointer is a pen, and Windows has information for the current message.</returns>
    internal static unsafe bool TryGetPenInfo(uint pointerId, out POINTER_PEN_INFO information)
    {
        fixed (POINTER_PEN_INFO* buffer = &information)
        {
            return NativeMethods.GetPointerPenInfo(pointerId, buffer) != 0;
        }
    }

    /// <summary>Gets the information of a touch contact.</summary>
    /// <param name="pointerId">The pointer identifier.</param>
    /// <param name="information">The information.</param>
    /// <returns><see langword="true"/> when the pointer is a touch contact, and Windows has information for the current message.</returns>
    internal static unsafe bool TryGetTouchInfo(uint pointerId, out POINTER_TOUCH_INFO information)
    {
        fixed (POINTER_TOUCH_INFO* buffer = &information)
        {
            return NativeMethods.GetPointerTouchInfo(pointerId, buffer) != 0;
        }
    }

    /// <summary>Contains the pointer imports, which exist since Windows 8.</summary>
#if NETFRAMEWORK
    private static class NativeMethods
#else
    private static partial class NativeMethods
#endif
    {
        /// <summary>Gets the information that all pointers have.</summary>
        /// <param name="pointerId">The pointer identifier.</param>
        /// <param name="information">The POINTER_INFO buffer.</param>
        /// <returns>A value other than zero on success.</returns>
#if NETFRAMEWORK
        [DllImport("user32.dll", SetLastError = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static extern unsafe int GetPointerInfo(uint pointerId, void* information);
#else
        [LibraryImport("user32.dll", SetLastError = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static unsafe partial int GetPointerInfo(uint pointerId, void* information);
#endif

        /// <summary>Gets the information of a pen.</summary>
        /// <param name="pointerId">The pointer identifier.</param>
        /// <param name="information">The POINTER_PEN_INFO buffer.</param>
        /// <returns>A value other than zero on success.</returns>
#if NETFRAMEWORK
        [DllImport("user32.dll", SetLastError = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static extern unsafe int GetPointerPenInfo(uint pointerId, void* information);
#else
        [LibraryImport("user32.dll", SetLastError = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static unsafe partial int GetPointerPenInfo(uint pointerId, void* information);
#endif

        /// <summary>Gets the information of a touch contact.</summary>
        /// <param name="pointerId">The pointer identifier.</param>
        /// <param name="information">The POINTER_TOUCH_INFO buffer.</param>
        /// <returns>A value other than zero on success.</returns>
#if NETFRAMEWORK
        [DllImport("user32.dll", SetLastError = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static extern unsafe int GetPointerTouchInfo(uint pointerId, void* information);
#else
        [LibraryImport("user32.dll", SetLastError = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static unsafe partial int GetPointerTouchInfo(uint pointerId, void* information);
#endif
    }
}
