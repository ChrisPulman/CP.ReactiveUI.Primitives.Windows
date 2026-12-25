// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using Windows.Win32.Foundation;
using Windows.Win32.Graphics.Gdi;
using Windows.Win32.UI.Shell;

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Icons;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Icons;
#endif

/// <summary>Reads the image of a shell item. Call it in a single-threaded apartment.</summary>
internal static unsafe class ShellThumbnailReader
{
    /// <summary>Reads the image of a file or folder.</summary>
    /// <param name="path">The path.</param>
    /// <param name="size">The longest side in pixels.</param>
    /// <param name="options">The options.</param>
    /// <returns>The pixels.</returns>
    /// <exception cref="Win32Exception">The file does not exist, or Windows has no image.</exception>
    internal static ThumbnailPixels Read(string path, int size, SIIGBF options)
    {
        var item = ShellItems.Create(path);
        try
        {
            NativeError.ThrowIfFailed(item->QueryInterface<IShellItemImageFactory>(out var factory));
            try
            {
                HBITMAP bitmap;
                NativeError.ThrowIfFailed(factory->GetImage(new(size, size), options, &bitmap));
                using var handle = new SafeHBitmapHandle(bitmap, true);
                return ThumbnailPixels.FromBitmap(handle);
            }
            finally
            {
                _ = factory->Release();
            }
        }
        finally
        {
            _ = item->Release();
        }
    }
}
