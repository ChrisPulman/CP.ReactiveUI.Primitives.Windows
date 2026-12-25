<!-- GENERATED PUBLIC API REFERENCE: tools/generate-api-reference.cs -->

<a href="../../README.md">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="../../assets/branding/logo-dark.svg">
    <source media="(prefers-color-scheme: light)" srcset="../../assets/branding/logo-light.svg">
    <img alt="CP.ReactiveUI.Primitives.Windows" src="../../assets/branding/logo-light.svg" height="64">
  </picture>
</a>

# CP.ReactiveUI.Primitives.Windows.Desktop.Input.Mouse.MouseHookEventArgs

Package: `CP.ReactiveUI.Primitives.Windows`. [API index](../api-reference-generated.md).

## Callable members

- [M:CP.ReactiveUI.Primitives.Windows.Desktop.Input.Mouse.MouseHookEventArgs.#ctor](#api-7c911abcd388)
- [M:CP.ReactiveUI.Primitives.Windows.Desktop.Input.Mouse.MouseHookEventArgs.GetEventTime(System.TimeProvider)](#api-de45b4c9f512)
- [P:CP.ReactiveUI.Primitives.Windows.Desktop.Input.Mouse.MouseHookEventArgs.EventTime](#api-5a9dc2f51ed5)
- [P:CP.ReactiveUI.Primitives.Windows.Desktop.Input.Mouse.MouseHookEventArgs.Flags](#api-f69fa811a9ec)
- [P:CP.ReactiveUI.Primitives.Windows.Desktop.Input.Mouse.MouseHookEventArgs.Handled](#api-a5c6fe89708f)
- [P:CP.ReactiveUI.Primitives.Windows.Desktop.Input.Mouse.MouseHookEventArgs.IsInjectedByLowerIntegrityLevelProcess](#api-35e79e726a62)
- [P:CP.ReactiveUI.Primitives.Windows.Desktop.Input.Mouse.MouseHookEventArgs.IsInjectedByProcess](#api-cc872c9abc33)
- [P:CP.ReactiveUI.Primitives.Windows.Desktop.Input.Mouse.MouseHookEventArgs.Point](#api-6d413df66dc5)
- [P:CP.ReactiveUI.Primitives.Windows.Desktop.Input.Mouse.MouseHookEventArgs.TimeStamp](#api-e977dca6f9a3)
- [P:CP.ReactiveUI.Primitives.Windows.Desktop.Input.Mouse.MouseHookEventArgs.WheelDelta](#api-0d91e1ac588a)
- [P:CP.ReactiveUI.Primitives.Windows.Desktop.Input.Mouse.MouseHookEventArgs.WindowsMessage](#api-a359961df4cb)
- [P:CP.ReactiveUI.Primitives.Windows.Desktop.Input.Mouse.MouseHookEventArgs.XButton](#api-d5a3c5b56970)

<a id="api-7c911abcd388"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Desktop.Input.Mouse.MouseHookEventArgs.#ctor`

Creates the default MouseHookEventArgs value.

```csharp
public CP.ReactiveUI.Primitives.Windows.Desktop.Input.Mouse.MouseHookEventArgs.MouseHookEventArgs()
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Input/Mouse/MouseHookEventArgs.cs:14`.

```csharp
internal static class ApiExample
{
    internal static void Call()
    {
        new global::CP.ReactiveUI.Primitives.Windows.Desktop.Input.Mouse.MouseHookEventArgs();
    }
}
```

<a id="api-de45b4c9f512"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Desktop.Input.Mouse.MouseHookEventArgs.GetEventTime(System.TimeProvider)`

Gets the event time using the supplied time provider.

```csharp
public System.DateTimeOffset CP.ReactiveUI.Primitives.Windows.Desktop.Input.Mouse.MouseHookEventArgs.GetEventTime(System.TimeProvider timeProvider)
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Input/Mouse/MouseHookEventArgs.cs:57`.

- `timeProvider` (`System.TimeProvider`): The time provider.

```csharp
internal static class ApiExample
{
    internal static global::System.IDisposable Call(global::CP.ReactiveUI.Primitives.Windows.Desktop.Input.Mouse.MouseHookEventArgs receiver, global::System.TimeProvider @timeProvider, global::System.IObserver<global::System.DateTimeOffset> operationObserver)
    {
        return global::CP.ReactiveUI.Primitives.Windows.Operations.WindowsOperation.From(() => receiver.@GetEventTime(@timeProvider)).Select(value => value).Observe().Subscribe(operationObserver);
    }
}
```

<a id="api-5a9dc2f51ed5"></a>

## `P:CP.ReactiveUI.Primitives.Windows.Desktop.Input.Mouse.MouseHookEventArgs.EventTime`

Gets the DateTimeOffset for this event.

```csharp
public System.DateTimeOffset CP.ReactiveUI.Primitives.Windows.Desktop.Input.Mouse.MouseHookEventArgs.EventTime { get; }
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Input/Mouse/MouseHookEventArgs.cs:44`.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Desktop.Input.Mouse.MouseHookEventArgs receiver)
    {
        _ = receiver.@EventTime;
    }
}
```

<a id="api-f69fa811a9ec"></a>

## `P:CP.ReactiveUI.Primitives.Windows.Desktop.Input.Mouse.MouseHookEventArgs.Flags`

Gets details about the mouse event.

```csharp
public CP.ReactiveUI.Primitives.Windows.Desktop.Input.Enums.ExtendedMouseFlags CP.ReactiveUI.Primitives.Windows.Desktop.Input.Mouse.MouseHookEventArgs.Flags { get; internal set; }
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Input/Mouse/MouseHookEventArgs.cs:38`.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Desktop.Input.Mouse.MouseHookEventArgs receiver)
    {
        _ = receiver.@Flags;
    }
}
```

<a id="api-a5c6fe89708f"></a>

## `P:CP.ReactiveUI.Primitives.Windows.Desktop.Input.Mouse.MouseHookEventArgs.Handled`

Gets or sets set this to true if the event is handled, other event-handlers in the chain will not be called.

```csharp
public bool CP.ReactiveUI.Primitives.Windows.Desktop.Input.Mouse.MouseHookEventArgs.Handled { get; set; }
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Input/Mouse/MouseHookEventArgs.cs:17`.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Desktop.Input.Mouse.MouseHookEventArgs receiver, global::System.Boolean configurableValue)
    {
        receiver.@Handled = configurableValue;
        _ = receiver.@Handled;
    }
}
```

<a id="api-35e79e726a62"></a>

## `P:CP.ReactiveUI.Primitives.Windows.Desktop.Input.Mouse.MouseHookEventArgs.IsInjectedByLowerIntegrityLevelProcess`

Gets a value indicating whether a lower-integrity process injected this event.

```csharp
public bool CP.ReactiveUI.Primitives.Windows.Desktop.Input.Mouse.MouseHookEventArgs.IsInjectedByLowerIntegrityLevelProcess { get; }
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Input/Mouse/MouseHookEventArgs.cs:50`.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Desktop.Input.Mouse.MouseHookEventArgs receiver)
    {
        _ = receiver.@IsInjectedByLowerIntegrityLevelProcess;
    }
}
```

<a id="api-cc872c9abc33"></a>

## `P:CP.ReactiveUI.Primitives.Windows.Desktop.Input.Mouse.MouseHookEventArgs.IsInjectedByProcess`

Gets a value indicating whether another process injected this event.

```csharp
public bool CP.ReactiveUI.Primitives.Windows.Desktop.Input.Mouse.MouseHookEventArgs.IsInjectedByProcess { get; }
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Input/Mouse/MouseHookEventArgs.cs:47`.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Desktop.Input.Mouse.MouseHookEventArgs receiver)
    {
        _ = receiver.@IsInjectedByProcess;
    }
}
```

<a id="api-6d413df66dc5"></a>

## `P:CP.ReactiveUI.Primitives.Windows.Desktop.Input.Mouse.MouseHookEventArgs.Point`

Gets or sets the x- and y-coordinates of the cursor, in per-monitor-aware screen coordinates.

```csharp
public CP.ReactiveUI.Primitives.Windows.Native.Structs.NativePoint CP.ReactiveUI.Primitives.Windows.Desktop.Input.Mouse.MouseHookEventArgs.Point { get; set; }
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Input/Mouse/MouseHookEventArgs.cs:20`.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Desktop.Input.Mouse.MouseHookEventArgs receiver, global::CP.ReactiveUI.Primitives.Windows.Native.Structs.NativePoint configurableValue)
    {
        receiver.@Point = configurableValue;
        _ = receiver.@Point;
    }
}
```

<a id="api-e977dca6f9a3"></a>

## `P:CP.ReactiveUI.Primitives.Windows.Desktop.Input.Mouse.MouseHookEventArgs.TimeStamp`

Gets the timestamp of the event, in milliseconds since Windows started.

```csharp
public uint CP.ReactiveUI.Primitives.Windows.Desktop.Input.Mouse.MouseHookEventArgs.TimeStamp { get; internal set; }
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Input/Mouse/MouseHookEventArgs.cs:41`.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Desktop.Input.Mouse.MouseHookEventArgs receiver)
    {
        _ = receiver.@TimeStamp;
    }
}
```

<a id="api-0d91e1ac588a"></a>

## `P:CP.ReactiveUI.Primitives.Windows.Desktop.Input.Mouse.MouseHookEventArgs.WheelDelta`

Gets the distance of a WM_MOUSEWHEEL or WM_MOUSEHWHEEL message, or zero for another message. One wheel click is 120. A positive value is a rotation away from the user, or to the right.

```csharp
public int CP.ReactiveUI.Primitives.Windows.Desktop.Input.Mouse.MouseHookEventArgs.WheelDelta { get; internal set; }
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Input/Mouse/MouseHookEventArgs.cs:29`.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Desktop.Input.Mouse.MouseHookEventArgs receiver)
    {
        _ = receiver.@WheelDelta;
    }
}
```

<a id="api-a359961df4cb"></a>

## `P:CP.ReactiveUI.Primitives.Windows.Desktop.Input.Mouse.MouseHookEventArgs.WindowsMessage`

Gets or sets the mouse message.

```csharp
public CP.ReactiveUI.Primitives.Windows.Desktop.Messaging.Enumerations.WindowsMessages CP.ReactiveUI.Primitives.Windows.Desktop.Input.Mouse.MouseHookEventArgs.WindowsMessage { get; set; }
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Input/Mouse/MouseHookEventArgs.cs:23`.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Desktop.Input.Mouse.MouseHookEventArgs receiver, global::CP.ReactiveUI.Primitives.Windows.Desktop.Messaging.Enumerations.WindowsMessages configurableValue)
    {
        receiver.@WindowsMessage = configurableValue;
        _ = receiver.@WindowsMessage;
    }
}
```

<a id="api-d5a3c5b56970"></a>

## `P:CP.ReactiveUI.Primitives.Windows.Desktop.Input.Mouse.MouseHookEventArgs.XButton`

Gets the extra button of an X button message, which is F:CP.ReactiveUI.Primitives.Windows.Desktop.Input.Enums.MouseButtons.XButton1 or F:CP.ReactiveUI.Primitives.Windows.Desktop.Input.Enums.MouseButtons.XButton2. The value is F:CP.ReactiveUI.Primitives.Windows.Desktop.Input.Enums.MouseButtons.None for another message.

```csharp
public CP.ReactiveUI.Primitives.Windows.Desktop.Input.Enums.MouseButtons CP.ReactiveUI.Primitives.Windows.Desktop.Input.Mouse.MouseHookEventArgs.XButton { get; internal set; }
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Input/Mouse/MouseHookEventArgs.cs:35`.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Desktop.Input.Mouse.MouseHookEventArgs receiver)
    {
        _ = receiver.@XButton;
    }
}
```
