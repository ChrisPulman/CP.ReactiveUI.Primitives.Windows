<!-- GENERATED PUBLIC API REFERENCE: tools/generate-api-reference.cs -->

<a href="../../README.md">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="../../assets/branding/logo-dark.svg">
    <source media="(prefers-color-scheme: light)" srcset="../../assets/branding/logo-light.svg">
    <img alt="CP.ReactiveUI.Primitives.Windows" src="../../assets/branding/logo-light.svg" height="64">
  </picture>
</a>

# CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Taskbar.TaskbarButtonWindowsExtensions

Package: `CP.ReactiveUI.Primitives.Windows`. [API index](../api-reference-generated.md).

## Callable members

- [M:CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Taskbar.TaskbarButtonWindowsExtensions.CreateTaskbarButton(System.Windows.Window)](#api-3d7efffa7aa6)

<a id="api-3d7efffa7aa6"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Taskbar.TaskbarButtonWindowsExtensions.CreateTaskbarButton(System.Windows.Window)`

Creates the controller for the taskbar button of the window. Call it on the thread of the window.

```csharp
public static CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Taskbar.TaskbarButton CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Taskbar.TaskbarButtonWindowsExtensions.CreateTaskbarButton(System.Windows.Window window)
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Shell/Taskbar/TaskbarButtonWindowsExtensions.cs:25`.

- `window` (`System.Windows.Window`): The window.

```csharp
using CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Taskbar;
internal static class ApiExample
{
    internal static global::System.IDisposable Call(global::System.Windows.Window @window, global::System.IObserver<global::CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Taskbar.TaskbarButton> operationObserver)
    {
        return global::CP.ReactiveUI.Primitives.Windows.Operations.WindowsOperation.From(() => @window.@CreateTaskbarButton()).Select(value => value).Observe().Subscribe(operationObserver);
    }
}
```
