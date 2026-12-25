<!-- GENERATED PUBLIC API REFERENCE: tools/generate-api-reference.cs -->

<a href="../../README.md">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="../../assets/branding/logo-dark.svg">
    <source media="(prefers-color-scheme: light)" srcset="../../assets/branding/logo-light.svg">
    <img alt="CP.ReactiveUI.Primitives.Windows" src="../../assets/branding/logo-light.svg" height="64">
  </picture>
</a>

# CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.WindowsManagement

Package: `CP.ReactiveUI.Primitives.Windows.Reactive`. [API index](../api-reference-generated.md).

## Callable members

- [M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.WindowsManagement.ObserveChanges(System.String,System.String)](#api-4ea28c83614c)
- [M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.WindowsManagement.Query(System.String,System.String)](#api-19b7a71900d6)
- [M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.WindowsManagement.Query(System.String,System.String,System.TimeSpan)](#api-c79731b28f9e)

<a id="api-4ea28c83614c"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.WindowsManagement.ObserveChanges(System.String,System.String)`

Observes provider events such as process, service, or device lifecycle changes using an event WQL query.

```csharp
public static System.IObservable<CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.WmiRow> CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.WindowsManagement.ObserveChanges(string namespacePath, string wql)
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/SystemMonitoring/WindowsManagement.cs:53`.

- `namespacePath` (`string`): The local provider namespace.
- `wql` (`string`): An event SELECT query, including WITHIN when required by its event class.

```csharp
internal static class ApiExample
{
    internal static global::System.IDisposable Call(global::System.String @namespacePath, global::System.String @wql, global::System.IObserver<global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.WmiRow> operationObserver)
    {
        return ((global::System.IObservable<global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.WmiRow>)(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.WindowsManagement.@ObserveChanges(@namespacePath, @wql))).Subscribe(operationObserver);
    }
}
```

<a id="api-19b7a71900d6"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.WindowsManagement.Query(System.String,System.String)`

Runs a query with a ten second completion timeout.

```csharp
public static CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.WmiQueryResult CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.WindowsManagement.Query(string namespacePath, string wql)
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/SystemMonitoring/WindowsManagement.cs:32`.

- `namespacePath` (`string`): A local WMI root namespace.
- `wql` (`string`): The read-only SELECT query.

```csharp
internal static class ApiExample
{
    internal static global::System.IDisposable Call(global::System.String @namespacePath, global::System.String @wql, global::System.IObserver<global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.WmiQueryResult> operationObserver)
    {
        return global::CP.ReactiveUI.Primitives.Windows.Operations.WindowsOperation.From(() => global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.WindowsManagement.@Query(@namespacePath, @wql)).Select(value => value).Observe().Subscribe(operationObserver);
    }
}
```

<a id="api-c79731b28f9e"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.WindowsManagement.Query(System.String,System.String,System.TimeSpan)`

Runs a query and cancels its enumeration when its completion timeout expires.

```csharp
public static CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.WmiQueryResult CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.WindowsManagement.Query(string namespacePath, string wql, System.TimeSpan timeout)
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/SystemMonitoring/WindowsManagement.cs:42`.

- `namespacePath` (`string`): A local WMI namespace, such as root\\cimv2.
- `wql` (`string`): The SELECT query. Methods and provider writes are not invoked.
- `timeout` (`System.TimeSpan`): A positive completion timeout of at most five minutes.

```csharp
internal static class ApiExample
{
    internal static global::System.IDisposable Call(global::System.String @namespacePath, global::System.String @wql, global::System.TimeSpan @timeout, global::System.IObserver<global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.WmiQueryResult> operationObserver)
    {
        return global::CP.ReactiveUI.Primitives.Windows.Operations.WindowsOperation.From(() => global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.WindowsManagement.@Query(@namespacePath, @wql, @timeout)).Select(value => value).Observe().Subscribe(operationObserver);
    }
}
```
