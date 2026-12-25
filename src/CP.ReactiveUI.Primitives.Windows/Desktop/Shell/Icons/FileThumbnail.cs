// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using System.Windows.Media.Imaging;
using Windows.Win32.UI.Shell;

#if REACTIVE_SHIM
using CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Processes;

namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Icons;
#else
using CP.ReactiveUI.Primitives.Windows.Desktop.Processes;

namespace CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Icons;
#endif

/// <summary>Gets the preview images and icons that Explorer shows for files and folders.</summary>
/// <remarks>
/// <para>
/// Reading a preview can take seconds, because Windows opens the file and creates the image. So call the methods on a background thread, for
/// example with <see cref="Task.Run{TResult}(Func{TResult})"/>. They work on every thread.
/// </para>
/// <para>
/// An image keeps its proportions and is never enlarged, so it can be smaller than the requested size. Its color channels are already
/// multiplied by the transparency.
/// </para>
/// </remarks>
/// <example><c>using Bitmap preview = FileThumbnail.GetBitmap(@"C:\Photos\Beach.jpg", 256);</c></example>
public static class FileThumbnail
{
    /// <summary>The largest size.</summary>
    private const int MaximumSize = 2048;

    /// <summary>Gets the preview of a file or folder, or its icon when there is no preview, as a bitmap with transparency.</summary>
    /// <param name="path">The path of the file or folder.</param>
    /// <param name="size">The longest side in pixels, from 1 to 2048.</param>
    /// <returns>The bitmap, which the caller disposes.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="path"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="path"/> is empty, has only white space, or contains a null character.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="size"/> is less than 1 or more than 2048.</exception>
    /// <exception cref="Win32Exception">The file does not exist or cannot be read.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Bitmap GetBitmap(string path, int size) => GetBitmap(path, size, FileImageKind.ThumbnailOrIcon);

    /// <summary>Gets the selected image of a file or folder as a bitmap with transparency.</summary>
    /// <param name="path">The path of the file or folder.</param>
    /// <param name="size">The longest side in pixels, from 1 to 2048.</param>
    /// <param name="kind">The image.</param>
    /// <returns>The bitmap, which the caller disposes.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="path"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="path"/> is empty, has only white space, or contains a null character.</exception>
    /// <exception cref="ArgumentOutOfRangeException">
    /// <paramref name="size"/> is less than 1 or more than 2048, or <paramref name="kind"/> is no defined value.
    /// </exception>
    /// <exception cref="Win32Exception">
    /// The file does not exist or cannot be read, or there is no preview and <paramref name="kind"/> is <see cref="FileImageKind.Thumbnail"/>.
    /// </exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Bitmap GetBitmap(string path, int size, FileImageKind kind) => Read(path, size, kind).ToBitmap();

    /// <summary>Gets the preview of a file or folder, or its icon when there is no preview, as a WPF image with transparency.</summary>
    /// <param name="path">The path of the file or folder.</param>
    /// <param name="size">The longest side in pixels, from 1 to 2048.</param>
    /// <returns>The image, which is frozen, so every thread can use it.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="path"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="path"/> is empty, has only white space, or contains a null character.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="size"/> is less than 1 or more than 2048.</exception>
    /// <exception cref="Win32Exception">The file does not exist or cannot be read.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static BitmapSource GetBitmapSource(string path, int size) => GetBitmapSource(path, size, FileImageKind.ThumbnailOrIcon);

    /// <summary>Gets the selected image of a file or folder as a WPF image with transparency.</summary>
    /// <param name="path">The path of the file or folder.</param>
    /// <param name="size">The longest side in pixels, from 1 to 2048.</param>
    /// <param name="kind">The image.</param>
    /// <returns>The image, which is frozen, so every thread can use it.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="path"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="path"/> is empty, has only white space, or contains a null character.</exception>
    /// <exception cref="ArgumentOutOfRangeException">
    /// <paramref name="size"/> is less than 1 or more than 2048, or <paramref name="kind"/> is no defined value.
    /// </exception>
    /// <exception cref="Win32Exception">
    /// The file does not exist or cannot be read, or there is no preview and <paramref name="kind"/> is <see cref="FileImageKind.Thumbnail"/>.
    /// </exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static BitmapSource GetBitmapSource(string path, int size, FileImageKind kind) => Read(path, size, kind).ToBitmapSource();

    /// <summary>Checks the arguments and reads the image.</summary>
    /// <param name="path">The path of the file or folder.</param>
    /// <param name="size">The longest side in pixels.</param>
    /// <param name="kind">The image.</param>
    /// <returns>The pixels.</returns>
    /// <exception cref="ArgumentOutOfRangeException">The size or the kind is not valid.</exception>
    private static ThumbnailPixels Read(string path, int size, FileImageKind kind)
    {
        Throw.IfNullOrWhiteSpace(path, nameof(path));
        ShellPath.ThrowIfCut(path, nameof(path));
        if (size is < 1 or > MaximumSize)
        {
            throw new ArgumentOutOfRangeException(nameof(size), size, "The size is a number from 1 to 2048.");
        }

        var options = kind switch
        {
            FileImageKind.ThumbnailOrIcon => SIIGBF.SIIGBF_RESIZETOFIT,
            FileImageKind.Thumbnail => SIIGBF.SIIGBF_THUMBNAILONLY,
            FileImageKind.Icon => SIIGBF.SIIGBF_ICONONLY,
            _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "The value is no kind of image."),
        };
        return ComApartment.Run(ApartmentState.STA, () => ShellThumbnailReader.Read(path, size, options));
    }
}
