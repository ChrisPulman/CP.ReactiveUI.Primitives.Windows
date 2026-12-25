<!-- GENERATED PUBLIC API REFERENCE: tools/generate-api-reference.cs -->

<a href="../../README.md">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="../../assets/branding/logo-dark.svg">
    <source media="(prefers-color-scheme: light)" srcset="../../assets/branding/logo-light.svg">
    <img alt="CP.ReactiveUI.Primitives.Windows" src="../../assets/branding/logo-light.svg" height="64">
  </picture>
</a>

# CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Notifications.UserNotificationMonitor

Package: `CP.ReactiveUI.Primitives.Windows`. [API index](../api-reference-generated.md).

## Callable members

- [M:CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Notifications.UserNotificationMonitor.GetState](#api-6111b1ee454f)
- [M:CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Notifications.UserNotificationMonitor.ObserveState(System.TimeSpan)](#api-d8cc0863f628)
- [M:CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Notifications.UserNotificationMonitor.ObserveState](#api-3e1ed1f57d3c)
- [P:CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Notifications.UserNotificationMonitor.DefaultInterval](#api-515003981723)

<a id="api-6111b1ee454f"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Notifications.UserNotificationMonitor.GetState`

Gets the current state. It needs no window.

```csharp
public static CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Notifications.UserNotificationState CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Notifications.UserNotificationMonitor.GetState()
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Shell/Notifications/UserNotificationMonitor.cs:29`.

```csharp
internal static class ApiExample
{
    internal static global::System.IDisposable Call(global::System.IObserver<global::CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Notifications.UserNotificationState> operationObserver)
    {
        return global::CP.ReactiveUI.Primitives.Windows.Operations.WindowsOperation.From(() => global::CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Notifications.UserNotificationMonitor.@GetState()).Select(value => value).Observe().Subscribe(operationObserver);
    }
}
```

<a id="api-d8cc0863f628"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Notifications.UserNotificationMonitor.ObserveState(System.TimeSpan)`

Observes the state. Windows reports a locked session and the presentation settings immediately, but it does not report a full-screen application. The state is therefore also read again after each interval.

```csharp
public static System.IObservable<CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Notifications.UserNotificationState> CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Notifications.UserNotificationMonitor.ObserveState(System.TimeSpan interval)
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Shell/Notifications/UserNotificationMonitor.cs:52`.

- `interval` (`System.TimeSpan`): The time between two readings.

```csharp
internal static class ApiExample
{
    internal static global::System.IDisposable Call(global::System.TimeSpan @interval, global::System.IObserver<global::CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Notifications.UserNotificationState> operationObserver)
    {
        return ((global::System.IObservable<global::CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Notifications.UserNotificationState>)(global::CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Notifications.UserNotificationMonitor.@ObserveState(@interval))).Subscribe(operationObserver);
    }
}
```

<a id="api-3e1ed1f57d3c"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Notifications.UserNotificationMonitor.ObserveState`

Observes the state, and reads it again after P:CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Notifications.UserNotificationMonitor.DefaultInterval.

```csharp
public static System.IObservable<CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Notifications.UserNotificationState> CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Notifications.UserNotificationMonitor.ObserveState()
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Shell/Notifications/UserNotificationMonitor.cs:39`.

```csharp
internal static class ApiExample
{
    internal static global::System.IDisposable Call(global::System.IObserver<global::CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Notifications.UserNotificationState> operationObserver)
    {
        return ((global::System.IObservable<global::CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Notifications.UserNotificationState>)(global::CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Notifications.UserNotificationMonitor.@ObserveState())).Subscribe(operationObserver);
    }
}
```

<a id="api-515003981723"></a>

## `P:CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Notifications.UserNotificationMonitor.DefaultInterval`

Gets the time between two readings of M:CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Notifications.UserNotificationMonitor.ObserveState, which is five seconds.

```csharp
public static System.TimeSpan CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Notifications.UserNotificationMonitor.DefaultInterval { get; }
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Shell/Notifications/UserNotificationMonitor.cs:25`.

```csharp
internal static class ApiExample
{
    internal static void Call()
    {
        _ = global::CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Notifications.UserNotificationMonitor.@DefaultInterval;
    }
}
```
