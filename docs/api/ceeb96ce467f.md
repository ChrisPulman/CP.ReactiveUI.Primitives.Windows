<!-- GENERATED PUBLIC API REFERENCE: tools/generate-api-reference.cs -->

<a href="../../README.md">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="../../assets/branding/logo-dark.svg">
    <source media="(prefers-color-scheme: light)" srcset="../../assets/branding/logo-light.svg">
    <img alt="CP.ReactiveUI.Primitives.Windows" src="../../assets/branding/logo-light.svg" height="64">
  </picture>
</a>

# CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.CpuTopologyMonitoring

Package: `CP.ReactiveUI.Primitives.Windows`. [API index](../api-reference-generated.md).

## Callable members

- [M:CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.CpuTopologyMonitoring.Capture](#api-129d8deaecbc)

<a id="api-129d8deaecbc"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.CpuTopologyMonitoring.Capture`

Captures all system CPU sets, or an independent unavailable or failed result.

```csharp
public static CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.MonitoringResult<CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.CpuTopologySnapshot> CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.CpuTopologyMonitoring.Capture()
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/SystemMonitoring/CpuTopologyMonitoring.cs:24`.

```csharp
internal static class ApiExample
{
    internal static global::System.IDisposable Call(global::System.IObserver<global::CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.MonitoringResult<global::CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.CpuTopologySnapshot>> operationObserver)
    {
        return global::CP.ReactiveUI.Primitives.Windows.Operations.WindowsOperation.From(() => global::CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.CpuTopologyMonitoring.@Capture()).Select(value => value).Observe().Subscribe(operationObserver);
    }
}
```
