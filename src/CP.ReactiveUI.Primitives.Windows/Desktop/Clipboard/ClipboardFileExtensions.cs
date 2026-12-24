// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers;

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Clipboard;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Clipboard;
#endif
/// <summary>These are extensions to work with the clipboard.</summary>
public static class ClipboardFileExtensions
{
    /// <summary>The number of trailing null characters in each file name.</summary>
    private const int TerminalCharacterCount = 1;

    /// <summary>The size of a UTF-16 character in bytes.</summary>
    private const int WideCharacterSize = 2;

    /// <summary>The DROPFILES header size in bytes.</summary>
    private const int DropFilesHeaderSize = 20;

    /// <summary>The fWide field offset in bytes.</summary>
    private const int WideFlagOffset = 16;

    /// <summary>Provides extension members for the target instance.</summary>
    /// <param name="clipboardAccessToken">The extended instance.</param>
    extension(IClipboardAccessToken clipboardAccessToken)
    {
        /// <summary>Get a list of file-names on the clipboard.</summary>
        /// <returns>IEnumerable of string.</returns>
        public IEnumerable<string> GetFileNames()
        {
            clipboardAccessToken.ThrowWhenNoAccess();
            using var readInfo = clipboardAccessToken.ReadInfo((uint)StandardClipboardFormats.Drop);
            var files = QueryFile(readInfo.GlobalHandle, uint.MaxValue, null, 0);
            if (files <= 0)
            {
                return [];
            }

            List<string> result = [with(capacity: files)];
            for (var i = 0U; i < files; i = checked(i + 1))
            {
                var fileName = GetFileName(readInfo.GlobalHandle, i);
                if (fileName.Length != 0)
                {
                    result.Add(fileName);
                }
            }

            return result;
        }

        /// <summary>Set a list of file-names on the clipboard in CF_HDROP (Drop) format.</summary>
        /// <param name="fileNames">IEnumerable of strings with the fully-qualified file names.</param>
        /// <exception cref="ArgumentNullException"><paramref name="fileNames" /> is <see langword="null" />.</exception>
        public void SetFileNames(IEnumerable<string> fileNames)
        {
            Throw.IfNull(fileNames);
            clipboardAccessToken.ThrowWhenNoAccess();
            List<string> files = new();
            var dataSize = DropFilesHeaderSize + WideCharacterSize;
            checked
            {
                foreach (var fileName in fileNames)
                {
                    files.Add(fileName);
                    dataSize += (fileName.Length + TerminalCharacterCount) * WideCharacterSize;
                }

                using var writeInfo =
                    clipboardAccessToken.WriteInfo((uint)StandardClipboardFormats.Drop, dataSize);
                Marshal.WriteInt32(writeInfo.MemoryPtr, 0, DropFilesHeaderSize);
                Marshal.WriteInt32(writeInfo.MemoryPtr, WideFlagOffset, 1);
                var offset = DropFilesHeaderSize;
                foreach (var file in files)
                {
                    var fileBytes = Encoding.Unicode.GetBytes($"{file}\u0000");
                    Marshal.Copy(fileBytes, 0, writeInfo.MemoryPtr + offset, fileBytes.Length);
                    offset += fileBytes.Length;
                }

                writeInfo.Commit();
            }
        }
    }

    /// <summary>Reads one dropped file name of any length.</summary>
    /// <param name="dropHandle">The HDROP handle.</param>
    /// <param name="fileIndex">The zero-based file index.</param>
    /// <returns>The file name, or an empty string when the index has no name.</returns>
    private static string GetFileName(IntPtr dropHandle, uint fileIndex)
    {
        var length = QueryFile(dropHandle, fileIndex, null, 0);
        if (length <= 0)
        {
            return string.Empty;
        }

        var capacity = checked(length + TerminalCharacterCount);
        var buffer = ArrayPool<char>.Shared.Rent(capacity);
        try
        {
            return new(buffer, 0, QueryFile(dropHandle, fileIndex, buffer, capacity));
        }
        finally
        {
            ArrayPool<char>.Shared.Return(buffer);
        }
    }

    /// <summary>Queries a dropped file name, or its length when no buffer is given.</summary>
    /// <param name="dropHandle">The HDROP handle.</param>
    /// <param name="fileIndex">The zero-based file index, or uint.MaxValue for the number of files.</param>
    /// <param name="buffer">The buffer that receives the file name, or <see langword="null" />.</param>
    /// <param name="capacity">The number of characters that may be written, including the terminating null character.</param>
    /// <returns>The number of files, the length of the file name, or the number of copied characters.</returns>
    private static unsafe int QueryFile(IntPtr dropHandle, uint fileIndex, char[] buffer, int capacity)
    {
        fixed (char* fileName = buffer)
        {
            return NativeMethods.DragQueryFile(dropHandle, fileIndex, fileName, capacity);
        }
    }
}
