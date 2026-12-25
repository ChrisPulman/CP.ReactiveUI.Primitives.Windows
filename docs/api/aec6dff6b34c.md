<!-- GENERATED PUBLIC API REFERENCE: tools/generate-api-reference.cs -->

<a href="../../README.md">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="../../assets/branding/logo-dark.svg">
    <source media="(prefers-color-scheme: light)" srcset="../../assets/branding/logo-light.svg">
    <img alt="CP.ReactiveUI.Primitives.Windows" src="../../assets/branding/logo-light.svg" height="64">
  </picture>
</a>

# CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Taskbar.JumpListContent

Package: `CP.ReactiveUI.Primitives.Windows.Reactive`. [API index](../api-reference-generated.md).

## Callable members

- [M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Taskbar.JumpListContent.#ctor](#api-d62783048b3c)
- [P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Taskbar.JumpListContent.ApplicationId](#api-2a104e5966ce)
- [P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Taskbar.JumpListContent.Categories](#api-eabd92bdebe3)
- [P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Taskbar.JumpListContent.Documents](#api-e6b0738c387f)
- [P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Taskbar.JumpListContent.Tasks](#api-ce9e556ddf49)

<a id="api-d62783048b3c"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Taskbar.JumpListContent.#ctor`

Creates the default JumpListContent value.

```csharp
public CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Taskbar.JumpListContent.JumpListContent()
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Shell/Taskbar/JumpListContent.cs:14`.

```csharp
internal static class ApiExample
{
    internal static void Call()
    {
        new global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Taskbar.JumpListContent();
    }
}
```

<a id="api-2a104e5966ce"></a>

## `P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Taskbar.JumpListContent.ApplicationId`

Gets the Application User Model ID of the list, or null for the ID of this process.

```csharp
public string? CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Taskbar.JumpListContent.ApplicationId { get; init; }
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Shell/Taskbar/JumpListContent.cs:17`.


Configuration: supply this init-only property in an object initializer when creating the containing instance.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Taskbar.JumpListContent receiver)
    {
        _ = receiver.@ApplicationId;
    }
}
```

<a id="api-eabd92bdebe3"></a>

## `P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Taskbar.JumpListContent.Categories`

Gets the categories of the application from top to bottom.

```csharp
public System.Collections.Generic.IList<CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Taskbar.JumpListCategory> CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Taskbar.JumpListContent.Categories { get; }
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Shell/Taskbar/JumpListContent.cs:23`.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Taskbar.JumpListContent receiver)
    {
        _ = receiver.@Categories;
    }
}
```

<a id="api-e6b0738c387f"></a>

## `P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Taskbar.JumpListContent.Documents`

Gets the documents that Windows collects for this list. It shows only files whose type is registered for the application, and only while the user allows recent documents.

```csharp
public CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Taskbar.JumpListDocuments CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Taskbar.JumpListContent.Documents { get; init; }
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Shell/Taskbar/JumpListContent.cs:29`.


Configuration: supply this init-only property in an object initializer when creating the containing instance.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Taskbar.JumpListContent receiver)
    {
        _ = receiver.@Documents;
    }
}
```

<a id="api-ce9e556ddf49"></a>

## `P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Taskbar.JumpListContent.Tasks`

Gets the tasks from top to bottom. The user cannot remove them.

```csharp
public System.Collections.Generic.IList<CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Taskbar.JumpListItem> CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Taskbar.JumpListContent.Tasks { get; }
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Shell/Taskbar/JumpListContent.cs:20`.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Taskbar.JumpListContent receiver)
    {
        _ = receiver.@Tasks;
    }
}
```
