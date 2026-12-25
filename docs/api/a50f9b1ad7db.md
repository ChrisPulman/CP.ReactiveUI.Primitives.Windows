<!-- GENERATED PUBLIC API REFERENCE: tools/generate-api-reference.cs -->

<a href="../../README.md">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="../../assets/branding/logo-dark.svg">
    <source media="(prefers-color-scheme: light)" srcset="../../assets/branding/logo-light.svg">
    <img alt="CP.ReactiveUI.Primitives.Windows" src="../../assets/branding/logo-light.svg" height="64">
  </picture>
</a>

# CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.ShellFileItemResult

Package: `CP.ReactiveUI.Primitives.Windows.Reactive`. [API index](../api-reference-generated.md).

## Callable members

- [M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.ShellFileItemResult.#ctor](#api-1d8dfc5dd9cd)
- [P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.ShellFileItemResult.Action](#api-d9064f2a1b45)
- [P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.ShellFileItemResult.HResult](#api-5c65586a46dc)
- [P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.ShellFileItemResult.IsSuccess](#api-ee95415ce7c8)
- [P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.ShellFileItemResult.ResultPath](#api-3374bc45acb2)
- [P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.ShellFileItemResult.SourcePath](#api-cb0afbe7428e)

<a id="api-1d8dfc5dd9cd"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.ShellFileItemResult.#ctor`

Creates the default ShellFileItemResult value.

```csharp
public CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.ShellFileItemResult.ShellFileItemResult()
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Shell/Files/ShellFileItemResult.cs:14`.

```csharp
internal static class ApiExample
{
    internal static void Call()
    {
        new global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.ShellFileItemResult();
    }
}
```

<a id="api-d9064f2a1b45"></a>

## `P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.ShellFileItemResult.Action`

Gets the action.

```csharp
public CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.ShellFileAction CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.ShellFileItemResult.Action { get; internal init; }
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Shell/Files/ShellFileItemResult.cs:20`.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.ShellFileItemResult receiver)
    {
        _ = receiver.@Action;
    }
}
```

<a id="api-5c65586a46dc"></a>

## `P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.ShellFileItemResult.HResult`

Gets the native HRESULT. Negative values are failures.

```csharp
public int CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.ShellFileItemResult.HResult { get; internal init; }
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Shell/Files/ShellFileItemResult.cs:32`.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.ShellFileItemResult receiver)
    {
        _ = receiver.@HResult;
    }
}
```

<a id="api-ee95415ce7c8"></a>

## `P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.ShellFileItemResult.IsSuccess`

Gets a value indicating whether the action was done. It is false after a failure and for a skipped item.

```csharp
public bool CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.ShellFileItemResult.IsSuccess { get; }
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Shell/Files/ShellFileItemResult.cs:35`.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.ShellFileItemResult receiver)
    {
        _ = receiver.@IsSuccess;
    }
}
```

<a id="api-3374bc45acb2"></a>

## `P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.ShellFileItemResult.ResultPath`

Gets the new path, or the path in the Recycle Bin. null when there is none, for example after a failure or a permanent deletion.

```csharp
public string? CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.ShellFileItemResult.ResultPath { get; internal init; }
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Shell/Files/ShellFileItemResult.cs:29`.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.ShellFileItemResult receiver)
    {
        _ = receiver.@ResultPath;
    }
}
```

<a id="api-cb0afbe7428e"></a>

## `P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.ShellFileItemResult.SourcePath`

Gets the path of the item before the action.

```csharp
public string CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.ShellFileItemResult.SourcePath { get; internal init; }
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Shell/Files/ShellFileItemResult.cs:23`.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.ShellFileItemResult receiver)
    {
        _ = receiver.@SourcePath;
    }
}
```
