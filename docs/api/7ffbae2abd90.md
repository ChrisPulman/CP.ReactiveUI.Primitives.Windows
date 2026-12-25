<!-- GENERATED PUBLIC API REFERENCE: tools/generate-api-reference.cs -->

<a href="../../README.md">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="../../assets/branding/logo-dark.svg">
    <source media="(prefers-color-scheme: light)" srcset="../../assets/branding/logo-light.svg">
    <img alt="CP.ReactiveUI.Primitives.Windows" src="../../assets/branding/logo-light.svg" height="64">
  </picture>
</a>

# CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.StorageMonitoring

Package: `CP.ReactiveUI.Primitives.Windows`. [API index](../api-reference-generated.md).

## Callable members

- [M:CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.StorageMonitoring.Capture](#api-b67f9be7bbd4)
- [M:CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.StorageMonitoring.CaptureSpace(System.String)](#api-b77709702871)
- [M:CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.StorageMonitoring.Observe(System.TimeSpan)](#api-59ec78bab394)
- [M:CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.StorageMonitoring.ObserveLowSpace(System.String,System.Int64,System.TimeSpan)](#api-6d13bc8ac11a)
- [M:CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.StorageMonitoring.ObserveSpace(System.String,System.TimeSpan)](#api-0e964a87bfc4)

<a id="api-b67f9be7bbd4"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.StorageMonitoring.Capture`

Captures storage state; PDH rate counters may require a second sample.

```csharp
public static CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.StorageSnapshot CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.StorageMonitoring.Capture()
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/SystemMonitoring/StorageMonitoring.cs:22`.

```csharp
internal static class ApiExample
{
    internal static global::System.IDisposable Call(global::System.IObserver<global::CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.StorageSnapshot> operationObserver)
    {
        return global::CP.ReactiveUI.Primitives.Windows.Operations.WindowsOperation.From(() => global::CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.StorageMonitoring.@Capture()).Select(value => value).Observe().Subscribe(operationObserver);
    }
}
```

<a id="api-b77709702871"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.StorageMonitoring.CaptureSpace(System.String)`

Reads the space of the volume that contains a folder. Network folders and folders with their own volume work too.

```csharp
public static CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.StorageSpace CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.StorageMonitoring.CaptureSpace(string directory)
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/SystemMonitoring/StorageMonitoring.cs:42`.

- `directory` (`string`): An existing folder that the current user can read.

```csharp
internal static class ApiExample
{
    internal static global::System.IDisposable Call(global::System.String @directory, global::System.IObserver<global::CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.StorageSpace> operationObserver)
    {
        return global::CP.ReactiveUI.Primitives.Windows.Operations.WindowsOperation.From(() => global::CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.StorageMonitoring.@CaptureSpace(@directory)).Select(value => value).Observe().Subscribe(operationObserver);
    }
}
```

<a id="api-59ec78bab394"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.StorageMonitoring.Observe(System.TimeSpan)`

Observes storage snapshots immediately and at the requested interval.

```csharp
public static System.IObservable<CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.StorageSnapshot> CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.StorageMonitoring.Observe(System.TimeSpan interval)
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/SystemMonitoring/StorageMonitoring.cs:33`.

- `interval` (`System.TimeSpan`): A positive sampling interval.

```csharp
internal static class ApiExample
{
    internal static global::System.IDisposable Call(global::System.TimeSpan @interval, global::System.IObserver<global::CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.StorageSnapshot> operationObserver)
    {
        return ((global::System.IObservable<global::CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.StorageSnapshot>)(global::CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.StorageMonitoring.@Observe(@interval))).Subscribe(operationObserver);
    }
}
```

<a id="api-6d13bc8ac11a"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.StorageMonitoring.ObserveLowSpace(System.String,System.Int64,System.TimeSpan)`

Observes whether the volume that contains a folder is almost full.

```csharp
public static System.IObservable<bool> CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.StorageMonitoring.ObserveLowSpace(string directory, long minimumBytes, System.TimeSpan interval)
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/SystemMonitoring/StorageMonitoring.cs:74`.

- `directory` (`string`): An existing folder that the current user can read.
- `minimumBytes` (`long`): The number of bytes that must be available.
- `interval` (`System.TimeSpan`): The time between two reads.

```csharp
internal static class ApiExample
{
    internal static global::System.IDisposable Call(global::System.String @directory, global::System.Int64 @minimumBytes, global::System.TimeSpan @interval, global::System.IObserver<global::System.Boolean> operationObserver)
    {
        return ((global::System.IObservable<global::System.Boolean>)(global::CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.StorageMonitoring.@ObserveLowSpace(@directory, @minimumBytes, @interval))).Subscribe(operationObserver);
    }
}
```

<a id="api-0e964a87bfc4"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.StorageMonitoring.ObserveSpace(System.String,System.TimeSpan)`

Observes the space of the volume that contains a folder.

```csharp
public static System.IObservable<CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.StorageSpace> CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.StorageMonitoring.ObserveSpace(string directory, System.TimeSpan interval)
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/SystemMonitoring/StorageMonitoring.cs:54`.

- `directory` (`string`): An existing folder that the current user can read.
- `interval` (`System.TimeSpan`): The time between two reads.

```csharp
internal static class ApiExample
{
    internal static global::System.IDisposable Call(global::System.String @directory, global::System.TimeSpan @interval, global::System.IObserver<global::CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.StorageSpace> operationObserver)
    {
        return ((global::System.IObservable<global::CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.StorageSpace>)(global::CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.StorageMonitoring.@ObserveSpace(@directory, @interval))).Subscribe(operationObserver);
    }
}
```
