<!-- GENERATED PUBLIC API REFERENCE: tools/generate-api-reference.cs -->

<a href="../../README.md">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="../../assets/branding/logo-dark.svg">
    <source media="(prefers-color-scheme: light)" srcset="../../assets/branding/logo-light.svg">
    <img alt="CP.ReactiveUI.Primitives.Windows" src="../../assets/branding/logo-light.svg" height="64">
  </picture>
</a>

# CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Clipboard.ClipboardFileExtensions

Package: `CP.ReactiveUI.Primitives.Windows.Reactive`. [API index](../api-reference-generated.md).

## Callable members

- [M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Clipboard.ClipboardFileExtensions.GetFileNames(CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Clipboard.IClipboardAccessToken)](#api-8af3c1062398)
- [M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Clipboard.ClipboardFileExtensions.SetFileNames(CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Clipboard.IClipboardAccessToken,System.Collections.Generic.IEnumerable{System.String})](#api-5de03f8b835e)

<a id="api-8af3c1062398"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Clipboard.ClipboardFileExtensions.GetFileNames(CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Clipboard.IClipboardAccessToken)`

Get a list of file-names on the clipboard.

```csharp
public static System.Collections.Generic.IEnumerable<string> CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Clipboard.ClipboardFileExtensions.GetFileNames(CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Clipboard.IClipboardAccessToken clipboardAccessToken)
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Clipboard/ClipboardFileExtensions.cs:33`.

- `clipboardAccessToken` (`CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Clipboard.IClipboardAccessToken`): The extended instance.

```csharp
using CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Clipboard;
internal static class ApiExample
{
    internal static global::System.IDisposable Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Clipboard.IClipboardAccessToken @clipboardAccessToken, global::System.IObserver<global::System.Collections.Generic.IEnumerable<global::System.String>> operationObserver)
    {
        return global::CP.ReactiveUI.Primitives.Windows.Operations.WindowsOperation.From(() => @clipboardAccessToken.@GetFileNames()).Select(value => value).Observe().Subscribe(operationObserver);
    }
}
```

<a id="api-5de03f8b835e"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Clipboard.ClipboardFileExtensions.SetFileNames(CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Clipboard.IClipboardAccessToken,System.Collections.Generic.IEnumerable{System.String})`

Set a list of file-names on the clipboard in CF_HDROP (Drop) format.

```csharp
public static void CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Clipboard.ClipboardFileExtensions.SetFileNames(CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Clipboard.IClipboardAccessToken clipboardAccessToken, System.Collections.Generic.IEnumerable<string> fileNames)
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Clipboard/ClipboardFileExtensions.cs:59`.

- `clipboardAccessToken` (`CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Clipboard.IClipboardAccessToken`): The extended instance.
- `fileNames` (`System.Collections.Generic.IEnumerable<string>`): IEnumerable of strings with the fully-qualified file names.

```csharp
using CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Clipboard;
internal static class ApiExample
{
    internal static global::System.IDisposable Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Clipboard.IClipboardAccessToken @clipboardAccessToken, global::System.Collections.Generic.IEnumerable<global::System.String> @fileNames, global::System.IObserver<global::ReactiveUI.Primitives.RxVoid> operationObserver)
    {
        return global::CP.ReactiveUI.Primitives.Windows.Operations.WindowsOperation.From(() => @clipboardAccessToken.@SetFileNames(@fileNames)).Select(value => value).Observe().Subscribe(operationObserver);
    }
}
```
