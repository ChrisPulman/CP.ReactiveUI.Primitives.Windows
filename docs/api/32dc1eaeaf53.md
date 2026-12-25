<!-- GENERATED PUBLIC API REFERENCE: tools/generate-api-reference.cs -->

<a href="../../README.md">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="../../assets/branding/logo-dark.svg">
    <source media="(prefers-color-scheme: light)" srcset="../../assets/branding/logo-light.svg">
    <img alt="CP.ReactiveUI.Primitives.Windows" src="../../assets/branding/logo-light.svg" height="64">
  </picture>
</a>

# CP.ReactiveUI.Primitives.Windows.Desktop.Processes.ProcessElevation

Package: `CP.ReactiveUI.Primitives.Windows`. [API index](../api-reference-generated.md).

## Callable members

- [M:CP.ReactiveUI.Primitives.Windows.Desktop.Processes.ProcessElevation.Capture(System.Int32)](#api-a281f896c477)
- [M:CP.ReactiveUI.Primitives.Windows.Desktop.Processes.ProcessElevation.Capture](#api-c38e749a5872)
- [M:CP.ReactiveUI.Primitives.Windows.Desktop.Processes.ProcessElevation.TryRestart(System.String[])](#api-0947238ab8bc)
- [P:CP.ReactiveUI.Primitives.Windows.Desktop.Processes.ProcessElevation.IsElevated](#api-97a13b746121)

<a id="api-a281f896c477"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Desktop.Processes.ProcessElevation.Capture(System.Int32)`

Gets the rights of a process.

```csharp
public static CP.ReactiveUI.Primitives.Windows.Desktop.Processes.ProcessElevationState CP.ReactiveUI.Primitives.Windows.Desktop.Processes.ProcessElevation.Capture(int processId)
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Processes/ProcessElevation.cs:38`.

- `processId` (`int`): The process identifier.

```csharp
internal static class ApiExample
{
    internal static global::System.IDisposable Call(global::System.Int32 @processId, global::System.IObserver<global::CP.ReactiveUI.Primitives.Windows.Desktop.Processes.ProcessElevationState> operationObserver)
    {
        return global::CP.ReactiveUI.Primitives.Windows.Operations.WindowsOperation.From(() => global::CP.ReactiveUI.Primitives.Windows.Desktop.Processes.ProcessElevation.@Capture(@processId)).Select(value => value).Observe().Subscribe(operationObserver);
    }
}
```

<a id="api-c38e749a5872"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Desktop.Processes.ProcessElevation.Capture`

Gets the rights of this process.

```csharp
public static CP.ReactiveUI.Primitives.Windows.Desktop.Processes.ProcessElevationState CP.ReactiveUI.Primitives.Windows.Desktop.Processes.ProcessElevation.Capture()
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Processes/ProcessElevation.cs:29`.

```csharp
internal static class ApiExample
{
    internal static global::System.IDisposable Call(global::System.IObserver<global::CP.ReactiveUI.Primitives.Windows.Desktop.Processes.ProcessElevationState> operationObserver)
    {
        return global::CP.ReactiveUI.Primitives.Windows.Operations.WindowsOperation.From(() => global::CP.ReactiveUI.Primitives.Windows.Desktop.Processes.ProcessElevation.@Capture()).Select(value => value).Observe().Subscribe(operationObserver);
    }
}
```

<a id="api-0947238ab8bc"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Desktop.Processes.ProcessElevation.TryRestart(System.String[])`

Starts this program again with the rights of an administrator. This process goes on, so end it when the method returns true.

```csharp
public static bool CP.ReactiveUI.Primitives.Windows.Desktop.Processes.ProcessElevation.TryRestart(params string[] arguments)
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Processes/ProcessElevation.cs:61`.

- `arguments` (`string[]`): The arguments. Each value arrives as one argument, also with spaces and quotation marks.

```csharp
internal static class ApiExample
{
    internal static global::System.IDisposable Call(global::System.String[] @arguments, global::System.IObserver<global::System.Boolean> operationObserver)
    {
        return global::CP.ReactiveUI.Primitives.Windows.Operations.WindowsOperation.From(() => global::CP.ReactiveUI.Primitives.Windows.Desktop.Processes.ProcessElevation.@TryRestart(@arguments)).Select(value => value).Observe().Subscribe(operationObserver);
    }
}
```

<a id="api-97a13b746121"></a>

## `P:CP.ReactiveUI.Primitives.Windows.Desktop.Processes.ProcessElevation.IsElevated`

Gets a value indicating whether this process has the rights of an administrator.

```csharp
public static bool CP.ReactiveUI.Primitives.Windows.Desktop.Processes.ProcessElevation.IsElevated { get; }
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Processes/ProcessElevation.cs:24`.

```csharp
internal static class ApiExample
{
    internal static void Call()
    {
        _ = global::CP.ReactiveUI.Primitives.Windows.Desktop.Processes.ProcessElevation.@IsElevated;
    }
}
```
