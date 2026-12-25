<!-- GENERATED PUBLIC API REFERENCE: tools/generate-api-reference.cs -->

<a href="../../README.md">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="../../assets/branding/logo-dark.svg">
    <source media="(prefers-color-scheme: light)" srcset="../../assets/branding/logo-light.svg">
    <img alt="CP.ReactiveUI.Primitives.Windows" src="../../assets/branding/logo-light.svg" height="64">
  </picture>
</a>

# CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Associations.FileTypeAssociation

Package: `CP.ReactiveUI.Primitives.Windows.Reactive`. [API index](../api-reference-generated.md).

## Callable members

- [M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Associations.FileTypeAssociation.#ctor(System.String,System.String,System.String)](#api-10b8cb9e5e99)
- [P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Associations.FileTypeAssociation.Arguments](#api-90a1ed5c8f8f)
- [P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Associations.FileTypeAssociation.Description](#api-99ead092678c)
- [P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Associations.FileTypeAssociation.Extension](#api-9c895c6274f1)
- [P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Associations.FileTypeAssociation.IconLocation](#api-80b6ddd8365c)
- [P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Associations.FileTypeAssociation.ProgramId](#api-3063d3cf137d)

<a id="api-10b8cb9e5e99"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Associations.FileTypeAssociation.#ctor(System.String,System.String,System.String)`

Describes a file type that an application opens.

```csharp
public CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Associations.FileTypeAssociation.FileTypeAssociation(string extension, string programId, string description)
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Shell/Associations/FileTypeAssociation.cs:29`.

- `extension` (`string`): The file name extension with its period, for example .contoso. It has no second period, because Windows uses only the part of a file name after the last one.
- `programId` (`string`): The programmatic identifier of the file type, for example Contoso.Document.1. It must be unique on every computer, because Windows uses it as the name of a registry key.
- `description` (`string`): The name of the file type that Explorer shows, for example Contoso Document.

```csharp
internal static class ApiExample
{
    internal static void Call(global::System.String @extension, global::System.String @programId, global::System.String @description)
    {
        new global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Associations.FileTypeAssociation(@extension, @programId, @description);
    }
}
```

<a id="api-90a1ed5c8f8f"></a>

## `P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Associations.FileTypeAssociation.Arguments`

Gets the arguments of the program. Windows replaces %1 with the path of the file. The default is %1 alone. Each argument is written in quotation marks.

```csharp
public System.Collections.Generic.IReadOnlyList<string> CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Associations.FileTypeAssociation.Arguments { get; init; }
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Shell/Associations/FileTypeAssociation.cs:57`.


Configuration: supply this init-only property in an object initializer when creating the containing instance.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Associations.FileTypeAssociation receiver)
    {
        _ = receiver.@Arguments;
    }
}
```

<a id="api-99ead092678c"></a>

## `P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Associations.FileTypeAssociation.Description`

Gets the name of the file type.

```csharp
public string CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Associations.FileTypeAssociation.Description { get; }
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Shell/Associations/FileTypeAssociation.cs:38`.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Associations.FileTypeAssociation receiver)
    {
        _ = receiver.@Description;
    }
}
```

<a id="api-9c895c6274f1"></a>

## `P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Associations.FileTypeAssociation.Extension`

Gets the file name extension with its period.

```csharp
public string CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Associations.FileTypeAssociation.Extension { get; }
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Shell/Associations/FileTypeAssociation.cs:32`.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Associations.FileTypeAssociation receiver)
    {
        _ = receiver.@Extension;
    }
}
```

<a id="api-80b6ddd8365c"></a>

## `P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Associations.FileTypeAssociation.IconLocation`

Gets the icon as a path, and an index after a comma, for example C:\Contoso\Editor.exe,1. null means the first icon of the program.

```csharp
public string? CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Associations.FileTypeAssociation.IconLocation { get; init; }
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Shell/Associations/FileTypeAssociation.cs:45`.


Configuration: supply this init-only property in an object initializer when creating the containing instance.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Associations.FileTypeAssociation receiver)
    {
        _ = receiver.@IconLocation;
    }
}
```

<a id="api-3063d3cf137d"></a>

## `P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Associations.FileTypeAssociation.ProgramId`

Gets the programmatic identifier of the file type.

```csharp
public string CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Associations.FileTypeAssociation.ProgramId { get; }
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Shell/Associations/FileTypeAssociation.cs:35`.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Associations.FileTypeAssociation receiver)
    {
        _ = receiver.@ProgramId;
    }
}
```
