<!-- GENERATED PUBLIC API REFERENCE: tools/generate-api-reference.cs -->

<a href="../../README.md">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="../../assets/branding/logo-dark.svg">
    <source media="(prefers-color-scheme: light)" srcset="../../assets/branding/logo-light.svg">
    <img alt="CP.ReactiveUI.Primitives.Windows" src="../../assets/branding/logo-light.svg" height="64">
  </picture>
</a>

# CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Dialogs.FileOpenDialogBuilder

Package: `CP.ReactiveUI.Primitives.Windows`. [API index](../api-reference-generated.md).

## Callable members

- [M:CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Dialogs.FileOpenDialogBuilder.#ctor](#api-68f0722c07ea)
- [M:CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Dialogs.FileOpenDialogBuilder.AddFilter(System.String,System.String)](#api-96ba19797b1e)
- [M:CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Dialogs.FileOpenDialogBuilder.AddPlace(System.String)](#api-410db636624b)
- [M:CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Dialogs.FileOpenDialogBuilder.AddPlace(System.String,System.Boolean)](#api-37decbbdaee2)
- [M:CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Dialogs.FileOpenDialogBuilder.AllowMultipleSelection](#api-efbee8c388a5)
- [M:CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Dialogs.FileOpenDialogBuilder.ShowDialog(System.IntPtr)](#api-ea63ad111d63)
- [M:CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Dialogs.FileOpenDialogBuilder.ShowDialog(System.IntPtr)](#api-6041edaa742a)
- [M:CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Dialogs.FileOpenDialogBuilder.ShowDialog](#api-85a34f484aaf)
- [M:CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Dialogs.FileOpenDialogBuilder.WithDefaultExtension(System.String)](#api-469496dc746a)
- [M:CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Dialogs.FileOpenDialogBuilder.WithInitialDirectory(System.String)](#api-1b12b9cebaa8)
- [M:CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Dialogs.FileOpenDialogBuilder.WithTitle(System.String)](#api-10f9bf9ec67a)

<a id="api-68f0722c07ea"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Dialogs.FileOpenDialogBuilder.#ctor`

Creates the default FileOpenDialogBuilder value.

```csharp
public CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Dialogs.FileOpenDialogBuilder.FileOpenDialogBuilder()
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Shell/Dialogs/FileOpenDialogBuilder.cs:37`.

```csharp
internal static class ApiExample
{
    internal static void Call()
    {
        new global::CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Dialogs.FileOpenDialogBuilder();
    }
}
```

<a id="api-96ba19797b1e"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Dialogs.FileOpenDialogBuilder.AddFilter(System.String,System.String)`

Adds a file-type filter entry to the type drop-down.

```csharp
public CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Dialogs.FileOpenDialogBuilder CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Dialogs.FileOpenDialogBuilder.AddFilter(string name, string pattern)
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Shell/Dialogs/FileOpenDialogBuilder.cs:84`.

- `name` (`string`): Friendly name, e.g. "Image files".
- `pattern` (`string`): File pattern, e.g. "*.png;*.jpg".

```csharp
internal static class ApiExample
{
    internal static global::System.IDisposable Call(global::CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Dialogs.FileOpenDialogBuilder receiver, global::System.String @name, global::System.String @pattern, global::System.IObserver<global::CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Dialogs.FileOpenDialogBuilder> operationObserver)
    {
        return global::CP.ReactiveUI.Primitives.Windows.Operations.WindowsOperation.From(() => receiver.@AddFilter(@name, @pattern)).Select(value => value).Observe().Subscribe(operationObserver);
    }
}
```

<a id="api-410db636624b"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Dialogs.FileOpenDialogBuilder.AddPlace(System.String)`

Adds a custom location to the bottom of the dialog's navigation sidebar.

```csharp
public CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Dialogs.FileOpenDialogBuilder CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Dialogs.FileOpenDialogBuilder.AddPlace(string path)
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Shell/Dialogs/FileOpenDialogBuilder.cs:126`.

- `path` (`string`): Full path to the directory to add.

```csharp
internal static class ApiExample
{
    internal static global::System.IDisposable Call(global::CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Dialogs.FileOpenDialogBuilder receiver, global::System.String @path, global::System.IObserver<global::CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Dialogs.FileOpenDialogBuilder> operationObserver)
    {
        return global::CP.ReactiveUI.Primitives.Windows.Operations.WindowsOperation.From(() => receiver.@AddPlace(@path)).Select(value => value).Observe().Subscribe(operationObserver);
    }
}
```

<a id="api-37decbbdaee2"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Dialogs.FileOpenDialogBuilder.AddPlace(System.String,System.Boolean)`

Adds a custom location to the dialog's navigation sidebar.

```csharp
public CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Dialogs.FileOpenDialogBuilder CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Dialogs.FileOpenDialogBuilder.AddPlace(string path, bool atTop)
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Shell/Dialogs/FileOpenDialogBuilder.cs:116`.

- `path` (`string`): Full path to the directory to add.
- `atTop` (`bool`): true to add the place at the top of the sidebar; false (default) to add it at the bottom.

```csharp
internal static class ApiExample
{
    internal static global::System.IDisposable Call(global::CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Dialogs.FileOpenDialogBuilder receiver, global::System.String @path, global::System.Boolean @atTop, global::System.IObserver<global::CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Dialogs.FileOpenDialogBuilder> operationObserver)
    {
        return global::CP.ReactiveUI.Primitives.Windows.Operations.WindowsOperation.From(() => receiver.@AddPlace(@path, @atTop)).Select(value => value).Observe().Subscribe(operationObserver);
    }
}
```

<a id="api-efbee8c388a5"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Dialogs.FileOpenDialogBuilder.AllowMultipleSelection`

Enables multiple file selection. Use P:CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Dialogs.FileDialogResult.SelectedPaths for the result.

```csharp
public CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Dialogs.FileOpenDialogBuilder CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Dialogs.FileOpenDialogBuilder.AllowMultipleSelection()
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Shell/Dialogs/FileOpenDialogBuilder.cs:103`.

```csharp
internal static class ApiExample
{
    internal static global::System.IDisposable Call(global::CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Dialogs.FileOpenDialogBuilder receiver, global::System.IObserver<global::CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Dialogs.FileOpenDialogBuilder> operationObserver)
    {
        return global::CP.ReactiveUI.Primitives.Windows.Operations.WindowsOperation.From(() => receiver.@AllowMultipleSelection()).Select(value => value).Observe().Subscribe(operationObserver);
    }
}
```

<a id="api-ea63ad111d63"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Dialogs.FileOpenDialogBuilder.ShowDialog(System.IntPtr)`

Shows the dialog and returns the result.

```csharp
public CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Dialogs.FileDialogResult CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Dialogs.FileOpenDialogBuilder.ShowDialog(System.IntPtr ownerHandle)
```

Availability: net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Shell/Dialogs/FileOpenDialogBuilder.cs:146`.

- `ownerHandle` (`System.IntPtr`): Handle of the owner window. Pass F:System.IntPtr.Zero (default) for a top-level dialog.

```csharp
internal static class ApiExample
{
    internal static global::System.IDisposable Call(global::CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Dialogs.FileOpenDialogBuilder receiver, global::System.IntPtr @ownerHandle, global::System.IObserver<global::CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Dialogs.FileDialogResult> operationObserver)
    {
        return global::CP.ReactiveUI.Primitives.Windows.Operations.WindowsOperation.From(() => receiver.@ShowDialog(@ownerHandle)).Select(value => value).Observe().Subscribe(operationObserver);
    }
}
```

<a id="api-6041edaa742a"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Dialogs.FileOpenDialogBuilder.ShowDialog(System.IntPtr)`

Shows the dialog and returns the result.

```csharp
public CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Dialogs.FileDialogResult CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Dialogs.FileOpenDialogBuilder.ShowDialog(nint ownerHandle)
```

Availability: net10.0-windows, net11.0-windows. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Shell/Dialogs/FileOpenDialogBuilder.cs:146`.

- `ownerHandle` (`nint`): Handle of the owner window. Pass F:System.IntPtr.Zero (default) for a top-level dialog.

```csharp
internal static class ApiExample
{
    internal static global::System.IDisposable Call(global::CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Dialogs.FileOpenDialogBuilder receiver, nint @ownerHandle, global::System.IObserver<global::CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Dialogs.FileDialogResult> operationObserver)
    {
        return global::CP.ReactiveUI.Primitives.Windows.Operations.WindowsOperation.From(() => receiver.@ShowDialog(@ownerHandle)).Select(value => value).Observe().Subscribe(operationObserver);
    }
}
```

<a id="api-85a34f484aaf"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Dialogs.FileOpenDialogBuilder.ShowDialog`

Shows the dialog and returns the result.

```csharp
public CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Dialogs.FileDialogResult CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Dialogs.FileOpenDialogBuilder.ShowDialog()
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Shell/Dialogs/FileOpenDialogBuilder.cs:133`.

```csharp
internal static class ApiExample
{
    internal static global::System.IDisposable Call(global::CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Dialogs.FileOpenDialogBuilder receiver, global::System.IObserver<global::CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Dialogs.FileDialogResult> operationObserver)
    {
        return global::CP.ReactiveUI.Primitives.Windows.Operations.WindowsOperation.From(() => receiver.@ShowDialog()).Select(value => value).Observe().Subscribe(operationObserver);
    }
}
```

<a id="api-469496dc746a"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Dialogs.FileOpenDialogBuilder.WithDefaultExtension(System.String)`

Sets the extension appended when the user omits one (without the leading dot, e.g. "txt").

```csharp
public CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Dialogs.FileOpenDialogBuilder CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Dialogs.FileOpenDialogBuilder.WithDefaultExtension(string extension)
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Shell/Dialogs/FileOpenDialogBuilder.cs:95`.

- `extension` (`string`): The extension value.

```csharp
internal static class ApiExample
{
    internal static global::System.IDisposable Call(global::CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Dialogs.FileOpenDialogBuilder receiver, global::System.String @extension, global::System.IObserver<global::CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Dialogs.FileOpenDialogBuilder> operationObserver)
    {
        return global::CP.ReactiveUI.Primitives.Windows.Operations.WindowsOperation.From(() => receiver.@WithDefaultExtension(@extension)).Select(value => value).Observe().Subscribe(operationObserver);
    }
}
```

<a id="api-1b12b9cebaa8"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Dialogs.FileOpenDialogBuilder.WithInitialDirectory(System.String)`

Sets the folder displayed when the dialog first opens. Ignored when is null or the directory does not exist; Windows then reuses the last folder visited by the application.

```csharp
public CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Dialogs.FileOpenDialogBuilder CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Dialogs.FileOpenDialogBuilder.WithInitialDirectory(string path)
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Shell/Dialogs/FileOpenDialogBuilder.cs:73`.

- `path` (`string`): The path value.

```csharp
internal static class ApiExample
{
    internal static global::System.IDisposable Call(global::CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Dialogs.FileOpenDialogBuilder receiver, global::System.String @path, global::System.IObserver<global::CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Dialogs.FileOpenDialogBuilder> operationObserver)
    {
        return global::CP.ReactiveUI.Primitives.Windows.Operations.WindowsOperation.From(() => receiver.@WithInitialDirectory(@path)).Select(value => value).Observe().Subscribe(operationObserver);
    }
}
```

<a id="api-10f9bf9ec67a"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Dialogs.FileOpenDialogBuilder.WithTitle(System.String)`

Sets the text shown in the dialog title bar.

```csharp
public CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Dialogs.FileOpenDialogBuilder CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Dialogs.FileOpenDialogBuilder.WithTitle(string title)
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Shell/Dialogs/FileOpenDialogBuilder.cs:60`.

- `title` (`string`): Title bar text. null uses the Windows default ("Open").

```csharp
internal static class ApiExample
{
    internal static global::System.IDisposable Call(global::CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Dialogs.FileOpenDialogBuilder receiver, global::System.String @title, global::System.IObserver<global::CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Dialogs.FileOpenDialogBuilder> operationObserver)
    {
        return global::CP.ReactiveUI.Primitives.Windows.Operations.WindowsOperation.From(() => receiver.@WithTitle(@title)).Select(value => value).Observe().Subscribe(operationObserver);
    }
}
```
