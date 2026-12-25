<!-- GENERATED PUBLIC API REFERENCE: tools/generate-api-reference.cs -->

<a href="../../README.md">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="../../assets/branding/logo-dark.svg">
    <source media="(prefers-color-scheme: light)" srcset="../../assets/branding/logo-light.svg">
    <img alt="CP.ReactiveUI.Primitives.Windows" src="../../assets/branding/logo-light.svg" height="64">
  </picture>
</a>

# CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Display.Dpi.Forms.FormsDpiExtensions

Package: `CP.ReactiveUI.Primitives.Windows.Reactive`. [API index](../api-reference-generated.md).

## Callable members

- [M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Display.Dpi.Forms.FormsDpiExtensions.AttachDpiAwareBehavior(System.Windows.Forms.Form)](#api-44019da12104)
- [M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Display.Dpi.Forms.FormsDpiExtensions.AttachDpiHandler(System.Windows.Forms.ContextMenuStrip)](#api-e05f7ead31fe)
- [M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Display.Dpi.Forms.FormsDpiExtensions.AttachDpiHandler(System.Windows.Forms.Form)](#api-bdcf5915130a)
- [M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Display.Dpi.Forms.FormsDpiExtensions.AttachDpiUnawareBehavior(System.Windows.Forms.Form)](#api-898380dded5b)

<a id="api-44019da12104"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Display.Dpi.Forms.FormsDpiExtensions.AttachDpiAwareBehavior(System.Windows.Forms.Form)`

Attach DPI-aware behavior to the specified Form.

```csharp
public static CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Display.Dpi.Forms.DpiAwareFormBehavior CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Display.Dpi.Forms.FormsDpiExtensions.AttachDpiAwareBehavior(System.Windows.Forms.Form form)
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Display/Dpi/Forms/FormsDpiExtensions.cs:78`.

- `form` (`System.Windows.Forms.Form`): The form to attach DPI behavior to.

```csharp
using CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Display.Dpi.Forms;
internal static class ApiExample
{
    internal static global::System.IDisposable Call(global::System.Windows.Forms.Form @form, global::System.IObserver<global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Display.Dpi.Forms.DpiAwareFormBehavior> operationObserver)
    {
        return global::CP.ReactiveUI.Primitives.Windows.Operations.WindowsOperation.From(() => @form.@AttachDpiAwareBehavior()).Select(value => value).Observe().Subscribe(operationObserver);
    }
}
```

<a id="api-e05f7ead31fe"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Display.Dpi.Forms.FormsDpiExtensions.AttachDpiHandler(System.Windows.Forms.ContextMenuStrip)`

Handle DPI changes for the specified ContextMenuStrip. A menu without a handle gets one at once, while the calling thread uses a per-monitor DPI awareness context.

```csharp
public static CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Display.Dpi.DpiHandler CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Display.Dpi.Forms.FormsDpiExtensions.AttachDpiHandler(System.Windows.Forms.ContextMenuStrip contextMenuStrip)
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Display/Dpi/Forms/FormsDpiExtensions.cs:28`.

- `contextMenuStrip` (`System.Windows.Forms.ContextMenuStrip`): The context menu strip to attach DPI behavior to.

```csharp
using CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Display.Dpi.Forms;
internal static class ApiExample
{
    internal static global::System.IDisposable Call(global::System.Windows.Forms.ContextMenuStrip @contextMenuStrip, global::System.IObserver<global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Display.Dpi.DpiHandler> operationObserver)
    {
        return global::CP.ReactiveUI.Primitives.Windows.Operations.WindowsOperation.From(() => @contextMenuStrip.@AttachDpiHandler()).Select(value => value).Observe().Subscribe(operationObserver);
    }
}
```

<a id="api-bdcf5915130a"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Display.Dpi.Forms.FormsDpiExtensions.AttachDpiHandler(System.Windows.Forms.Form)`

Handle DPI changes for the specified Form Using this DOES NOT enable dpi scaling in the non client area, for this you will need to call: DpiHandler.TryEnableNonClientDpiScaling(this.Handle) from the WndProc in the WM_NCCREATE message. A form without a handle gets one at once, while the calling thread uses a per-monitor DPI awareness context. Prefer AttachDpiAwareBehavior, which also enables the scaling of the non client area. The handler follows the form when its handle is recreated and ends when the form is disposed.

```csharp
public static CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Display.Dpi.DpiHandler CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Display.Dpi.Forms.FormsDpiExtensions.AttachDpiHandler(System.Windows.Forms.Form form)
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Display/Dpi/Forms/FormsDpiExtensions.cs:65`.

- `form` (`System.Windows.Forms.Form`): The form to attach DPI behavior to.

```csharp
using CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Display.Dpi.Forms;
internal static class ApiExample
{
    internal static global::System.IDisposable Call(global::System.Windows.Forms.Form @form, global::System.IObserver<global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Display.Dpi.DpiHandler> operationObserver)
    {
        return global::CP.ReactiveUI.Primitives.Windows.Operations.WindowsOperation.From(() => @form.@AttachDpiHandler()).Select(value => value).Observe().Subscribe(operationObserver);
    }
}
```

<a id="api-898380dded5b"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Display.Dpi.Forms.FormsDpiExtensions.AttachDpiUnawareBehavior(System.Windows.Forms.Form)`

Attach DPI-unaware behavior to the specified Form.

```csharp
public static CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Display.Dpi.Forms.DpiUnawareFormBehavior CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Display.Dpi.Forms.FormsDpiExtensions.AttachDpiUnawareBehavior(System.Windows.Forms.Form form)
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Display/Dpi/Forms/FormsDpiExtensions.cs:83`.

- `form` (`System.Windows.Forms.Form`): The form to attach DPI behavior to.

```csharp
using CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Display.Dpi.Forms;
internal static class ApiExample
{
    internal static global::System.IDisposable Call(global::System.Windows.Forms.Form @form, global::System.IObserver<global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Display.Dpi.Forms.DpiUnawareFormBehavior> operationObserver)
    {
        return global::CP.ReactiveUI.Primitives.Windows.Operations.WindowsOperation.From(() => @form.@AttachDpiUnawareBehavior()).Select(value => value).Observe().Subscribe(operationObserver);
    }
}
```
