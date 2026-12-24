// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Drawing.Imaging;
using CP.ReactiveUI.Primitives.Windows.Native.Structs.PixelFormats;

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies the row addressing and the lifetime of a bitmap accessor over unmanaged memory.</summary>
public sealed class BitmapAccessorLifetimeTests
{
    /// <summary>Defines the bitmap width and height.</summary>
    private const int EdgeLength = 4;

    /// <summary>Defines the number of bytes in a row of 32-bit pixels.</summary>
    private const int RowByteCount = 16;

    /// <summary>Verifies that every row of a bottom-up bitmap is found below the first row.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ProcessRows_WithANegativeStride_ReadsEveryRowAsync()
    {
        var bottomUp = ReadRows(-RowByteCount);
        var topDown = ReadRows(RowByteCount);

        await Assert.That(string.Join(",", bottomUp)).IsEqualTo("3,2,1,0");
        await Assert.That(string.Join(",", topDown)).IsEqualTo("0,1,2,3");
    }

    /// <summary>Verifies that only the first call unlocks the bitmap and writes the palette.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Dispose_CalledTwice_UnlocksOnceAsync()
    {
        var calls = new List<string>();
        var accessor = new BitmapAccessor<Indexed8>(CreateIndexedOperations(calls), readOnly: false);
        accessor.PaletteSpan[One] = new(One, Two, Three, Four);

        accessor.Dispose();
        accessor.Dispose();

        await Assert.That(string.Join("; ", calls)).IsEqualTo($"Lock ReadWrite; Read; Write {Color.FromArgb(Four, One, Two, Three)}; Unlock");
    }

    /// <summary>Verifies that a read-only accessor does not write the palette.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Dispose_WhenReadOnly_KeepsThePaletteAsync()
    {
        var calls = new List<string>();
        using (var accessor = new BitmapAccessor<Indexed8>(CreateIndexedOperations(calls), readOnly: true))
        {
            await Assert.That(accessor.PaletteSpan.Length).IsEqualTo(Two);
        }

        await Assert.That(string.Join("; ", calls)).IsEqualTo("Lock ReadOnly; Read; Unlock");
    }

    /// <summary>Verifies that a disposed accessor gives no access to the released memory.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Members_AfterDispose_ThrowAsync()
    {
        var rows = 0;
        var accessor = new BitmapAccessor<Indexed8>(CreateIndexedOperations([]), readOnly: true);
        accessor.Dispose();

        await Assert.That(() => _ = accessor.GetRowSpan(0).Length).Throws<ObjectDisposedException>();
        await Assert.That(() => _ = accessor.PaletteSpan.Length).Throws<ObjectDisposedException>();
        await Assert.That(() => accessor.ProcessRows((_, _) => rows++)).Throws<ObjectDisposedException>();
        await Assert.That(rows).IsEqualTo(Zero);
    }

    /// <summary>Verifies that a palette which cannot be written does not leave the bitmap locked.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Dispose_WhenThePaletteCannotBeWritten_UnlocksAsync()
    {
        var unlockCount = 0;
        var accessor = new BitmapAccessor<Indexed8>(
            new BitmapAccessorOperations
            {
                PixelFormat = PixelFormat.Format8bppIndexed,
                Lock = static _ => new(),
                Unlock = _ => unlockCount++,
                ReadPalette = static () => [Color.Red],
                WritePalette = static _ => throw new InvalidOperationException(),
            },
            readOnly: false);

        await Assert.That(accessor.Dispose).Throws<InvalidOperationException>();
        await Assert.That(unlockCount).IsEqualTo(One);
    }

    /// <summary>Verifies that a palette which cannot be read does not leave the bitmap locked.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Constructor_WhenThePaletteCannotBeRead_UnlocksAsync()
    {
        var unlockCount = 0;
        var operations = new BitmapAccessorOperations
        {
            PixelFormat = PixelFormat.Format8bppIndexed,
            Lock = static _ => new(),
            Unlock = _ => unlockCount++,
            ReadPalette = static () => throw new InvalidOperationException(),
        };

        await Assert.That(() => _ = new BitmapAccessor<Indexed8>(operations, readOnly: false)).Throws<InvalidOperationException>();
        await Assert.That(unlockCount).IsEqualTo(One);
    }

    /// <summary>Verifies the rows of a real bitmap whose memory is bottom-up.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ProcessRows_WithARealBottomUpBitmap_ReadsEveryRowAsync()
    {
        var pixels = Marshal.AllocHGlobal(EdgeLength * RowByteCount);
        var rows = new List<int>();
        try
        {
            FillRows(pixels);
            using var bitmap = new Bitmap(EdgeLength, EdgeLength, -RowByteCount, PixelFormat.Format32bppArgb, IntPtr.Add(pixels, (EdgeLength - One) * RowByteCount));
            using var accessor = new BitmapAccessor<Bgra32>(bitmap, readOnly: true);
            accessor.ProcessRows((_, row) => rows.Add(row[0].B));
        }
        finally
        {
            Marshal.FreeHGlobal(pixels);
        }

        await Assert.That(string.Join(",", rows)).IsEqualTo("3,2,1,0");
    }

    /// <summary>Verifies that a real bitmap can be disposed twice and keeps the changed palette.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Dispose_WithARealIndexedBitmap_KeepsTheChangedPaletteAsync()
    {
        using var bitmap = new Bitmap(EdgeLength, EdgeLength, PixelFormat.Format8bppIndexed);
        var accessor = new BitmapAccessor<Indexed8>(bitmap);
        accessor.PaletteSpan[Three] = new(One, Two, Three);

        accessor.Dispose();
        accessor.Dispose();

        await Assert.That(bitmap.Palette.Entries[Three]).IsEqualTo(Color.FromArgb(One, Two, Three));
    }

    /// <summary>Reads the first blue value of every row of a four-row pixel buffer.</summary>
    /// <param name="stride">The stride of the bitmap data. A negative stride starts at the last row in memory.</param>
    /// <returns>The first blue value of every row.</returns>
    private static List<int> ReadRows(int stride)
    {
        var pixels = Marshal.AllocHGlobal(EdgeLength * RowByteCount);
        var rows = new List<int>();
        try
        {
            FillRows(pixels);
            var data = new BitmapData
            {
                Width = EdgeLength,
                Height = EdgeLength,
                Stride = stride,
                PixelFormat = PixelFormat.Format32bppArgb,
                Scan0 = stride < Zero ? IntPtr.Add(pixels, (EdgeLength - One) * RowByteCount) : pixels,
            };
            using var accessor = new BitmapAccessor<Bgra32>(
                new BitmapAccessorOperations { PixelFormat = PixelFormat.Format32bppArgb, Lock = _ => data, Unlock = static _ => { } },
                readOnly: true);
            accessor.ProcessRows((_, row) => rows.Add(row[0].B));
        }
        finally
        {
            Marshal.FreeHGlobal(pixels);
        }

        return rows;
    }

    /// <summary>Writes the row number to every byte of a four-row pixel buffer.</summary>
    /// <param name="pixels">The pixel buffer.</param>
    private static void FillRows(IntPtr pixels)
    {
        for (var index = 0; index < EdgeLength * RowByteCount; index++)
        {
            Marshal.WriteByte(pixels, index, (byte)(index / RowByteCount));
        }
    }

    /// <summary>Creates operations on an indexed bitmap without memory and with two palette colors.</summary>
    /// <param name="calls">Receives the calls.</param>
    /// <returns>The operations.</returns>
    private static BitmapAccessorOperations CreateIndexedOperations(List<string> calls) =>
        new()
        {
            PixelFormat = PixelFormat.Format8bppIndexed,
            Lock = mode =>
            {
                calls.Add($"Lock {mode}");
                return new() { Width = EdgeLength, Height = EdgeLength, Stride = EdgeLength, PixelFormat = PixelFormat.Format8bppIndexed };
            },
            Unlock = _ => calls.Add("Unlock"),
            ReadPalette = () =>
            {
                calls.Add("Read");
                return [Color.Black, Color.White];
            },
            WritePalette = colors => calls.Add($"Write {colors[One]}"),
        };
}
