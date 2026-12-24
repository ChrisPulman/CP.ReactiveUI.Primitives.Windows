// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Drawing;
using System.Drawing.Imaging;
using CP.ReactiveUI.Primitives.Windows.Native.Structs.PixelFormats;

namespace CP.ReactiveUI.Primitives.Windows.Native;

/// <summary>
/// Provides pixel-level access to a bitmap using typed pixel structs for efficient row-based operations.
/// This is a shim that mimics ImageSharp's ProcessPixelRows API for easier migration.
/// See BitmapAccessor.md for detailed documentation and examples.
/// </summary>
/// <typeparam name="TPixel">The pixel type (Bgra32 for 32-bit, Bgr24 for 24-bit, Indexed8 for 8-bit indexed).</typeparam>
[System.Diagnostics.DebuggerDisplay("BitmapAccessor: {Width}")]
public sealed class BitmapAccessor<TPixel> : IDisposable
    where TPixel : struct
{
    /// <summary>The operations on the bitmap that owns the locked data.</summary>
    private readonly BitmapAccessorOperations _operations;

    /// <summary>The locked bitmap data.</summary>
    private readonly BitmapData _bitmapData;

    /// <summary>Indicates whether the accessor is read-only.</summary>
    private readonly bool _readOnly;

    /// <summary>The cached indexed palette.</summary>
    private readonly Bgra32[] _paletteCache = [];

    /// <summary>One after the first call of <see cref="Dispose" />, otherwise zero.</summary>
    private int _disposed;

    /// <summary>Initializes a new instance of the BitmapAccessor class.</summary>
    /// <param name="bitmap">The bitmap to access.</param>
    /// <exception cref="System.ArgumentNullException">Thrown when bitmap is null.</exception>
    /// <exception cref="System.NotSupportedException">Thrown when the bitmap's pixel format doesn't match TPixel.</exception>
    public BitmapAccessor(Bitmap bitmap)
        : this(bitmap, false) { }

    /// <summary>Initializes a new instance of the BitmapAccessor class.</summary>
    /// <param name="bitmap">The bitmap to access.</param>
    /// <param name="readOnly">If true, the bitmap is locked for read-only access; otherwise, it's locked for read-write access.</param>
    /// <exception cref="System.ArgumentNullException">Thrown when bitmap is null.</exception>
    /// <exception cref="System.NotSupportedException">Thrown when the bitmap's pixel format doesn't match TPixel.</exception>
    public BitmapAccessor(Bitmap bitmap, bool readOnly)
        : this(new BitmapAccessorOperations(bitmap ?? throw new ArgumentNullException(nameof(bitmap))), readOnly) { }

    /// <summary>Initializes a new instance of the BitmapAccessor class.</summary>
    /// <param name="operations">The operations on the bitmap to access.</param>
    /// <param name="readOnly">If true, the bitmap is locked for read-only access; otherwise, it's locked for read-write access.</param>
    /// <exception cref="System.NotSupportedException">Thrown when the bitmap's pixel format doesn't match TPixel.</exception>
    internal BitmapAccessor(BitmapAccessorOperations operations, bool readOnly)
    {
        PixelFormatValidator.Validate(operations.PixelFormat);
        _operations = operations;
        _readOnly = readOnly;
        _bitmapData = operations.Lock(readOnly ? ImageLockMode.ReadOnly : ImageLockMode.ReadWrite);
        if (typeof(TPixel) != typeof(Indexed8))
        {
            return;
        }

        try
        {
            _paletteCache = ReadPalette(operations);
        }
        catch
        {
            operations.Unlock(_bitmapData);
            throw;
        }
    }

    /// <summary>Delegate for processing a single row of pixel data.</summary>
    /// <typeparam name="TRowPixel">The pixel type.</typeparam>
    /// <param name="rowIndex">The zero-based row index.</param>
    /// <param name="rowSpan">A span of pixels representing the row.</param>
    public delegate void ProcessRowDelegate<TRowPixel>(int rowIndex, Span<TRowPixel> rowSpan)
        where TRowPixel : struct;

    /// <summary>Gets the width of the bitmap in pixels.</summary>
    public int Width => _bitmapData.Width;

    /// <summary>Gets the height of the bitmap in pixels.</summary>
    public int Height => _bitmapData.Height;

    /// <summary>Gets the stride (bytes per row) of the bitmap data.</summary>
    public int Stride => Math.Abs(_bitmapData.Stride);

    /// <summary>Gets the pixel format of the bitmap.</summary>
    public PixelFormat PixelFormat => _bitmapData.PixelFormat;

    /// <summary>Gets the indexed palette as a mutable span of BGRA colors.</summary>
    /// <exception cref="System.ObjectDisposedException">Thrown when the accessor is disposed.</exception>
    /// <exception cref="System.NotSupportedException">Thrown when the pixel format is not indexed.</exception>
    public Span<Bgra32> PaletteSpan => CreatePaletteSpan();

    /// <summary>Gets a value indicating whether the accessor is disposed.</summary>
    private bool IsDisposed => Volatile.Read(ref _disposed) != 0;

    /// <summary>Gets a span representing a single row of typed pixel data.</summary>
    /// <param name="y">The zero-based row index.</param>
    /// <returns>A span of pixels representing the specified row. It must not be used after the accessor is disposed.</returns>
    /// <exception cref="System.ObjectDisposedException">Thrown when the accessor is disposed.</exception>
    /// <exception cref="System.ArgumentOutOfRangeException">Thrown when y is outside the bounds of the bitmap.</exception>
    /// <remarks>
    /// This method correctly handles both top-down and bottom-up bitmaps (negative stride).
    /// The returned span contains typed pixels, allowing direct manipulation of pixel components.
    /// </remarks>
    public unsafe Span<TPixel> GetRowSpan(int y)
    {
        Throw.IfDisposed(IsDisposed, this);
        if (y < 0 || y >= Height)
        {
            throw new ArgumentOutOfRangeException(
                nameof(y),
                $"Row index {y} is out of range [0, {Height}).");
        }

        return new(unchecked((byte*)_bitmapData.Scan0 + ((nint)y * _bitmapData.Stride)), Width);
    }

    /// <summary>Processes all rows of the bitmap using the provided action.</summary>
    /// <param name="processRow">An action that processes each row. The action receives the row index and a span of typed pixels.</param>
    /// <exception cref="System.ArgumentNullException">Thrown when processRow is null.</exception>
    /// <exception cref="System.ObjectDisposedException">Thrown when the accessor is disposed.</exception>
    public void ProcessRows(ProcessRowDelegate<TPixel> processRow)
    {
        Throw.IfNull(processRow);
        Throw.IfDisposed(IsDisposed, this);
        for (int y = 0; y < Height; y = checked(y + 1))
        {
            var rowSpan = GetRowSpan(y);
            processRow(y, rowSpan);
        }
    }

    /// <summary>
    /// Releases the bitmap lock and frees resources. For indexed formats, applies palette changes back to the bitmap.
    /// Only the first call has an effect.
    /// </summary>
    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0)
        {
            return;
        }

        try
        {
            ApplyPalette();
        }
        finally
        {
            _operations.Unlock(_bitmapData);
        }
    }

    /// <summary>Reads the bitmap palette for indexed pixel access.</summary>
    /// <param name="operations">The operations on the bitmap.</param>
    /// <returns>The palette colors.</returns>
    private static Bgra32[] ReadPalette(BitmapAccessorOperations operations)
    {
        var colors = operations.ReadPalette();
        var palette = new Bgra32[colors.Length];
        for (int i = 0; i < colors.Length; i = checked(i + 1))
        {
            var color = colors[i];
            palette[i] = new(color.R, color.G, color.B, color.A);
        }

        return palette;
    }

    /// <summary>Applies cached palette changes back to the bitmap.</summary>
    private void ApplyPalette()
    {
        if (typeof(TPixel) != typeof(Indexed8) || _readOnly)
        {
            return;
        }

        var colors = new Color[_paletteCache.Length];
        for (int i = 0; i < colors.Length; i = checked(i + 1))
        {
            var bgra = _paletteCache[i];
            colors[i] = Color.FromArgb(bgra.A, bgra.R, bgra.G, bgra.B);
        }

        _operations.WritePalette(colors);
    }

    /// <summary>Creates a mutable span over the cached indexed palette.</summary>
    /// <returns>A span over the cached palette.</returns>
    /// <exception cref="ObjectDisposedException">The accessor is disposed.</exception>
    /// <exception cref="NotSupportedException">The pixel format is not supported.</exception>
    private Span<Bgra32> CreatePaletteSpan()
    {
        Throw.IfDisposed(IsDisposed, this);
        if (typeof(TPixel) != typeof(Indexed8))
        {
            throw new NotSupportedException(
                "PaletteSpan is only supported for Indexed8 pixel format.");
        }

        return new(_paletteCache);
    }

    /// <summary>Validates pixel format compatibility for the requested typed pixel.</summary>
    private static class PixelFormatValidator
    {
        /// <summary>Validates that the bitmap pixel format matches the requested typed pixel.</summary>
        /// <param name="pixelFormat">The bitmap pixel format.</param>
        /// <exception cref="NotSupportedException">The pixel format is not supported.</exception>
        public static void Validate(PixelFormat pixelFormat)
        {
            var pixelType = typeof(TPixel);
            if (pixelType == typeof(Bgra32))
            {
                ValidateBgra32(pixelFormat);
                return;
            }

            if (pixelType == typeof(Bgr24))
            {
                ValidateBgr24(pixelFormat);
                return;
            }

            if (pixelType == typeof(Indexed8))
            {
                ValidateIndexed8(pixelFormat);
                return;
            }

            throw new NotSupportedException(
                $"Pixel type {pixelType.Name} is not supported. Use Bgra32, Bgr24, or Indexed8.");
        }

        /// <summary>Validates a BGRA pixel format.</summary>
        /// <param name="pixelFormat">The bitmap pixel format.</param>
        /// <exception cref="NotSupportedException">The pixel format is not supported.</exception>
        private static void ValidateBgra32(PixelFormat pixelFormat)
        {
            if (
                pixelFormat is not PixelFormat.Format32bppArgb and not PixelFormat.Format32bppRgb
                && pixelFormat != PixelFormat.Format32bppPArgb)
            {
                throw new NotSupportedException(
                    $"Pixel format {pixelFormat} is not compatible with Bgra32. Use Format32bppArgb, Format32bppRgb, or Format32bppPArgb.");
            }
        }

        /// <summary>Validates a BGR pixel format.</summary>
        /// <param name="pixelFormat">The bitmap pixel format.</param>
        /// <exception cref="NotSupportedException">The pixel format is not supported.</exception>
        private static void ValidateBgr24(PixelFormat pixelFormat)
        {
            if (pixelFormat != PixelFormat.Format24bppRgb)
            {
                throw new NotSupportedException(
                    $"Pixel format {pixelFormat} is not compatible with Bgr24. Use Format24bppRgb.");
            }
        }

        /// <summary>Validates an indexed pixel format.</summary>
        /// <param name="pixelFormat">The bitmap pixel format.</param>
        /// <exception cref="NotSupportedException">The pixel format is not supported.</exception>
        private static void ValidateIndexed8(PixelFormat pixelFormat)
        {
            if (pixelFormat != PixelFormat.Format8bppIndexed)
            {
                throw new NotSupportedException(
                    $"Pixel format {pixelFormat} is not compatible with Indexed8. Use Format8bppIndexed.");
            }
        }
    }
}
