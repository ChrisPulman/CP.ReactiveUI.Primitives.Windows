<!-- GENERATED PUBLIC API REFERENCE: tools/generate-api-reference.cs -->

<a href="../../README.md">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="../../assets/branding/logo-dark.svg">
    <source media="(prefers-color-scheme: light)" srcset="../../assets/branding/logo-light.svg">
    <img alt="CP.ReactiveUI.Primitives.Windows" src="../../assets/branding/logo-light.svg" height="64">
  </picture>
</a>

# CP.ReactiveUI.Primitives.Windows.Desktop.Lifecycle.ShutdownBlockReason

Package: `CP.ReactiveUI.Primitives.Windows`. [API index](../api-reference-generated.md).

## Callable members

- [M:CP.ReactiveUI.Primitives.Windows.Desktop.Lifecycle.ShutdownBlockReason.Create(System.IntPtr,System.String)](#api-fae1052e86cf)
- [M:CP.ReactiveUI.Primitives.Windows.Desktop.Lifecycle.ShutdownBlockReason.Create(System.IntPtr,System.String)](#api-bf5a317f4829)
- [M:CP.ReactiveUI.Primitives.Windows.Desktop.Lifecycle.ShutdownBlockReason.Query(System.IntPtr)](#api-6b71799c8be1)
- [M:CP.ReactiveUI.Primitives.Windows.Desktop.Lifecycle.ShutdownBlockReason.Query(System.IntPtr)](#api-7c98b65ea67d)

<a id="api-fae1052e86cf"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Desktop.Lifecycle.ShutdownBlockReason.Create(System.IntPtr,System.String)`

Sets the reason of a window. A window has one reason, and a new one replaces it.

```csharp
public static System.IDisposable CP.ReactiveUI.Primitives.Windows.Desktop.Lifecycle.ShutdownBlockReason.Create(System.IntPtr windowHandle, string reason)
```

Availability: net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Lifecycle/ShutdownBlockReason.cs:44`.

- `windowHandle` (`System.IntPtr`): The handle of the main window of the application.
- `reason` (`string`): The reason to show to the user. Keep it short, such as "A document is not saved.", because the user reads it in a hurry. Windows cuts a text off after MAX_STR_BLOCKREASON characters when it shows it.

```csharp
internal static class ApiExample
{
    internal static global::System.IDisposable Call(global::System.IntPtr @windowHandle, global::System.String @reason, global::System.IObserver<global::System.IDisposable> operationObserver)
    {
        return global::CP.ReactiveUI.Primitives.Windows.Operations.WindowsOperation.From(() => global::CP.ReactiveUI.Primitives.Windows.Desktop.Lifecycle.ShutdownBlockReason.@Create(@windowHandle, @reason)).Select(value => value).Observe().Subscribe(operationObserver);
    }
}
```

<a id="api-bf5a317f4829"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Desktop.Lifecycle.ShutdownBlockReason.Create(System.IntPtr,System.String)`

Sets the reason of a window. A window has one reason, and a new one replaces it.

```csharp
public static System.IDisposable CP.ReactiveUI.Primitives.Windows.Desktop.Lifecycle.ShutdownBlockReason.Create(nint windowHandle, string reason)
```

Availability: net10.0-windows, net11.0-windows. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Lifecycle/ShutdownBlockReason.cs:44`.

- `windowHandle` (`nint`): The handle of the main window of the application.
- `reason` (`string`): The reason to show to the user. Keep it short, such as "A document is not saved.", because the user reads it in a hurry. Windows cuts a text off after MAX_STR_BLOCKREASON characters when it shows it.

```csharp
internal static class ApiExample
{
    internal static global::System.IDisposable Call(nint @windowHandle, global::System.String @reason, global::System.IObserver<global::System.IDisposable> operationObserver)
    {
        return global::CP.ReactiveUI.Primitives.Windows.Operations.WindowsOperation.From(() => global::CP.ReactiveUI.Primitives.Windows.Desktop.Lifecycle.ShutdownBlockReason.@Create(@windowHandle, @reason)).Select(value => value).Observe().Subscribe(operationObserver);
    }
}
```

<a id="api-6b71799c8be1"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Desktop.Lifecycle.ShutdownBlockReason.Query(System.IntPtr)`

Gets the reason of a window.

```csharp
public static string CP.ReactiveUI.Primitives.Windows.Desktop.Lifecycle.ShutdownBlockReason.Query(System.IntPtr windowHandle)
```

Availability: net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Lifecycle/ShutdownBlockReason.cs:67`.

- `windowHandle` (`System.IntPtr`): The handle of the window.

```csharp
internal static class ApiExample
{
    internal static global::System.IDisposable Call(global::System.IntPtr @windowHandle, global::System.IObserver<global::System.String> operationObserver)
    {
        return global::CP.ReactiveUI.Primitives.Windows.Operations.WindowsOperation.From(() => global::CP.ReactiveUI.Primitives.Windows.Desktop.Lifecycle.ShutdownBlockReason.@Query(@windowHandle)).Select(value => value).Observe().Subscribe(operationObserver);
    }
}
```

<a id="api-7c98b65ea67d"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Desktop.Lifecycle.ShutdownBlockReason.Query(System.IntPtr)`

Gets the reason of a window.

```csharp
public static string CP.ReactiveUI.Primitives.Windows.Desktop.Lifecycle.ShutdownBlockReason.Query(nint windowHandle)
```

Availability: net10.0-windows, net11.0-windows. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Lifecycle/ShutdownBlockReason.cs:67`.

- `windowHandle` (`nint`): The handle of the window.

```csharp
internal static class ApiExample
{
    internal static global::System.IDisposable Call(nint @windowHandle, global::System.IObserver<global::System.String> operationObserver)
    {
        return global::CP.ReactiveUI.Primitives.Windows.Operations.WindowsOperation.From(() => global::CP.ReactiveUI.Primitives.Windows.Desktop.Lifecycle.ShutdownBlockReason.@Query(@windowHandle)).Select(value => value).Observe().Subscribe(operationObserver);
    }
}
```
