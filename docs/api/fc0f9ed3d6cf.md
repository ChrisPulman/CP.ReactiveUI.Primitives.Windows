<!-- GENERATED PUBLIC API REFERENCE: tools/generate-api-reference.cs -->

<a href="../../README.md">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="../../assets/branding/logo-dark.svg">
    <source media="(prefers-color-scheme: light)" srcset="../../assets/branding/logo-light.svg">
    <img alt="CP.ReactiveUI.Primitives.Windows" src="../../assets/branding/logo-light.svg" height="64">
  </picture>
</a>

# CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.ShellFileOperationBuilder

Package: `CP.ReactiveUI.Primitives.Windows.Reactive`. [API index](../api-reference-generated.md).

## Callable members

- [M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.ShellFileOperationBuilder.#ctor](#api-f1087cfe8fb3)
- [M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.ShellFileOperationBuilder.Copy(System.String,System.String)](#api-a541437ddccb)
- [M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.ShellFileOperationBuilder.Copy(System.String,System.String,System.String)](#api-4b6af8af3c2d)
- [M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.ShellFileOperationBuilder.Delete(System.String)](#api-5f58dda845f7)
- [M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.ShellFileOperationBuilder.Execute](#api-c787e9199ec5)
- [M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.ShellFileOperationBuilder.Move(System.String,System.String)](#api-9eafd996f489)
- [M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.ShellFileOperationBuilder.Move(System.String,System.String,System.String)](#api-1b875408626f)
- [M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.ShellFileOperationBuilder.Observe](#api-118bac35506c)
- [M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.ShellFileOperationBuilder.Rename(System.String,System.String)](#api-40d0f26c236f)
- [M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.ShellFileOperationBuilder.WithDeleteMode(CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.ShellDeleteMode)](#api-c4d1027906a0)
- [M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.ShellFileOperationBuilder.WithOptions(CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.ShellFileOperationOptions)](#api-c2981fede904)
- [M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.ShellFileOperationBuilder.WithOwner(System.IntPtr)](#api-b00671746aac)
- [M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.ShellFileOperationBuilder.WithOwner(System.IntPtr)](#api-81ca2f21b8f7)
- [M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.ShellFileOperationBuilder.WithoutUserInterface](#api-2ccd020b0bbf)

<a id="api-f1087cfe8fb3"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.ShellFileOperationBuilder.#ctor`

Creates the default ShellFileOperationBuilder value.

```csharp
public CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.ShellFileOperationBuilder.ShellFileOperationBuilder()
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Shell/Files/ShellFileOperationBuilder.cs:23`.

```csharp
internal static class ApiExample
{
    internal static void Call()
    {
        new global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.ShellFileOperationBuilder();
    }
}
```

<a id="api-a541437ddccb"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.ShellFileOperationBuilder.Copy(System.String,System.String)`

Copies a file or folder into a folder.

```csharp
public CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.ShellFileOperationBuilder CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.ShellFileOperationBuilder.Copy(string sourcePath, string destinationDirectory)
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Shell/Files/ShellFileOperationBuilder.cs:51`.

- `sourcePath` (`string`): The file or folder.
- `destinationDirectory` (`string`): The existing folder that gets the copy.

```csharp
internal static class ApiExample
{
    internal static global::System.IDisposable Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.ShellFileOperationBuilder receiver, global::System.String @sourcePath, global::System.String @destinationDirectory, global::System.IObserver<global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.ShellFileOperationBuilder> operationObserver)
    {
        return global::CP.ReactiveUI.Primitives.Windows.Operations.WindowsOperation.From(() => receiver.@Copy(@sourcePath, @destinationDirectory)).Select(value => value).Observe().Subscribe(operationObserver);
    }
}
```

<a id="api-4b6af8af3c2d"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.ShellFileOperationBuilder.Copy(System.String,System.String,System.String)`

Copies a file or folder into a folder under a new name.

```csharp
public CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.ShellFileOperationBuilder CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.ShellFileOperationBuilder.Copy(string sourcePath, string destinationDirectory, string newName)
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Shell/Files/ShellFileOperationBuilder.cs:62`.

- `sourcePath` (`string`): The file or folder.
- `destinationDirectory` (`string`): The existing folder that gets the copy.
- `newName` (`string`): The name of the copy, without a folder.

```csharp
internal static class ApiExample
{
    internal static global::System.IDisposable Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.ShellFileOperationBuilder receiver, global::System.String @sourcePath, global::System.String @destinationDirectory, global::System.String @newName, global::System.IObserver<global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.ShellFileOperationBuilder> operationObserver)
    {
        return global::CP.ReactiveUI.Primitives.Windows.Operations.WindowsOperation.From(() => receiver.@Copy(@sourcePath, @destinationDirectory, @newName)).Select(value => value).Observe().Subscribe(operationObserver);
    }
}
```

<a id="api-5f58dda845f7"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.ShellFileOperationBuilder.Delete(System.String)`

Deletes a file or folder. The delete mode decides whether it goes to the Recycle Bin.

```csharp
public CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.ShellFileOperationBuilder CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.ShellFileOperationBuilder.Delete(string path)
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Shell/Files/ShellFileOperationBuilder.cs:102`.

- `path` (`string`): The file or folder.

```csharp
internal static class ApiExample
{
    internal static global::System.IDisposable Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.ShellFileOperationBuilder receiver, global::System.String @path, global::System.IObserver<global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.ShellFileOperationBuilder> operationObserver)
    {
        return global::CP.ReactiveUI.Primitives.Windows.Operations.WindowsOperation.From(() => receiver.@Delete(@path)).Select(value => value).Observe().Subscribe(operationObserver);
    }
}
```

<a id="api-c787e9199ec5"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.ShellFileOperationBuilder.Execute`

Runs the operation and waits for the end. On a user interface thread the dialogs belong to this thread, and its windows still work. On another thread the operation runs on a temporary thread.

```csharp
public CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.ShellFileOperationResult CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.ShellFileOperationBuilder.Execute()
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Shell/Files/ShellFileOperationBuilder.cs:159`.

```csharp
internal static class ApiExample
{
    internal static global::System.IDisposable Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.ShellFileOperationBuilder receiver, global::System.IObserver<global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.ShellFileOperationResult> operationObserver)
    {
        return global::CP.ReactiveUI.Primitives.Windows.Operations.WindowsOperation.From(() => receiver.@Execute()).Select(value => value).Observe().Subscribe(operationObserver);
    }
}
```

<a id="api-9eafd996f489"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.ShellFileOperationBuilder.Move(System.String,System.String)`

Moves a file or folder into a folder.

```csharp
public CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.ShellFileOperationBuilder CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.ShellFileOperationBuilder.Move(string sourcePath, string destinationDirectory)
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Shell/Files/ShellFileOperationBuilder.cs:72`.

- `sourcePath` (`string`): The file or folder.
- `destinationDirectory` (`string`): The existing folder that gets it.

```csharp
internal static class ApiExample
{
    internal static global::System.IDisposable Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.ShellFileOperationBuilder receiver, global::System.String @sourcePath, global::System.String @destinationDirectory, global::System.IObserver<global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.ShellFileOperationBuilder> operationObserver)
    {
        return global::CP.ReactiveUI.Primitives.Windows.Operations.WindowsOperation.From(() => receiver.@Move(@sourcePath, @destinationDirectory)).Select(value => value).Observe().Subscribe(operationObserver);
    }
}
```

<a id="api-1b875408626f"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.ShellFileOperationBuilder.Move(System.String,System.String,System.String)`

Moves a file or folder into a folder under a new name.

```csharp
public CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.ShellFileOperationBuilder CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.ShellFileOperationBuilder.Move(string sourcePath, string destinationDirectory, string newName)
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Shell/Files/ShellFileOperationBuilder.cs:83`.

- `sourcePath` (`string`): The file or folder.
- `destinationDirectory` (`string`): The existing folder that gets it.
- `newName` (`string`): The new name, without a folder.

```csharp
internal static class ApiExample
{
    internal static global::System.IDisposable Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.ShellFileOperationBuilder receiver, global::System.String @sourcePath, global::System.String @destinationDirectory, global::System.String @newName, global::System.IObserver<global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.ShellFileOperationBuilder> operationObserver)
    {
        return global::CP.ReactiveUI.Primitives.Windows.Operations.WindowsOperation.From(() => receiver.@Move(@sourcePath, @destinationDirectory, @newName)).Select(value => value).Observe().Subscribe(operationObserver);
    }
}
```

<a id="api-118bac35506c"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.ShellFileOperationBuilder.Observe`

Runs the operation once for each subscription and reports its progress. The end of the subscription cancels it. Finished items stay, and Windows can still complete the file that it is copying. A process that ends does not wait for the operation. Later changes of this builder have no effect on the returned stream.

```csharp
public System.IObservable<CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.ShellFileOperationProgress> CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.ShellFileOperationBuilder.Observe()
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Shell/Files/ShellFileOperationBuilder.cs:173`.

```csharp
internal static class ApiExample
{
    internal static global::System.IDisposable Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.ShellFileOperationBuilder receiver, global::System.IObserver<global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.ShellFileOperationProgress> operationObserver)
    {
        return ((global::System.IObservable<global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.ShellFileOperationProgress>)(receiver.@Observe())).Subscribe(operationObserver);
    }
}
```

<a id="api-40d0f26c236f"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.ShellFileOperationBuilder.Rename(System.String,System.String)`

Renames a file or folder.

```csharp
public CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.ShellFileOperationBuilder CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.ShellFileOperationBuilder.Rename(string path, string newName)
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Shell/Files/ShellFileOperationBuilder.cs:93`.

- `path` (`string`): The file or folder.
- `newName` (`string`): The new name, without a folder.

```csharp
internal static class ApiExample
{
    internal static global::System.IDisposable Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.ShellFileOperationBuilder receiver, global::System.String @path, global::System.String @newName, global::System.IObserver<global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.ShellFileOperationBuilder> operationObserver)
    {
        return global::CP.ReactiveUI.Primitives.Windows.Operations.WindowsOperation.From(() => receiver.@Rename(@path, @newName)).Select(value => value).Observe().Subscribe(operationObserver);
    }
}
```

<a id="api-c4d1027906a0"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.ShellFileOperationBuilder.WithDeleteMode(CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.ShellDeleteMode)`

Selects what M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.ShellFileOperationBuilder.Delete(System.String) does. A new builder uses F:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.ShellDeleteMode.RecycleOnly.

```csharp
public CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.ShellFileOperationBuilder CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.ShellFileOperationBuilder.WithDeleteMode(CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.ShellDeleteMode mode)
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Shell/Files/ShellFileOperationBuilder.cs:108`.

- `mode` (`CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.ShellDeleteMode`): The mode for all deletions of this operation.

```csharp
internal static class ApiExample
{
    internal static global::System.IDisposable Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.ShellFileOperationBuilder receiver, global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.ShellDeleteMode @mode, global::System.IObserver<global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.ShellFileOperationBuilder> operationObserver)
    {
        return global::CP.ReactiveUI.Primitives.Windows.Operations.WindowsOperation.From(() => receiver.@WithDeleteMode(@mode)).Select(value => value).Observe().Subscribe(operationObserver);
    }
}
```

<a id="api-c2981fede904"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.ShellFileOperationBuilder.WithOptions(CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.ShellFileOperationOptions)`

Selects the dialogs and rules, and replaces the previous ones. A new builder uses F:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.ShellFileOperationOptions.NoConfirmCreateFolder. In a process without a user, for example a service, Windows shows no dialog and answers every question with Yes, so files in the destination are replaced.

```csharp
public CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.ShellFileOperationBuilder CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.ShellFileOperationBuilder.WithOptions(CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.ShellFileOperationOptions options)
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Shell/Files/ShellFileOperationBuilder.cs:126`.

- `options` (`CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.ShellFileOperationOptions`): The options.

```csharp
internal static class ApiExample
{
    internal static global::System.IDisposable Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.ShellFileOperationBuilder receiver, global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.ShellFileOperationOptions @options, global::System.IObserver<global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.ShellFileOperationBuilder> operationObserver)
    {
        return global::CP.ReactiveUI.Primitives.Windows.Operations.WindowsOperation.From(() => receiver.@WithOptions(@options)).Select(value => value).Observe().Subscribe(operationObserver);
    }
}
```

<a id="api-b00671746aac"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.ShellFileOperationBuilder.WithOwner(System.IntPtr)`

Sets the window that owns the dialogs.

```csharp
public CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.ShellFileOperationBuilder CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.ShellFileOperationBuilder.WithOwner(System.IntPtr ownerHandle)
```

Availability: net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Shell/Files/ShellFileOperationBuilder.cs:145`.

- `ownerHandle` (`System.IntPtr`): The window, or zero.

```csharp
internal static class ApiExample
{
    internal static global::System.IDisposable Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.ShellFileOperationBuilder receiver, global::System.IntPtr @ownerHandle, global::System.IObserver<global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.ShellFileOperationBuilder> operationObserver)
    {
        return global::CP.ReactiveUI.Primitives.Windows.Operations.WindowsOperation.From(() => receiver.@WithOwner(@ownerHandle)).Select(value => value).Observe().Subscribe(operationObserver);
    }
}
```

<a id="api-81ca2f21b8f7"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.ShellFileOperationBuilder.WithOwner(System.IntPtr)`

Sets the window that owns the dialogs.

```csharp
public CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.ShellFileOperationBuilder CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.ShellFileOperationBuilder.WithOwner(nint ownerHandle)
```

Availability: net10.0-windows, net11.0-windows. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Shell/Files/ShellFileOperationBuilder.cs:145`.

- `ownerHandle` (`nint`): The window, or zero.

```csharp
internal static class ApiExample
{
    internal static global::System.IDisposable Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.ShellFileOperationBuilder receiver, nint @ownerHandle, global::System.IObserver<global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.ShellFileOperationBuilder> operationObserver)
    {
        return global::CP.ReactiveUI.Primitives.Windows.Operations.WindowsOperation.From(() => receiver.@WithOwner(@ownerHandle)).Select(value => value).Observe().Subscribe(operationObserver);
    }
}
```

<a id="api-2ccd020b0bbf"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.ShellFileOperationBuilder.WithoutUserInterface`

Shows no window at all and stops at the first error. Files in the destination are replaced without a question. The other options stay.

```csharp
public CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.ShellFileOperationBuilder CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.ShellFileOperationBuilder.WithoutUserInterface()
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Shell/Files/ShellFileOperationBuilder.cs:136`.

```csharp
internal static class ApiExample
{
    internal static global::System.IDisposable Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.ShellFileOperationBuilder receiver, global::System.IObserver<global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.ShellFileOperationBuilder> operationObserver)
    {
        return global::CP.ReactiveUI.Primitives.Windows.Operations.WindowsOperation.From(() => receiver.@WithoutUserInterface()).Select(value => value).Observe().Subscribe(operationObserver);
    }
}
```
