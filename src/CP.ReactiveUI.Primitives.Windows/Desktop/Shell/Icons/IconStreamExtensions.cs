// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Buffers.Binary;

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Icons;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Icons;
#endif
/// <summary>Extension methods for icon streams.</summary>
public static class IconStreamExtensions
{
    /// <summary>The byte offset of an icon directory entry's image offset field.</summary>
    private const int IconDirectoryEntryOffset = 12;

    /// <summary>The icon directory header size, in bytes.</summary>
    private const int IconDirectoryHeaderSize = 6;

    /// <summary>The byte offset of an icon directory entry's image size field.</summary>
    private const int IconDirectoryImageSizeOffset = 8;

    /// <summary>The icon directory entry size, in bytes.</summary>
    private const int IconDirectorySize = 16;

    /// <summary>The byte offset of the icon count field.</summary>
    private const int IconCountOffset = 4;

    /// <summary>Provides extension members for the target instance.</summary>
    /// <param name="iconStream">The extended instance.</param>
    extension(Stream iconStream)
    {
        /// <summary>Extracts a Vista PNG icon from an icon stream.</summary>
        /// <returns>A 32-bit bitmap that is independent of the stream, or null when no Vista icon is found or the icon data is incomplete.</returns>
        public Bitmap ExtractVistaIcon()
        {
            try
            {
                var image = iconStream.FindVistaImage();
                if (image.Count == 0)
                {
                    return null;
                }

                using MemoryStream imageStream = new(image.Array, image.Offset, image.Count, writable: false);
                using Bitmap decodedBitmap = new(imageStream);
                return IndependentBitmap.Copy(decodedBitmap);
            }
            catch (IOException)
            {
                return null;
            }
            catch (ArgumentException)
            {
                return null;
            }
        }

        /// <summary>Reads the stream to its end and finds the encoded image of the first 256 by 256 pixel icon entry.</summary>
        /// <returns>The encoded image, or an empty segment when there is no such entry or the icon data is incomplete.</returns>
        internal ArraySegment<byte> FindVistaImage()
        {
            using MemoryStream iconBuffer = new();
            iconStream.CopyTo(iconBuffer);
            var iconBytes = iconBuffer.ToArray();
            ReadOnlySpan<byte> iconData = iconBytes;
            if (iconData.Length < IconDirectoryHeaderSize)
            {
                return default;
            }

            var count = BinaryPrimitives.ReadUInt16LittleEndian(iconData.Slice(IconCountOffset));
            for (var index = 0; index < count; index++)
            {
                var entryOffset = IconDirectoryHeaderSize + (IconDirectorySize * index);
                if (iconData.Length - entryOffset < IconDirectorySize)
                {
                    return default;
                }

                var entry = iconData.Slice(entryOffset, IconDirectorySize);
                if (entry[0] != 0 || entry[1] != 0)
                {
                    continue;
                }

                var imageSize = BinaryPrimitives.ReadUInt32LittleEndian(entry.Slice(IconDirectoryImageSizeOffset));
                var imageOffset = BinaryPrimitives.ReadUInt32LittleEndian(entry.Slice(IconDirectoryEntryOffset));
                return (ulong)imageOffset + imageSize <= (ulong)iconData.Length
                    ? new(iconBytes, (int)imageOffset, (int)imageSize)
                    : default;
            }

            return default;
        }
    }
}
