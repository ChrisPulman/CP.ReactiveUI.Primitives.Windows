<!-- GENERATED PUBLIC API REFERENCE: tools/generate-api-reference.cs -->

<a href="../../README.md">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="../../assets/branding/logo-dark.svg">
    <source media="(prefers-color-scheme: light)" srcset="../../assets/branding/logo-light.svg">
    <img alt="CP.ReactiveUI.Primitives.Windows" src="../../assets/branding/logo-light.svg" height="64">
  </picture>
</a>

# CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Lifecycle.EndSessionMessage

Package: `CP.ReactiveUI.Primitives.Windows.Reactive`. [API index](../api-reference-generated.md).

## Callable members

- [M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Lifecycle.EndSessionMessage.#ctor(CP.ReactiveUI.Primitives.Windows.Desktop.Messaging.Enumerations.WindowsMessages,CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Lifecycle.Enums.EndSessionReasons)](#api-2d4415ea962d)
- [P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Lifecycle.EndSessionMessage.EndSessionReason](#api-2c31885a3207)
- [P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Lifecycle.EndSessionMessage.Handled](#api-3659f0cca4ce)
- [P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Lifecycle.EndSessionMessage.Msg](#api-2e3f5b10451f)
- [P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Lifecycle.EndSessionMessage.Result](#api-f362fbe617d6)

<a id="api-2d4415ea962d"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Lifecycle.EndSessionMessage.#ctor(CP.ReactiveUI.Primitives.Windows.Desktop.Messaging.Enumerations.WindowsMessages,CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Lifecycle.Enums.EndSessionReasons)`

Describes that a Windows session is about to end or ends, and takes the answer of the application. All observers of a stream get the same object.

```csharp
public CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Lifecycle.EndSessionMessage.EndSessionMessage(CP.ReactiveUI.Primitives.Windows.Desktop.Messaging.Enumerations.WindowsMessages msg, CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Lifecycle.Enums.EndSessionReasons endSessionReason)
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Lifecycle/EndSessionMessage.cs:24`.

- `msg` (`CP.ReactiveUI.Primitives.Windows.Desktop.Messaging.Enumerations.WindowsMessages`): The Windows message, which is WM_QUERYENDSESSION or WM_ENDSESSION.
- `endSessionReason` (`CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Lifecycle.Enums.EndSessionReasons`): The reason why the session ends.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Desktop.Messaging.Enumerations.WindowsMessages @msg, global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Lifecycle.Enums.EndSessionReasons @endSessionReason)
    {
        new global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Lifecycle.EndSessionMessage(@msg, @endSessionReason);
    }
}
```

<a id="api-2c31885a3207"></a>

## `P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Lifecycle.EndSessionMessage.EndSessionReason`

Gets the reason why the session ends.

```csharp
public CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Lifecycle.Enums.EndSessionReasons CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Lifecycle.EndSessionMessage.EndSessionReason { get; }
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Lifecycle/EndSessionMessage.cs:33`.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Lifecycle.EndSessionMessage receiver)
    {
        _ = receiver.@EndSessionReason;
    }
}
```

<a id="api-3659f0cca4ce"></a>

## `P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Lifecycle.EndSessionMessage.Handled`

Gets or sets a value indicating whether the system gets P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Lifecycle.EndSessionMessage.Result as the answer to the message. Without it Windows uses its default answer, which lets the session end. A refused WM_QUERYENDSESSION stays handled.

```csharp
public bool CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Lifecycle.EndSessionMessage.Handled { get; set; }
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Lifecycle/EndSessionMessage.cs:39`.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Lifecycle.EndSessionMessage receiver, global::System.Boolean configurableValue)
    {
        receiver.@Handled = configurableValue;
        _ = receiver.@Handled;
    }
}
```

<a id="api-2e3f5b10451f"></a>

## `P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Lifecycle.EndSessionMessage.Msg`

Gets the Windows message.

```csharp
public CP.ReactiveUI.Primitives.Windows.Desktop.Messaging.Enumerations.WindowsMessages CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Lifecycle.EndSessionMessage.Msg { get; }
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Lifecycle/EndSessionMessage.cs:30`.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Lifecycle.EndSessionMessage receiver)
    {
        _ = receiver.@Msg;
    }
}
```

<a id="api-f362fbe617d6"></a>

## `P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Lifecycle.EndSessionMessage.Result`

Gets or sets the answer, which the system gets only when P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Lifecycle.EndSessionMessage.Handled is true. It starts with the default answer of Windows. For WM_QUERYENDSESSION that is one, which lets the session end. Zero refuses, and one refusal is final: a later value is ignored. For WM_ENDSESSION it is zero, and the system ignores the answer.

```csharp
public int CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Lifecycle.EndSessionMessage.Result { get; set; }
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Lifecycle/EndSessionMessage.cs:50`.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Lifecycle.EndSessionMessage receiver, global::System.Int32 configurableValue)
    {
        receiver.@Result = configurableValue;
        _ = receiver.@Result;
    }
}
```
