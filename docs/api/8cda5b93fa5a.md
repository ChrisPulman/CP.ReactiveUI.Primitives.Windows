<!-- GENERATED PUBLIC API REFERENCE: tools/generate-api-reference.cs -->

<a href="../../README.md">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="../../assets/branding/logo-dark.svg">
    <source media="(prefers-color-scheme: light)" srcset="../../assets/branding/logo-light.svg">
    <img alt="CP.ReactiveUI.Primitives.Windows" src="../../assets/branding/logo-light.svg" height="64">
  </picture>
</a>

# CP.ReactiveUI.Primitives.Windows.Desktop.Display.Dpi.Forms.DpiAwareFormBehavior

Package: `CP.ReactiveUI.Primitives.Windows`. [API index](../api-reference-generated.md).

## Callable members

- [M:CP.ReactiveUI.Primitives.Windows.Desktop.Display.Dpi.Forms.DpiAwareFormBehavior.#ctor(System.Windows.Forms.Form)](#api-3dd62558f9f7)
- [M:CP.ReactiveUI.Primitives.Windows.Desktop.Display.Dpi.Forms.DpiAwareFormBehavior.Dispose](#api-3f3a67b96c1e)
- [M:CP.ReactiveUI.Primitives.Windows.Desktop.Display.Dpi.Forms.DpiAwareFormBehavior.EnsureHandleCreated](#api-ee77d16412d9)
- [P:CP.ReactiveUI.Primitives.Windows.Desktop.Display.Dpi.Forms.DpiAwareFormBehavior.DpiHandler](#api-54ac93959a47)

<a id="api-3dd62558f9f7"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Desktop.Display.Dpi.Forms.DpiAwareFormBehavior.#ctor(System.Windows.Forms.Form)`

Initializes a new instance of the CP.ReactiveUI.Primitives.Windows.Desktop.Display.Dpi.Forms.DpiAwareFormBehavior class.

```csharp
public CP.ReactiveUI.Primitives.Windows.Desktop.Display.Dpi.Forms.DpiAwareFormBehavior.DpiAwareFormBehavior(System.Windows.Forms.Form form)
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Display/Dpi/Forms/DpiAwareFormBehavior.cs:31`.

- `form` (`System.Windows.Forms.Form`): The form to attach DPI-aware behavior to.

```csharp
internal static class ApiExample
{
    internal static void Call(global::System.Windows.Forms.Form @form)
    {
        new global::CP.ReactiveUI.Primitives.Windows.Desktop.Display.Dpi.Forms.DpiAwareFormBehavior(@form);
    }
}
```

<a id="api-3f3a67b96c1e"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Desktop.Display.Dpi.Forms.DpiAwareFormBehavior.Dispose`

Performs application-defined tasks associated with freeing, releasing, or resetting unmanaged resources.

```csharp
public void CP.ReactiveUI.Primitives.Windows.Desktop.Display.Dpi.Forms.DpiAwareFormBehavior.Dispose()
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Display/Dpi/Forms/DpiAwareFormBehavior.cs:43`.

```csharp
internal static class ApiExample
{
    internal static global::System.IDisposable Call(global::CP.ReactiveUI.Primitives.Windows.Desktop.Display.Dpi.Forms.DpiAwareFormBehavior receiver, global::System.IObserver<global::ReactiveUI.Primitives.RxVoid> operationObserver)
    {
        return global::CP.ReactiveUI.Primitives.Windows.Operations.WindowsOperation.From(() => receiver.@Dispose()).Select(value => value).Observe().Subscribe(operationObserver);
    }
}
```

<a id="api-ee77d16412d9"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Desktop.Display.Dpi.Forms.DpiAwareFormBehavior.EnsureHandleCreated`

Creates the form handle inside the configured DPI awareness context when needed.

```csharp
public void CP.ReactiveUI.Primitives.Windows.Desktop.Display.Dpi.Forms.DpiAwareFormBehavior.EnsureHandleCreated()
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Display/Dpi/Forms/DpiAwareFormBehavior.cs:54`.

```csharp
internal static class ApiExample
{
    internal static global::System.IDisposable Call(global::CP.ReactiveUI.Primitives.Windows.Desktop.Display.Dpi.Forms.DpiAwareFormBehavior receiver, global::System.IObserver<global::ReactiveUI.Primitives.RxVoid> operationObserver)
    {
        return global::CP.ReactiveUI.Primitives.Windows.Operations.WindowsOperation.From(() => receiver.@EnsureHandleCreated()).Select(value => value).Observe().Subscribe(operationObserver);
    }
}
```

<a id="api-54ac93959a47"></a>

## `P:CP.ReactiveUI.Primitives.Windows.Desktop.Display.Dpi.Forms.DpiAwareFormBehavior.DpiHandler`

Gets the DpiHandler used for this form. It ends when the form or this behavior is disposed.

```csharp
public CP.ReactiveUI.Primitives.Windows.Desktop.Display.Dpi.DpiHandler CP.ReactiveUI.Primitives.Windows.Desktop.Display.Dpi.Forms.DpiAwareFormBehavior.DpiHandler { get; }
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Display/Dpi/Forms/DpiAwareFormBehavior.cs:40`.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Desktop.Display.Dpi.Forms.DpiAwareFormBehavior receiver)
    {
        _ = receiver.@DpiHandler;
    }
}
```
