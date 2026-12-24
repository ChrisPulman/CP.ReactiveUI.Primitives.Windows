// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using Windows.Win32;
using Windows.Win32.Foundation;

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files;
#endif

/// <summary>Calls the functions of Windows for the Recycle Bin.</summary>
internal sealed partial class WindowsRecycleBinApi : IRecycleBinApi
{
    /// <inheritdoc />
    public bool IsInteractive => Environment.UserInteractive;

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int Query(string? rootPath, byte[] record) => NativeMethods.SHQueryRecycleBin(rootPath, ref record[0]);

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int Empty(IntPtr ownerHandle, string? rootPath, uint flags) => PInvoke.SHEmptyRecycleBin((HWND)ownerHandle, rootPath, flags).Value;

#if NETFRAMEWORK
    /// <summary>The function whose structure depends on the processor, so that CsWin32 cannot generate it for all of them.</summary>
    private static class NativeMethods
    {
        /// <summary>Reads the content of the Recycle Bin.</summary>
        /// <param name="rootPath">The root of a drive, or null for all drives.</param>
        /// <param name="record">The first byte of the structure.</param>
        /// <returns>The native result.</returns>
        [DllImport("shell32.dll", EntryPoint = "SHQueryRecycleBinW", CharSet = CharSet.Unicode)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static extern int SHQueryRecycleBin(string? rootPath, ref byte record);
    }
#else
    /// <summary>The function whose structure depends on the processor, so that CsWin32 cannot generate it for all of them.</summary>
    private static partial class NativeMethods
    {
        /// <summary>Reads the content of the Recycle Bin.</summary>
        /// <param name="rootPath">The root of a drive, or null for all drives.</param>
        /// <param name="record">The first byte of the structure.</param>
        /// <returns>The native result.</returns>
        [LibraryImport("shell32.dll", EntryPoint = "SHQueryRecycleBinW", StringMarshalling = StringMarshalling.Utf16)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static partial int SHQueryRecycleBin(string? rootPath, ref byte record);
    }
#endif
}
