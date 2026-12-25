<!-- GENERATED PUBLIC API REFERENCE: tools/generate-api-reference.cs -->

<a href="../../README.md">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="../../assets/branding/logo-dark.svg">
    <source media="(prefers-color-scheme: light)" srcset="../../assets/branding/logo-light.svg">
    <img alt="CP.ReactiveUI.Primitives.Windows" src="../../assets/branding/logo-light.svg" height="64">
  </picture>
</a>

# CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.ShellChange

Package: `CP.ReactiveUI.Primitives.Windows.Reactive`. [API index](../api-reference-generated.md).

## Callable members

- [P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.ShellChange.Kind](#api-4c2b90c68db2)
- [P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.ShellChange.Path](#api-c64b714413f5)
- [P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.ShellChange.PreviousPath](#api-21ec4ed60d91)

<a id="api-4c2b90c68db2"></a>

## `P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.ShellChange.Kind`

Gets what changed.

```csharp
public CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.ShellChangeKinds CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.ShellChange.Kind { get; internal init; }
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Shell/Files/ShellChange.cs:23`.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.ShellChange receiver)
    {
        _ = receiver.@Kind;
    }
}
```

<a id="api-c64b714413f5"></a>

## `P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.ShellChange.Path`

Gets the item: a path, or a name that starts with :: for an item that is not in the file system. After a rename it is the new path. It is null when Windows names no item, which is always so for F:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.ShellChangeKinds.ImageChanged, F:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.ShellChangeKinds.FreeSpaceChanged and F:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.ShellChangeKinds.AssociationsChanged.

```csharp
public string? CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.ShellChange.Path { get; internal init; }
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Shell/Files/ShellChange.cs:30`.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.ShellChange receiver)
    {
        _ = receiver.@Path;
    }
}
```

<a id="api-21ec4ed60d91"></a>

## `P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.ShellChange.PreviousPath`

Gets the path before a rename; otherwise null.

```csharp
public string? CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.ShellChange.PreviousPath { get; internal init; }
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Shell/Files/ShellChange.cs:33`.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.ShellChange receiver)
    {
        _ = receiver.@PreviousPath;
    }
}
```
