// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files;
#endif

/// <summary>
/// Finds the folders that are links to other folders. The folders of OneDrive have the same attribute as a link, although their files are in
/// them, so only the tag that Windows stores with the folder gives the answer.
/// </summary>
#if NETFRAMEWORK
internal static class FolderLink
#else
internal static partial class FolderLink
#endif
{
    /// <summary>The size of the native structure <c>WIN32_FIND_DATAW</c>, which is the same for all processors.</summary>
    internal const int FindDataSize = 592;

    /// <summary>The position of <c>dwReserved0</c> in the structure. For a folder with the attribute it contains the tag.</summary>
    internal const int TagOffset = 36;

    /// <summary>The bit of a tag that stands for another file or folder, as the native macro <c>IsReparseTagNameSurrogate</c> tests it.</summary>
    private const uint NameSurrogate = 0x2000_0000;

    /// <summary>The start of a path that Windows takes as it is, without a limit of its length.</summary>
    private const string LongPathPrefix = @"\\?\";

    /// <summary>The start of a path on another computer, and of a path that has the prefix already.</summary>
    private const string NetworkPrefix = @"\\";

    /// <summary>The handle after a failure: <c>INVALID_HANDLE_VALUE</c>.</summary>
    private static readonly IntPtr InvalidHandle = new(-1);

    /// <summary>Decides whether a folder is a link to another folder.</summary>
    /// <param name="attributes">The attributes. When they are unknown, use the one for a link.</param>
    /// <param name="path">The full path of the folder.</param>
    /// <returns><see langword="true"/> for a link, and for a folder that Windows does not find.</returns>
    internal static bool IsLink(FileAttributes attributes, string path)
    {
        if ((attributes & FileAttributes.ReparsePoint) == 0)
        {
            return false;
        }

        var data = new byte[FindDataSize];
        var search = NativeMethods.FindFirstFile(path.StartsWith(NetworkPrefix, StringComparison.Ordinal) ? path : LongPathPrefix + path, ref data[0]);
        if (search == InvalidHandle)
        {
            return true;
        }

        _ = NativeMethods.FindClose(search);
        return DescribesLink(data);
    }

    /// <summary>Decides whether the native structure describes a link.</summary>
    /// <param name="data">The native structure.</param>
    /// <returns><see langword="true"/> for a link. A tag without the attribute has no meaning.</returns>
    internal static bool DescribesLink(byte[] data) =>
        (BitConverter.ToUInt32(data, 0) & (uint)FileAttributes.ReparsePoint) != 0 && (BitConverter.ToUInt32(data, TagOffset) & NameSurrogate) != 0;

    /// <summary>The functions of Windows.</summary>
#if NETFRAMEWORK
    private static class NativeMethods
#else
    private static partial class NativeMethods
#endif
    {
        /// <summary>Reads the attributes and the tag of a file or folder. It does not follow a link.</summary>
        /// <param name="path">The path.</param>
        /// <param name="data">The first byte of the structure.</param>
        /// <returns>A handle, which the caller closes, or -1 after a failure.</returns>
#if NETFRAMEWORK
        [DllImport("kernel32.dll", EntryPoint = "FindFirstFileW", CharSet = CharSet.Unicode)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static extern IntPtr FindFirstFile(string path, ref byte data);
#else
        [LibraryImport("kernel32.dll", EntryPoint = "FindFirstFileW", StringMarshalling = StringMarshalling.Utf16)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static partial IntPtr FindFirstFile(string path, ref byte data);
#endif

        /// <summary>Closes the handle of a search.</summary>
        /// <param name="search">The handle.</param>
        /// <returns>The native boolean.</returns>
#if NETFRAMEWORK
        [DllImport("kernel32.dll")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static extern int FindClose(IntPtr search);
#else
        [LibraryImport("kernel32.dll")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        internal static partial int FindClose(IntPtr search);
#endif
    }
}
