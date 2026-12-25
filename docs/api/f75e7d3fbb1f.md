<!-- GENERATED PUBLIC API REFERENCE: tools/generate-api-reference.cs -->

<a href="../../README.md">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="../../assets/branding/logo-dark.svg">
    <source media="(prefers-color-scheme: light)" srcset="../../assets/branding/logo-light.svg">
    <img alt="CP.ReactiveUI.Primitives.Windows" src="../../assets/branding/logo-light.svg" height="64">
  </picture>
</a>

# CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Icons.BitmapIconExtensions

Package: `CP.ReactiveUI.Primitives.Windows.Reactive`. [API index](../api-reference-generated.md).

## Callable members

- [M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Icons.BitmapIconExtensions.CreateSafeIconHandle(System.Drawing.Bitmap)](#api-fc87c02f646a)
- [P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Icons.BitmapIconExtensions.SafeIconHandle(System.Drawing.Bitmap)](#api-4254f078482c)

<a id="api-fc87c02f646a"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Icons.BitmapIconExtensions.CreateSafeIconHandle(System.Drawing.Bitmap)`

Creates an owning icon handle that the caller must dispose.

```csharp
public static CP.ReactiveUI.Primitives.Windows.Native.Shell.SafeHandles.SafeIconHandle CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Icons.BitmapIconExtensions.CreateSafeIconHandle(System.Drawing.Bitmap bitmap)
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Shell/Icons/BitmapIconExtensions.cs:24`.

- `bitmap` (`System.Drawing.Bitmap`): The extended instance.

```csharp
using CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Icons;
internal static class ApiExample
{
    internal static global::System.IDisposable Call(global::System.Drawing.Bitmap @bitmap, global::System.IObserver<global::CP.ReactiveUI.Primitives.Windows.Native.Shell.SafeHandles.SafeIconHandle> operationObserver)
    {
        return global::CP.ReactiveUI.Primitives.Windows.Operations.WindowsOperation.From(() => @bitmap.@CreateSafeIconHandle()).Select(value => value).Observe().Subscribe(operationObserver);
    }
}
```

<a id="api-4254f078482c"></a>

## `P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Icons.BitmapIconExtensions.SafeIconHandle(System.Drawing.Bitmap)`

Gets a new owning icon handle for the bitmap that the caller must dispose.

```csharp
extension(global::System.Drawing.Bitmap @bitmap) { public global::CP.ReactiveUI.Primitives.Windows.Native.Shell.SafeHandles.SafeIconHandle @SafeIconHandle { get; } }
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Shell/Icons/BitmapIconExtensions.cs:20`.

- `bitmap` (`System.Drawing.Bitmap`): The extended instance.

```csharp
using CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Icons;
internal static class ApiExample
{
    internal static void Call(global::System.Drawing.Bitmap @bitmap)
    {
        _ = @bitmap.@SafeIconHandle;
    }
}
```
