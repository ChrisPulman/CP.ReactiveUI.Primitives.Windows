<!-- GENERATED PUBLIC API REFERENCE: tools/generate-api-reference.cs -->

<a href="../../README.md">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="../../assets/branding/logo-dark.svg">
    <source media="(prefers-color-scheme: light)" srcset="../../assets/branding/logo-light.svg">
    <img alt="CP.ReactiveUI.Primitives.Windows" src="../../assets/branding/logo-light.svg" height="64">
  </picture>
</a>

# CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.IThermalSensorProvider

Package: `CP.ReactiveUI.Primitives.Windows.Reactive`. [API index](../api-reference-generated.md).

## Callable members

- [M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.IThermalSensorProvider.Capture](#api-0703ae29a564)

<a id="api-0703ae29a564"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.IThermalSensorProvider.Capture`

Captures current vendor sensor readings. Implementations own and manage any native resources.

```csharp
System.Collections.Generic.IReadOnlyList<CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.ThermalSensorSample> CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.IThermalSensorProvider.Capture()
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/SystemMonitoring/IThermalSensorProvider.cs:17`.

```csharp
internal static class ApiExample
{
    internal static global::System.IDisposable Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.IThermalSensorProvider receiver, global::System.IObserver<global::System.Collections.Generic.IReadOnlyList<global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.ThermalSensorSample>> operationObserver)
    {
        return global::CP.ReactiveUI.Primitives.Windows.Operations.WindowsOperation.From(() => receiver.@Capture()).Select(value => value).Observe().Subscribe(operationObserver);
    }
}
```
