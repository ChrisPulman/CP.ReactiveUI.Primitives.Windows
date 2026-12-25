<!-- GENERATED PUBLIC API REFERENCE: tools/generate-api-reference.cs -->

<a href="../../README.md">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="../../assets/branding/logo-dark.svg">
    <source media="(prefers-color-scheme: light)" srcset="../../assets/branding/logo-light.svg">
    <img alt="CP.ReactiveUI.Primitives.Windows" src="../../assets/branding/logo-light.svg" height="64">
  </picture>
</a>

# CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Notifications.NotificationBalloon

Package: `CP.ReactiveUI.Primitives.Windows.Reactive`. [API index](../api-reference-generated.md).

## Callable members

- [M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Notifications.NotificationBalloon.#ctor(System.String,System.String)](#api-ddfefdc9d7d9)
- [P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Notifications.NotificationBalloon.CustomIcon](#api-22c7a1a711fc)
- [P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Notifications.NotificationBalloon.Icon](#api-ffbb61eca9f7)
- [P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Notifications.NotificationBalloon.IsLargeIcon](#api-1348fd3142e0)
- [P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Notifications.NotificationBalloon.IsRealTime](#api-88ef66e2a902)
- [P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Notifications.NotificationBalloon.IsSilent](#api-2e74dadd1cd9)
- [P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Notifications.NotificationBalloon.RespectsQuietTime](#api-8f91ff97e9ad)
- [P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Notifications.NotificationBalloon.Text](#api-669cb6d89015)
- [P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Notifications.NotificationBalloon.Title](#api-eb669812af4a)

<a id="api-ddfefdc9d7d9"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Notifications.NotificationBalloon.#ctor(System.String,System.String)`

Initializes a new instance of the CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Notifications.NotificationBalloon class.

```csharp
public CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Notifications.NotificationBalloon.NotificationBalloon(string title, string text)
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Shell/Notifications/NotificationBalloon.cs:29`.

- `title` (`string`): The title, which can be empty. Windows shows no icon in a balloon without a title.
- `text` (`string`): The text. It is required, because an empty text removes the balloon.

```csharp
internal static class ApiExample
{
    internal static void Call(global::System.String @title, global::System.String @text)
    {
        new global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Notifications.NotificationBalloon(@title, @text);
    }
}
```

<a id="api-22c7a1a711fc"></a>

## `P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Notifications.NotificationBalloon.CustomIcon`

Gets the icon for F:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Notifications.NotificationBalloonIcon.Custom. The notification icon copies it when it shows the balloon.

```csharp
public CP.ReactiveUI.Primitives.Windows.Native.Shell.SafeHandles.SafeIconHandle? CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Notifications.NotificationBalloon.CustomIcon { get; init; }
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Shell/Notifications/NotificationBalloon.cs:47`.


Configuration: supply this init-only property in an object initializer when creating the containing instance.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Notifications.NotificationBalloon receiver)
    {
        _ = receiver.@CustomIcon;
    }
}
```

<a id="api-ffbb61eca9f7"></a>

## `P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Notifications.NotificationBalloon.Icon`

Gets the icon in the balloon.

```csharp
public CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Notifications.NotificationBalloonIcon CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Notifications.NotificationBalloon.Icon { get; init; }
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Shell/Notifications/NotificationBalloon.cs:44`.


Configuration: supply this init-only property in an object initializer when creating the containing instance.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Notifications.NotificationBalloon receiver)
    {
        _ = receiver.@Icon;
    }
}
```

<a id="api-1348fd3142e0"></a>

## `P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Notifications.NotificationBalloon.IsLargeIcon`

Gets a value indicating whether Windows shows the large size of the icon. A custom icon then has the size SM_CXICON x SM_CYICON, and otherwise SM_CXSMICON x SM_CYSMICON.

```csharp
public bool CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Notifications.NotificationBalloon.IsLargeIcon { get; init; }
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Shell/Notifications/NotificationBalloon.cs:53`.


Configuration: supply this init-only property in an object initializer when creating the containing instance.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Notifications.NotificationBalloon receiver)
    {
        _ = receiver.@IsLargeIcon;
    }
}
```

<a id="api-88ef66e2a902"></a>

## `P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Notifications.NotificationBalloon.IsRealTime`

Gets a value indicating whether the balloon is dropped when it cannot be shown immediately. Use it for information that is soon out of date.

```csharp
public bool CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Notifications.NotificationBalloon.IsRealTime { get; init; }
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Shell/Notifications/NotificationBalloon.cs:59`.


Configuration: supply this init-only property in an object initializer when creating the containing instance.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Notifications.NotificationBalloon receiver)
    {
        _ = receiver.@IsRealTime;
    }
}
```

<a id="api-2e74dadd1cd9"></a>

## `P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Notifications.NotificationBalloon.IsSilent`

Gets a value indicating whether Windows shows the balloon without a sound.

```csharp
public bool CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Notifications.NotificationBalloon.IsSilent { get; init; }
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Shell/Notifications/NotificationBalloon.cs:56`.


Configuration: supply this init-only property in an object initializer when creating the containing instance.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Notifications.NotificationBalloon receiver)
    {
        _ = receiver.@IsSilent;
    }
}
```

<a id="api-8f91ff97e9ad"></a>

## `P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Notifications.NotificationBalloon.RespectsQuietTime`

Gets a value indicating whether Windows does not show the balloon during quiet time, which is the first hour after a user signed in for the first time or after an upgrade of Windows. The initial value is true.

```csharp
public bool CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Notifications.NotificationBalloon.RespectsQuietTime { get; init; }
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Shell/Notifications/NotificationBalloon.cs:65`.


Configuration: supply this init-only property in an object initializer when creating the containing instance.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Notifications.NotificationBalloon receiver)
    {
        _ = receiver.@RespectsQuietTime;
    }
}
```

<a id="api-669cb6d89015"></a>

## `P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Notifications.NotificationBalloon.Text`

Gets the text.

```csharp
public string CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Notifications.NotificationBalloon.Text { get; }
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Shell/Notifications/NotificationBalloon.cs:41`.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Notifications.NotificationBalloon receiver)
    {
        _ = receiver.@Text;
    }
}
```

<a id="api-eb669812af4a"></a>

## `P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Notifications.NotificationBalloon.Title`

Gets the title.

```csharp
public string CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Notifications.NotificationBalloon.Title { get; }
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Shell/Notifications/NotificationBalloon.cs:38`.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Notifications.NotificationBalloon receiver)
    {
        _ = receiver.@Title;
    }
}
```
