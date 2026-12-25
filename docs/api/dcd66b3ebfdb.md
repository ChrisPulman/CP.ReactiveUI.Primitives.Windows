<!-- GENERATED PUBLIC API REFERENCE: tools/generate-api-reference.cs -->

<a href="../../README.md">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="../../assets/branding/logo-dark.svg">
    <source media="(prefers-color-scheme: light)" srcset="../../assets/branding/logo-light.svg">
    <img alt="CP.ReactiveUI.Primitives.Windows" src="../../assets/branding/logo-light.svg" height="64">
  </picture>
</a>

# CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files.ShellFileOperationBuilder

Package: `CP.ReactiveUI.Primitives.Windows`. [API index](../api-reference-generated.md).

## Callable members

- [M:CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files.ShellFileOperationBuilder.#ctor](#api-0f6e69aea526)
- [M:CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files.ShellFileOperationBuilder.Copy(System.String,System.String)](#api-8bf60cbd975e)
- [M:CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files.ShellFileOperationBuilder.Copy(System.String,System.String,System.String)](#api-5095abe6b533)
- [M:CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files.ShellFileOperationBuilder.Delete(System.String)](#api-c794dc17e43b)
- [M:CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files.ShellFileOperationBuilder.Execute](#api-017167f47be0)
- [M:CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files.ShellFileOperationBuilder.Move(System.String,System.String)](#api-6fa2b4070727)
- [M:CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files.ShellFileOperationBuilder.Move(System.String,System.String,System.String)](#api-1f16d2f065e7)
- [M:CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files.ShellFileOperationBuilder.Observe](#api-d929e3389be2)
- [M:CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files.ShellFileOperationBuilder.Rename(System.String,System.String)](#api-20f9f2f89461)
- [M:CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files.ShellFileOperationBuilder.WithDeleteMode(CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files.ShellDeleteMode)](#api-78decc7a357c)
- [M:CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files.ShellFileOperationBuilder.WithOptions(CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files.ShellFileOperationOptions)](#api-a947e3abe9f3)
- [M:CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files.ShellFileOperationBuilder.WithOwner(System.IntPtr)](#api-81fc940ebe1b)
- [M:CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files.ShellFileOperationBuilder.WithOwner(System.IntPtr)](#api-528d49a62c1d)
- [M:CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files.ShellFileOperationBuilder.WithoutUserInterface](#api-2e6b5f9616a4)

<a id="api-0f6e69aea526"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files.ShellFileOperationBuilder.#ctor`

Creates the default ShellFileOperationBuilder value.

```csharp
public CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files.ShellFileOperationBuilder.ShellFileOperationBuilder()
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Shell/Files/ShellFileOperationBuilder.cs:23`.

```csharp
internal static class ApiExample
{
    internal static void Call()
    {
        new global::CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files.ShellFileOperationBuilder();
    }
}
```

<a id="api-8bf60cbd975e"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files.ShellFileOperationBuilder.Copy(System.String,System.String)`

Copies a file or folder into a folder.

```csharp
public CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files.ShellFileOperationBuilder CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files.ShellFileOperationBuilder.Copy(string sourcePath, string destinationDirectory)
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Shell/Files/ShellFileOperationBuilder.cs:51`.

- `sourcePath` (`string`): The file or folder.
- `destinationDirectory` (`string`): The existing folder that gets the copy.

```csharp
internal static class ApiExample
{
    internal static global::System.IDisposable Call(global::CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files.ShellFileOperationBuilder receiver, global::System.String @sourcePath, global::System.String @destinationDirectory, global::System.IObserver<global::CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files.ShellFileOperationBuilder> operationObserver)
    {
        return global::CP.ReactiveUI.Primitives.Windows.Operations.WindowsOperation.From(() => receiver.@Copy(@sourcePath, @destinationDirectory)).Select(value => value).Observe().Subscribe(operationObserver);
    }
}
```

<a id="api-5095abe6b533"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files.ShellFileOperationBuilder.Copy(System.String,System.String,System.String)`

Copies a file or folder into a folder under a new name.

```csharp
public CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files.ShellFileOperationBuilder CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files.ShellFileOperationBuilder.Copy(string sourcePath, string destinationDirectory, string newName)
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Shell/Files/ShellFileOperationBuilder.cs:62`.

- `sourcePath` (`string`): The file or folder.
- `destinationDirectory` (`string`): The existing folder that gets the copy.
- `newName` (`string`): The name of the copy, without a folder.

```csharp
internal static class ApiExample
{
    internal static global::System.IDisposable Call(global::CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files.ShellFileOperationBuilder receiver, global::System.String @sourcePath, global::System.String @destinationDirectory, global::System.String @newName, global::System.IObserver<global::CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files.ShellFileOperationBuilder> operationObserver)
    {
        return global::CP.ReactiveUI.Primitives.Windows.Operations.WindowsOperation.From(() => receiver.@Copy(@sourcePath, @destinationDirectory, @newName)).Select(value => value).Observe().Subscribe(operationObserver);
    }
}
```

<a id="api-c794dc17e43b"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files.ShellFileOperationBuilder.Delete(System.String)`

Deletes a file or folder. The delete mode decides whether it goes to the Recycle Bin.

```csharp
public CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files.ShellFileOperationBuilder CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files.ShellFileOperationBuilder.Delete(string path)
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Shell/Files/ShellFileOperationBuilder.cs:102`.

- `path` (`string`): The file or folder.

```csharp
internal static class ApiExample
{
    internal static global::System.IDisposable Call(global::CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files.ShellFileOperationBuilder receiver, global::System.String @path, global::System.IObserver<global::CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files.ShellFileOperationBuilder> operationObserver)
    {
        return global::CP.ReactiveUI.Primitives.Windows.Operations.WindowsOperation.From(() => receiver.@Delete(@path)).Select(value => value).Observe().Subscribe(operationObserver);
    }
}
```

<a id="api-017167f47be0"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files.ShellFileOperationBuilder.Execute`

Runs the operation and waits for the end. On a user interface thread the dialogs belong to this thread, and its windows still work. On another thread the operation runs on a temporary thread.

```csharp
public CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files.ShellFileOperationResult CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files.ShellFileOperationBuilder.Execute()
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Shell/Files/ShellFileOperationBuilder.cs:159`.

```csharp
internal static class ApiExample
{
    internal static global::System.IDisposable Call(global::CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files.ShellFileOperationBuilder receiver, global::System.IObserver<global::CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files.ShellFileOperationResult> operationObserver)
    {
        return global::CP.ReactiveUI.Primitives.Windows.Operations.WindowsOperation.From(() => receiver.@Execute()).Select(value => value).Observe().Subscribe(operationObserver);
    }
}
```

<a id="api-6fa2b4070727"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files.ShellFileOperationBuilder.Move(System.String,System.String)`

Moves a file or folder into a folder.

```csharp
public CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files.ShellFileOperationBuilder CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files.ShellFileOperationBuilder.Move(string sourcePath, string destinationDirectory)
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Shell/Files/ShellFileOperationBuilder.cs:72`.

- `sourcePath` (`string`): The file or folder.
- `destinationDirectory` (`string`): The existing folder that gets it.

```csharp
internal static class ApiExample
{
    internal static global::System.IDisposable Call(global::CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files.ShellFileOperationBuilder receiver, global::System.String @sourcePath, global::System.String @destinationDirectory, global::System.IObserver<global::CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files.ShellFileOperationBuilder> operationObserver)
    {
        return global::CP.ReactiveUI.Primitives.Windows.Operations.WindowsOperation.From(() => receiver.@Move(@sourcePath, @destinationDirectory)).Select(value => value).Observe().Subscribe(operationObserver);
    }
}
```

<a id="api-1f16d2f065e7"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files.ShellFileOperationBuilder.Move(System.String,System.String,System.String)`

Moves a file or folder into a folder under a new name.

```csharp
public CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files.ShellFileOperationBuilder CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files.ShellFileOperationBuilder.Move(string sourcePath, string destinationDirectory, string newName)
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Shell/Files/ShellFileOperationBuilder.cs:83`.

- `sourcePath` (`string`): The file or folder.
- `destinationDirectory` (`string`): The existing folder that gets it.
- `newName` (`string`): The new name, without a folder.

```csharp
internal static class ApiExample
{
    internal static global::System.IDisposable Call(global::CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files.ShellFileOperationBuilder receiver, global::System.String @sourcePath, global::System.String @destinationDirectory, global::System.String @newName, global::System.IObserver<global::CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files.ShellFileOperationBuilder> operationObserver)
    {
        return global::CP.ReactiveUI.Primitives.Windows.Operations.WindowsOperation.From(() => receiver.@Move(@sourcePath, @destinationDirectory, @newName)).Select(value => value).Observe().Subscribe(operationObserver);
    }
}
```

<a id="api-d929e3389be2"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files.ShellFileOperationBuilder.Observe`

Runs the operation once for each subscription and reports its progress. The end of the subscription cancels it. Finished items stay, and Windows can still complete the file that it is copying. A process that ends does not wait for the operation. Later changes of this builder have no effect on the returned stream.

```csharp
public System.IObservable<CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files.ShellFileOperationProgress> CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files.ShellFileOperationBuilder.Observe()
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Shell/Files/ShellFileOperationBuilder.cs:173`.

```csharp
internal static class ApiExample
{
    internal static global::System.IDisposable Call(global::CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files.ShellFileOperationBuilder receiver, global::System.IObserver<global::CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files.ShellFileOperationProgress> operationObserver)
    {
        return ((global::System.IObservable<global::CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files.ShellFileOperationProgress>)(receiver.@Observe())).Subscribe(operationObserver);
    }
}
```

<a id="api-20f9f2f89461"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files.ShellFileOperationBuilder.Rename(System.String,System.String)`

Renames a file or folder.

```csharp
public CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files.ShellFileOperationBuilder CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files.ShellFileOperationBuilder.Rename(string path, string newName)
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Shell/Files/ShellFileOperationBuilder.cs:93`.

- `path` (`string`): The file or folder.
- `newName` (`string`): The new name, without a folder.

```csharp
internal static class ApiExample
{
    internal static global::System.IDisposable Call(global::CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files.ShellFileOperationBuilder receiver, global::System.String @path, global::System.String @newName, global::System.IObserver<global::CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files.ShellFileOperationBuilder> operationObserver)
    {
        return global::CP.ReactiveUI.Primitives.Windows.Operations.WindowsOperation.From(() => receiver.@Rename(@path, @newName)).Select(value => value).Observe().Subscribe(operationObserver);
    }
}
```

<a id="api-78decc7a357c"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files.ShellFileOperationBuilder.WithDeleteMode(CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files.ShellDeleteMode)`

Selects what M:CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files.ShellFileOperationBuilder.Delete(System.String) does. A new builder uses F:CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files.ShellDeleteMode.RecycleOnly.

```csharp
public CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files.ShellFileOperationBuilder CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files.ShellFileOperationBuilder.WithDeleteMode(CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files.ShellDeleteMode mode)
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Shell/Files/ShellFileOperationBuilder.cs:108`.

- `mode` (`CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files.ShellDeleteMode`): The mode for all deletions of this operation.

```csharp
internal static class ApiExample
{
    internal static global::System.IDisposable Call(global::CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files.ShellFileOperationBuilder receiver, global::CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files.ShellDeleteMode @mode, global::System.IObserver<global::CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files.ShellFileOperationBuilder> operationObserver)
    {
        return global::CP.ReactiveUI.Primitives.Windows.Operations.WindowsOperation.From(() => receiver.@WithDeleteMode(@mode)).Select(value => value).Observe().Subscribe(operationObserver);
    }
}
```

<a id="api-a947e3abe9f3"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files.ShellFileOperationBuilder.WithOptions(CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files.ShellFileOperationOptions)`

Selects the dialogs and rules, and replaces the previous ones. A new builder uses F:CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files.ShellFileOperationOptions.NoConfirmCreateFolder. In a process without a user, for example a service, Windows shows no dialog and answers every question with Yes, so files in the destination are replaced.

```csharp
public CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files.ShellFileOperationBuilder CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files.ShellFileOperationBuilder.WithOptions(CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files.ShellFileOperationOptions options)
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Shell/Files/ShellFileOperationBuilder.cs:126`.

- `options` (`CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files.ShellFileOperationOptions`): The options.

```csharp
internal static class ApiExample
{
    internal static global::System.IDisposable Call(global::CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files.ShellFileOperationBuilder receiver, global::CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files.ShellFileOperationOptions @options, global::System.IObserver<global::CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files.ShellFileOperationBuilder> operationObserver)
    {
        return global::CP.ReactiveUI.Primitives.Windows.Operations.WindowsOperation.From(() => receiver.@WithOptions(@options)).Select(value => value).Observe().Subscribe(operationObserver);
    }
}
```

<a id="api-81fc940ebe1b"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files.ShellFileOperationBuilder.WithOwner(System.IntPtr)`

Sets the window that owns the dialogs.

```csharp
public CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files.ShellFileOperationBuilder CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files.ShellFileOperationBuilder.WithOwner(System.IntPtr ownerHandle)
```

Availability: net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Shell/Files/ShellFileOperationBuilder.cs:145`.

- `ownerHandle` (`System.IntPtr`): The window, or zero.

```csharp
internal static class ApiExample
{
    internal static global::System.IDisposable Call(global::CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files.ShellFileOperationBuilder receiver, global::System.IntPtr @ownerHandle, global::System.IObserver<global::CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files.ShellFileOperationBuilder> operationObserver)
    {
        return global::CP.ReactiveUI.Primitives.Windows.Operations.WindowsOperation.From(() => receiver.@WithOwner(@ownerHandle)).Select(value => value).Observe().Subscribe(operationObserver);
    }
}
```

<a id="api-528d49a62c1d"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files.ShellFileOperationBuilder.WithOwner(System.IntPtr)`

Sets the window that owns the dialogs.

```csharp
public CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files.ShellFileOperationBuilder CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files.ShellFileOperationBuilder.WithOwner(nint ownerHandle)
```

Availability: net10.0-windows, net11.0-windows. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Shell/Files/ShellFileOperationBuilder.cs:145`.

- `ownerHandle` (`nint`): The window, or zero.

```csharp
internal static class ApiExample
{
    internal static global::System.IDisposable Call(global::CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files.ShellFileOperationBuilder receiver, nint @ownerHandle, global::System.IObserver<global::CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files.ShellFileOperationBuilder> operationObserver)
    {
        return global::CP.ReactiveUI.Primitives.Windows.Operations.WindowsOperation.From(() => receiver.@WithOwner(@ownerHandle)).Select(value => value).Observe().Subscribe(operationObserver);
    }
}
```

<a id="api-2e6b5f9616a4"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files.ShellFileOperationBuilder.WithoutUserInterface`

Shows no window at all and stops at the first error. Files in the destination are replaced without a question. The other options stay.

```csharp
public CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files.ShellFileOperationBuilder CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files.ShellFileOperationBuilder.WithoutUserInterface()
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Shell/Files/ShellFileOperationBuilder.cs:136`.

```csharp
internal static class ApiExample
{
    internal static global::System.IDisposable Call(global::CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files.ShellFileOperationBuilder receiver, global::System.IObserver<global::CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files.ShellFileOperationBuilder> operationObserver)
    {
        return global::CP.ReactiveUI.Primitives.Windows.Operations.WindowsOperation.From(() => receiver.@WithoutUserInterface()).Select(value => value).Observe().Subscribe(operationObserver);
    }
}
```
