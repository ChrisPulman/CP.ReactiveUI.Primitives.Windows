<!-- GENERATED PUBLIC API REFERENCE: tools/generate-api-reference.cs -->

<a href="../../README.md">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="../../assets/branding/logo-dark.svg">
    <source media="(prefers-color-scheme: light)" srcset="../../assets/branding/logo-light.svg">
    <img alt="CP.ReactiveUI.Primitives.Windows" src="../../assets/branding/logo-light.svg" height="64">
  </picture>
</a>

# CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Notifications.NotificationMenuItem

Package: `CP.ReactiveUI.Primitives.Windows`. [API index](../api-reference-generated.md).

## Callable members

- [M:CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Notifications.NotificationMenuItem.#ctor(System.String)](#api-65e1c539eb48)
- [P:CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Notifications.NotificationMenuItem.IsChecked](#api-ea0fbef3e2d0)
- [P:CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Notifications.NotificationMenuItem.IsEnabled](#api-26aec850a60b)
- [P:CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Notifications.NotificationMenuItem.Separator](#api-0d8baeef7f2d)
- [P:CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Notifications.NotificationMenuItem.Text](#api-99e525d84fd1)

<a id="api-65e1c539eb48"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Notifications.NotificationMenuItem.#ctor(System.String)`

Initializes a new instance of the CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Notifications.NotificationMenuItem class.

```csharp
public CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Notifications.NotificationMenuItem.NotificationMenuItem(string text)
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Shell/Notifications/NotificationMenuItem.cs:20`.

- `text` (`string`): The text. An ampersand marks the access key, and two ampersands show one.

```csharp
internal static class ApiExample
{
    internal static void Call(global::System.String @text)
    {
        new global::CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Notifications.NotificationMenuItem(@text);
    }
}
```

<a id="api-ea0fbef3e2d0"></a>

## `P:CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Notifications.NotificationMenuItem.IsChecked`

Gets or sets a value indicating whether the item has a check mark.

```csharp
public bool CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Notifications.NotificationMenuItem.IsChecked { get; set; }
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Shell/Notifications/NotificationMenuItem.cs:39`.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Notifications.NotificationMenuItem receiver, global::System.Boolean configurableValue)
    {
        receiver.@IsChecked = configurableValue;
        _ = receiver.@IsChecked;
    }
}
```

<a id="api-26aec850a60b"></a>

## `P:CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Notifications.NotificationMenuItem.IsEnabled`

Gets or sets a value indicating whether the user can choose the item. The initial value is true.

```csharp
public bool CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Notifications.NotificationMenuItem.IsEnabled { get; set; }
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Shell/Notifications/NotificationMenuItem.cs:36`.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Notifications.NotificationMenuItem receiver, global::System.Boolean configurableValue)
    {
        receiver.@IsEnabled = configurableValue;
        _ = receiver.@IsEnabled;
    }
}
```

<a id="api-0d8baeef7f2d"></a>

## `P:CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Notifications.NotificationMenuItem.Separator`

Gets a line that separates groups of items. It can be used more than once.

```csharp
public static CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Notifications.NotificationMenuItem CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Notifications.NotificationMenuItem.Separator { get; }
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Shell/Notifications/NotificationMenuItem.cs:30`.

```csharp
internal static class ApiExample
{
    internal static void Call()
    {
        _ = global::CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Notifications.NotificationMenuItem.@Separator;
    }
}
```

<a id="api-99e525d84fd1"></a>

## `P:CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Notifications.NotificationMenuItem.Text`

Gets the text, which is empty for a separator.

```csharp
public string CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Notifications.NotificationMenuItem.Text { get; }
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Shell/Notifications/NotificationMenuItem.cs:33`.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Notifications.NotificationMenuItem receiver)
    {
        _ = receiver.@Text;
    }
}
```
