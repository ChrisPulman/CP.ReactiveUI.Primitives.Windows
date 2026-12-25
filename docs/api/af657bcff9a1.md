<!-- GENERATED PUBLIC API REFERENCE: tools/generate-api-reference.cs -->

<a href="../../README.md">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="../../assets/branding/logo-dark.svg">
    <source media="(prefers-color-scheme: light)" srcset="../../assets/branding/logo-light.svg">
    <img alt="CP.ReactiveUI.Primitives.Windows" src="../../assets/branding/logo-light.svg" height="64">
  </picture>
</a>

# CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Icons.FileThumbnail

Package: `CP.ReactiveUI.Primitives.Windows`. [API index](../api-reference-generated.md).

## Callable members

- [M:CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Icons.FileThumbnail.GetBitmap(System.String,System.Int32)](#api-2c266d94adae)
- [M:CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Icons.FileThumbnail.GetBitmap(System.String,System.Int32,CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Icons.FileImageKind)](#api-22cdec668a9b)
- [M:CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Icons.FileThumbnail.GetBitmapSource(System.String,System.Int32)](#api-de912ecd47ae)
- [M:CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Icons.FileThumbnail.GetBitmapSource(System.String,System.Int32,CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Icons.FileImageKind)](#api-95e700f059b0)

<a id="api-2c266d94adae"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Icons.FileThumbnail.GetBitmap(System.String,System.Int32)`

Gets the preview of a file or folder, or its icon when there is no preview, as a bitmap with transparency.

```csharp
public static System.Drawing.Bitmap CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Icons.FileThumbnail.GetBitmap(string path, int size)
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Shell/Icons/FileThumbnail.cs:45`.

- `path` (`string`): The path of the file or folder.
- `size` (`int`): The longest side in pixels, from 1 to 2048.

```csharp
internal static class ApiExample
{
    internal static global::System.IDisposable Call(global::System.String @path, global::System.Int32 @size, global::System.IObserver<global::System.Drawing.Bitmap> operationObserver)
    {
        return global::CP.ReactiveUI.Primitives.Windows.Operations.WindowsOperation.From(() => global::CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Icons.FileThumbnail.@GetBitmap(@path, @size)).Select(value => value).Observe().Subscribe(operationObserver);
    }
}
```

<a id="api-22cdec668a9b"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Icons.FileThumbnail.GetBitmap(System.String,System.Int32,CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Icons.FileImageKind)`

Gets the selected image of a file or folder as a bitmap with transparency.

```csharp
public static System.Drawing.Bitmap CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Icons.FileThumbnail.GetBitmap(string path, int size, CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Icons.FileImageKind kind)
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Shell/Icons/FileThumbnail.cs:61`.

- `path` (`string`): The path of the file or folder.
- `size` (`int`): The longest side in pixels, from 1 to 2048.
- `kind` (`CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Icons.FileImageKind`): The image.

```csharp
internal static class ApiExample
{
    internal static global::System.IDisposable Call(global::System.String @path, global::System.Int32 @size, global::CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Icons.FileImageKind @kind, global::System.IObserver<global::System.Drawing.Bitmap> operationObserver)
    {
        return global::CP.ReactiveUI.Primitives.Windows.Operations.WindowsOperation.From(() => global::CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Icons.FileThumbnail.@GetBitmap(@path, @size, @kind)).Select(value => value).Observe().Subscribe(operationObserver);
    }
}
```

<a id="api-de912ecd47ae"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Icons.FileThumbnail.GetBitmapSource(System.String,System.Int32)`

Gets the preview of a file or folder, or its icon when there is no preview, as a WPF image with transparency.

```csharp
public static System.Windows.Media.Imaging.BitmapSource CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Icons.FileThumbnail.GetBitmapSource(string path, int size)
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Shell/Icons/FileThumbnail.cs:72`.

- `path` (`string`): The path of the file or folder.
- `size` (`int`): The longest side in pixels, from 1 to 2048.

```csharp
internal static class ApiExample
{
    internal static global::System.IDisposable Call(global::System.String @path, global::System.Int32 @size, global::System.IObserver<global::System.Windows.Media.Imaging.BitmapSource> operationObserver)
    {
        return global::CP.ReactiveUI.Primitives.Windows.Operations.WindowsOperation.From(() => global::CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Icons.FileThumbnail.@GetBitmapSource(@path, @size)).Select(value => value).Observe().Subscribe(operationObserver);
    }
}
```

<a id="api-95e700f059b0"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Icons.FileThumbnail.GetBitmapSource(System.String,System.Int32,CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Icons.FileImageKind)`

Gets the selected image of a file or folder as a WPF image with transparency.

```csharp
public static System.Windows.Media.Imaging.BitmapSource CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Icons.FileThumbnail.GetBitmapSource(string path, int size, CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Icons.FileImageKind kind)
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Shell/Icons/FileThumbnail.cs:88`.

- `path` (`string`): The path of the file or folder.
- `size` (`int`): The longest side in pixels, from 1 to 2048.
- `kind` (`CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Icons.FileImageKind`): The image.

```csharp
internal static class ApiExample
{
    internal static global::System.IDisposable Call(global::System.String @path, global::System.Int32 @size, global::CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Icons.FileImageKind @kind, global::System.IObserver<global::System.Windows.Media.Imaging.BitmapSource> operationObserver)
    {
        return global::CP.ReactiveUI.Primitives.Windows.Operations.WindowsOperation.From(() => global::CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Icons.FileThumbnail.@GetBitmapSource(@path, @size, @kind)).Select(value => value).Observe().Subscribe(operationObserver);
    }
}
```
