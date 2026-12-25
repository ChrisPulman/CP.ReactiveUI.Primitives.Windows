<!-- GENERATED PUBLIC API REFERENCE: tools/generate-api-reference.cs -->

<a href="../../README.md">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="../../assets/branding/logo-dark.svg">
    <source media="(prefers-color-scheme: light)" srcset="../../assets/branding/logo-light.svg">
    <img alt="CP.ReactiveUI.Primitives.Windows" src="../../assets/branding/logo-light.svg" height="64">
  </picture>
</a>

# CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.ShellFileOperationResult

Package: `CP.ReactiveUI.Primitives.Windows.Reactive`. [API index](../api-reference-generated.md).

## Callable members

- [M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.ShellFileOperationResult.#ctor](#api-9ae4fa235193)
- [P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.ShellFileOperationResult.HResult](#api-183a6b6f1a28)
- [P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.ShellFileOperationResult.IsSuccess](#api-47a2eefab63c)
- [P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.ShellFileOperationResult.Items](#api-274f4d82c987)
- [P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.ShellFileOperationResult.WasAborted](#api-acb3261a25c5)

<a id="api-9ae4fa235193"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.ShellFileOperationResult.#ctor`

Creates the default ShellFileOperationResult value.

```csharp
public CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.ShellFileOperationResult.ShellFileOperationResult()
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Shell/Files/ShellFileOperationResult.cs:14`.

```csharp
internal static class ApiExample
{
    internal static void Call()
    {
        new global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.ShellFileOperationResult();
    }
}
```

<a id="api-183a6b6f1a28"></a>

## `P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.ShellFileOperationResult.HResult`

Gets the native HRESULT of the whole operation. Negative values are failures.

```csharp
public int CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.ShellFileOperationResult.HResult { get; internal init; }
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Shell/Files/ShellFileOperationResult.cs:23`.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.ShellFileOperationResult receiver)
    {
        _ = receiver.@HResult;
    }
}
```

<a id="api-47a2eefab63c"></a>

## `P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.ShellFileOperationResult.IsSuccess`

Gets a value indicating whether everything was done.

```csharp
public bool CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.ShellFileOperationResult.IsSuccess { get; }
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Shell/Files/ShellFileOperationResult.cs:26`.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.ShellFileOperationResult receiver)
    {
        _ = receiver.@IsSuccess;
    }
}
```

<a id="api-274f4d82c987"></a>

## `P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.ShellFileOperationResult.Items`

Gets the outcome of each item that Windows processed, in order. Items inside copied folders can be listed too.

```csharp
public System.Collections.Generic.IReadOnlyList<CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.ShellFileItemResult> CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.ShellFileOperationResult.Items { get; internal init; }
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Shell/Files/ShellFileOperationResult.cs:17`.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.ShellFileOperationResult receiver)
    {
        _ = receiver.@Items;
    }
}
```

<a id="api-acb3261a25c5"></a>

## `P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.ShellFileOperationResult.WasAborted`

Gets a value indicating whether the user, the application or an error stopped at least one action.

```csharp
public bool CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.ShellFileOperationResult.WasAborted { get; internal init; }
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Shell/Files/ShellFileOperationResult.cs:20`.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.ShellFileOperationResult receiver)
    {
        _ = receiver.@WasAborted;
    }
}
```
