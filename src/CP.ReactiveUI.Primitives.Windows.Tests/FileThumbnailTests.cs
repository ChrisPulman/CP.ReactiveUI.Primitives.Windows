// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using System.Drawing.Imaging;
using Windows.Win32.UI.Shell;
using NativeShellItem = Windows.Win32.UI.Shell.IShellItem;
#if REACTIVE_TEST_SHIM
using CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell;
#else
using CP.ReactiveUI.Primitives.Windows.Desktop.Shell;
#endif

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies the previews and icons of files.</summary>
public sealed class FileThumbnailTests
{
    /// <summary>The length of a small image.</summary>
    private const int SmallSize = 32;

    /// <summary>The length of a large image.</summary>
    private const int LargeSize = 256;

    /// <summary>The number of bytes of a pixel.</summary>
    private const int BytesPerPixel = 4;

    /// <summary>The position of the alpha value in a pixel.</summary>
    private const int AlphaOffset = 3;

    /// <summary>The Windows error for a missing file.</summary>
    private const int FileNotFound = 2;

    /// <summary>The Windows error for a bitmap that cannot be read.</summary>
    private const int InvalidHandle = 6;

    /// <summary>The position of the native method that gets an image.</summary>
    private const int GetImageSlot = 3;

    /// <summary>The number of methods of the native item.</summary>
    private const int ItemSlots = 8;

    /// <summary>The path of a file that does not exist.</summary>
    private const string MissingFile = @"C:\CP.ReactiveUI.Primitives.Windows.missing.txt";

    /// <summary>The native result of a failure without a reason.</summary>
    private const int Failure = unchecked((int)0x80004005);

    /// <summary>Gets an image.</summary>
    /// <param name="self">The object.</param>
    /// <param name="size">The size, which has two numbers.</param>
    /// <param name="options">The options.</param>
    /// <param name="bitmap">Receives the bitmap.</param>
    /// <returns>The native result.</returns>
    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    private delegate int GetImageCall(IntPtr self, long size, int options, IntPtr bitmap);

    /// <summary>Verifies the icon of a file has the requested size at most and something to see, for both image types.</summary>
    /// <param name="size">The size.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(SmallSize)]
    [Arguments(LargeSize)]
    public async Task GetBitmap_Icon_HasRequestedSizeAsync(int size)
    {
        using var file = new TestFile(".txt");
        using var bitmap = FileThumbnail.GetBitmap(file.Path, size, FileImageKind.Icon);
        var image = FileThumbnail.GetBitmapSource(file.Path, size, FileImageKind.Icon);

        await Assert.That(Math.Max(bitmap.Width, bitmap.Height)).IsBetween(1, size);
        await Assert.That(bitmap.PixelFormat).IsEqualTo(PixelFormat.Format32bppPArgb);
        await Assert.That(HasVisiblePixel(bitmap)).IsTrue();
        await Assert.That((image.PixelWidth, image.PixelHeight)).IsEqualTo((bitmap.Width, bitmap.Height));
        await Assert.That(image.IsFrozen).IsTrue();
    }

    /// <summary>Verifies the preview of a picture fits into the requested size. A computer without previews returns the icon.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task GetBitmap_Picture_FitsIntoSizeAsync()
    {
        using var file = new TestFile(".png");
        using (var picture = new Bitmap(LargeSize, SmallSize))
        {
            picture.Save(file.Path, ImageFormat.Png);
        }

        using var bitmap = FileThumbnail.GetBitmap(file.Path, Hundred);
        var image = FileThumbnail.GetBitmapSource(file.Path, Hundred);

        await Assert.That(Math.Max(bitmap.Width, bitmap.Height)).IsBetween(1, Hundred);
        await Assert.That((image.PixelWidth, image.PixelHeight)).IsEqualTo((bitmap.Width, bitmap.Height));
    }

    /// <summary>Verifies a missing file is reported as a Windows error.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task GetBitmap_MissingFile_ThrowsAsync()
    {
        var exception = await Assert.That(static () => FileThumbnail.GetBitmap(MissingFile, SmallSize)).ThrowsExactly<NativeWin32Exception>();

        await Assert.That(exception!.NativeErrorCode).IsEqualTo(FileNotFound);
    }

    /// <summary>Verifies a file without a preview is reported as a Windows error when the icon is not wanted.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task GetBitmap_NoPreview_ThrowsAsync()
    {
        using var file = new TestFile($".{Guid.NewGuid():N}");

        await Assert.That(() => FileThumbnail.GetBitmap(file.Path, SmallSize, FileImageKind.Thumbnail)).ThrowsExactly<NativeWin32Exception>();
    }

    /// <summary>Verifies wrong arguments are refused.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task GetBitmap_WrongArguments_ThrowsAsync()
    {
        const int TooLarge = 2049;
        const FileImageKind Unknown = (FileImageKind)3;

        await Assert.That(static () => FileThumbnail.GetBitmap(null!, SmallSize)).ThrowsExactly<ArgumentNullException>();
        await Assert.That(static () => FileThumbnail.GetBitmapSource("a\0b", SmallSize)).ThrowsExactly<ArgumentException>();
        await Assert.That(static () => FileThumbnail.GetBitmap(MissingFile, 0)).ThrowsExactly<ArgumentOutOfRangeException>();
        await Assert.That(static () => FileThumbnail.GetBitmap(MissingFile, TooLarge)).ThrowsExactly<ArgumentOutOfRangeException>();
        await Assert.That(static () => FileThumbnail.GetBitmap(MissingFile, SmallSize, Unknown)).ThrowsExactly<ArgumentOutOfRangeException>();
    }

    /// <summary>Verifies a path that no file can have is reported as a Windows error on each version of .NET.</summary>
    /// <param name="path">The path.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(@"C:\a<b.txt")]
    [Arguments(@"C:\a:b:c.txt")]
    public async Task GetBitmap_ImpossiblePath_ThrowsAsync(string path) =>
        await Assert.That(() => FileThumbnail.GetBitmap(path, SmallSize)).ThrowsExactly<NativeWin32Exception>();

    /// <summary>Verifies each kind asks Windows for its image with the size, and the native bitmap is deleted.</summary>
    /// <param name="kind">The kind.</param>
    /// <param name="option">The expected native option.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(FileImageKind.ThumbnailOrIcon, 0)]
    [Arguments(FileImageKind.Icon, 4)]
    [Arguments(FileImageKind.Thumbnail, 8)]
    public async Task GetBitmap_EachKind_PassesOptionAndDeletesNativeBitmapAsync(FileImageKind kind, int option)
    {
        const long NativeSize = ((long)SmallSize << 32) | SmallSize;
        using var source = new Bitmap(Two, 1);
        var native = source.GetHbitmap();
        var request = (Size: 0L, Option: -1);
        GetImageCall getImage = (_, size, value, bitmap) =>
        {
            request = (size, value);
            Marshal.WriteIntPtr(bitmap, native);
            return 0;
        };
        using var factory = new ComObjectStub(IShellItemImageFactory.IID_Guid, GetImageSlot + 1, (GetImageSlot, getImage));
        using var item = new ComObjectStub(NativeShellItem.IID_Guid, ItemSlots);
        item.Expose(IShellItemImageFactory.IID_Guid, factory);
        using var scope = ShellItems.OverrideCreateForTesting(_ => TakeReference(item));

        using var image = FileThumbnail.GetBitmap(MissingFile, SmallSize, kind);

        await Assert.That((image.Width, image.Height)).IsEqualTo((Two, 1));
        await Assert.That(request).IsEqualTo((NativeSize, option));
        using var deleted = new SafeHBitmapHandle(native, false);
        await Assert.That(() => ThumbnailPixels.FromBitmap(deleted)).ThrowsExactly<NativeWin32Exception>();
    }

    /// <summary>Verifies a failure of Windows is reported, and that the item and the image source are released.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Read_NativeFailure_ThrowsAndReleasesAsync()
    {
        var options = 0;
        GetImageCall fail = (_, _, value, _) =>
        {
            options = value;
            return Failure;
        };
        using var factory = new ComObjectStub(IShellItemImageFactory.IID_Guid, GetImageSlot + 1, (GetImageSlot, fail));
        using var item = new ComObjectStub(NativeShellItem.IID_Guid, ItemSlots);
        using var scope = ShellItems.OverrideCreateForTesting(_ => TakeReference(item));
        await Assert.That(static () => FileThumbnail.GetBitmap(MissingFile, SmallSize)).ThrowsExactly<NativeWin32Exception>();

        item.Expose(IShellItemImageFactory.IID_Guid, factory);
        var exception = await Assert.That(static () => FileThumbnail.GetBitmap(MissingFile, SmallSize, FileImageKind.Icon)).ThrowsExactly<NativeWin32Exception>();

        await Assert.That(exception!.NativeErrorCode).IsEqualTo(Failure);
        await Assert.That(options).IsEqualTo((int)SIIGBF.SIIGBF_ICONONLY);
        await Assert.That((item.References, factory.References)).IsEqualTo((1, 1));
    }

    /// <summary>Verifies the pixels of a native bitmap start with the top row, and an image without transparency is opaque.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task FromBitmap_BitmapWithoutAlpha_IsOpaqueAsync()
    {
        using var source = new Bitmap(Two, Two, PixelFormat.Format24bppRgb);
        source.SetPixel(0, 0, Color.Red);
        source.SetPixel(1, 0, Color.Lime);
        source.SetPixel(0, 1, Color.Blue);
        source.SetPixel(1, 1, Color.Black);
        using var handle = new SafeHBitmapHandle(source);
        using var bitmap = ThumbnailPixels.FromBitmap(handle).ToBitmap();
        var image = ThumbnailPixels.FromBitmap(handle).ToBitmapSource();
        var bytes = new byte[Two * Two * BytesPerPixel];
        image.CopyPixels(bytes, Two * BytesPerPixel, 0);

        Color[] colors = [bitmap.GetPixel(0, 0), bitmap.GetPixel(1, 0), bitmap.GetPixel(0, 1), bitmap.GetPixel(1, 1)];
        await Assert.That(string.Join(" ", Array.ConvertAll(colors, static color => $"{color.ToArgb():X8}"))).IsEqualTo("FFFF0000 FF00FF00 FF0000FF FF000000");
        await Assert.That(string.Join(" ", bytes)).IsEqualTo("0 0 255 255 0 255 0 255 255 0 0 255 0 0 0 255");
    }

    /// <summary>Verifies a bitmap that does not exist is reported.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task FromBitmap_InvalidHandle_ThrowsAsync()
    {
        using var handle = new SafeHBitmapHandle(IntPtr.Zero, false);

        var exception = await Assert.That(() => ThumbnailPixels.FromBitmap(handle)).ThrowsExactly<NativeWin32Exception>();

        await Assert.That(exception!.NativeErrorCode).IsEqualTo(InvalidHandle);
    }

    /// <summary>Verifies the colors match the alpha values for each kind of source.</summary>
    /// <param name="source">Two pixels as hexadecimal text, each with blue, green, red and alpha.</param>
    /// <param name="expected">The expected pixels.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("10203000-00000000", "102030FF-000000FF")]
    [Arguments("10204080-00000000", "10204080-00000000")]
    [Arguments("FF800080-01020300", "80400080-00000000")]
    [Arguments("0A64FFFF-00810080", "0A64FFFF-00410080")]
    [Arguments("000081FF-00008180", "000081FF-00004180")]
    public async Task Normalize_EachSource_MultipliesColorsAsync(string source, string expected)
    {
        var pixels = Parse(source);
        ThumbnailPixels.Normalize(pixels);

        await Assert.That(string.Join(" ", pixels)).IsEqualTo(string.Join(" ", Parse(expected)));
    }

    /// <summary>Converts hexadecimal text to bytes.</summary>
    /// <param name="text">The text.</param>
    /// <returns>The bytes.</returns>
    private static byte[] Parse(string text)
    {
        const int HexadecimalBase = 16;
        var digits = text.Replace("-", string.Empty);
        var bytes = new byte[digits.Length / Two];
        for (var index = 0; index < bytes.Length; index++)
        {
            bytes[index] = Convert.ToByte(digits.Substring(index * Two, Two), HexadecimalBase);
        }

        return bytes;
    }

    /// <summary>Adds the reference that the reader releases.</summary>
    /// <param name="item">The item.</param>
    /// <returns>The native object.</returns>
    private static IntPtr TakeReference(ComObjectStub item)
    {
        _ = Marshal.AddRef(item.Pointer);
        return item.Pointer;
    }

    /// <summary>Checks whether a bitmap has a pixel that is not completely transparent.</summary>
    /// <param name="bitmap">The bitmap.</param>
    /// <returns><see langword="true"/> when there is one.</returns>
    private static bool HasVisiblePixel(Bitmap bitmap)
    {
        var data = bitmap.LockBits(new(0, 0, bitmap.Width, bitmap.Height), ImageLockMode.ReadOnly, PixelFormat.Format32bppPArgb);
        var pixels = new byte[bitmap.Width * bitmap.Height * BytesPerPixel];
        Marshal.Copy(data.Scan0, pixels, 0, pixels.Length);
        bitmap.UnlockBits(data);
        for (var index = AlphaOffset; index < pixels.Length; index += BytesPerPixel)
        {
            if (pixels[index] != 0)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>An empty temporary file.</summary>
    private sealed class TestFile : IDisposable
    {
        /// <summary>The longest time to wait until the file can be deleted.</summary>
        private static readonly TimeSpan DeleteTimeout = TimeSpan.FromSeconds(10);

        /// <summary>Initializes a new instance of the <see cref="TestFile"/> class.</summary>
        /// <param name="extension">The extension.</param>
        internal TestFile(string extension)
        {
            Path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), $"Thumbnail {Guid.NewGuid():N}{extension}");
            File.Create(Path).Dispose();
        }

        /// <summary>Gets the path.</summary>
        internal string Path { get; }

        /// <summary>Deletes the file. Windows can still have it open for a preview, so a refused deletion is repeated for some seconds.</summary>
        public void Dispose()
        {
            _ = SpinWait.SpinUntil(TryDelete, DeleteTimeout);

            // This does nothing after a deletion, and otherwise it reports why the file stays.
            File.Delete(Path);
        }

        /// <summary>Tries to delete the file.</summary>
        /// <returns><see langword="true"/> when the file does not exist any more.</returns>
        private bool TryDelete()
        {
            try
            {
                File.Delete(Path);
                return true;
            }
            catch (IOException)
            {
                return false;
            }
        }
    }
}
