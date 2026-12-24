# BitmapAccessor

`BitmapAccessor<TPixel>` reads and writes the pixels of a `System.Drawing.Bitmap` as spans of typed pixels, one span per row. The pixel type must match the pixel format of the bitmap. Another format throws `NotSupportedException`.

| Pixel type | Pixel format |
| --- | --- |
| `Bgra32` | `Format32bppArgb`, `Format32bppRgb`, `Format32bppPArgb` |
| `Bgr24` | `Format24bppRgb` |
| `Indexed8` | `Format8bppIndexed` |

- The bitmap is locked until you dispose the accessor. Do not use a row after that.
- Pass `readOnly: true` to the constructor when you only read.
- A row has one element per pixel, without the padding at its end.

`ProcessPixelRows` creates and disposes the accessor for you. With two bitmaps of the same size, it opens the second one for reading:

```csharp
using System.Drawing;
using CP.ReactiveUI.Primitives.Windows.Native;
using CP.ReactiveUI.Primitives.Windows.Native.Structs.PixelFormats;

using Bitmap source = new(200, 100);
using Bitmap target = new(200, 100);

source.ProcessPixelRows<Bgra32>(static accessor =>
    accessor.ProcessRows(static (_, row) => row.Fill(new Bgra32(r: 255, g: 0, b: 0))));

target.ProcessPixelRows<Bgra32>(source, static (targetAccessor, sourceAccessor) =>
{
    for (int y = 0; y < targetAccessor.Height; y++)
    {
        sourceAccessor.GetRowSpan(y).CopyTo(targetAccessor.GetRowSpan(y));
    }
});
```

An indexed bitmap also has a palette. The accessor writes changes of the palette back to the bitmap when you dispose it, unless it is read-only:

```csharp
using System.Drawing;
using System.Drawing.Imaging;
using CP.ReactiveUI.Primitives.Windows.Native;
using CP.ReactiveUI.Primitives.Windows.Native.Structs.PixelFormats;

using Bitmap bitmap = new(200, 100, PixelFormat.Format8bppIndexed);
using BitmapAccessor<Indexed8> accessor = new(bitmap);

accessor.PaletteSpan[0] = new Bgra32(r: 255, g: 0, b: 0);
accessor.PaletteSpan[1] = new Bgra32(r: 0, g: 0, b: 255);
for (int y = 0; y < accessor.Height; y++)
{
    accessor.GetRowSpan(y).Fill(new Indexed8((byte)(y % 2)));
}
```
