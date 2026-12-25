<!-- GENERATED PUBLIC API REFERENCE: tools/generate-api-reference.cs -->

<a href="../../README.md">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="../../assets/branding/logo-dark.svg">
    <source media="(prefers-color-scheme: light)" srcset="../../assets/branding/logo-light.svg">
    <img alt="CP.ReactiveUI.Primitives.Windows" src="../../assets/branding/logo-light.svg" height="64">
  </picture>
</a>

# CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Pointers.PointerInputFormsExtensions

Package: `CP.ReactiveUI.Primitives.Windows.Reactive`. [API index](../api-reference-generated.md).

## Callable members

- [M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Pointers.PointerInputFormsExtensions.ObservePointerInput(System.Windows.Forms.Control)](#api-e151a778e22e)

<a id="api-e151a778e22e"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Pointers.PointerInputFormsExtensions.ObservePointerInput(System.Windows.Forms.Control)`

Observes the fingers and pens on this control. The control still gets its mouse events.

```csharp
public static System.IObservable<CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Pointers.PointerInput> CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Pointers.PointerInputFormsExtensions.ObservePointerInput(System.Windows.Forms.Control control)
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Input/Pointers/PointerInputFormsExtensions.cs:36`.

- `control` (`System.Windows.Forms.Control`): The control to observe.

```csharp
using CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Pointers;
internal static class ApiExample
{
    internal static global::System.IDisposable Call(global::System.Windows.Forms.Control @control, global::System.IObserver<global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Pointers.PointerInput> operationObserver)
    {
        return ((global::System.IObservable<global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Pointers.PointerInput>)(@control.@ObservePointerInput())).Subscribe(operationObserver);
    }
}
```
