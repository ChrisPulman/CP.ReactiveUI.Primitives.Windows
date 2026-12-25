<!-- GENERATED PUBLIC API REFERENCE: tools/generate-api-reference.cs -->

<a href="../../README.md">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="../../assets/branding/logo-dark.svg">
    <source media="(prefers-color-scheme: light)" srcset="../../assets/branding/logo-light.svg">
    <img alt="CP.ReactiveUI.Primitives.Windows" src="../../assets/branding/logo-light.svg" height="64">
  </picture>
</a>

# CP.ReactiveUI.Primitives.Windows.Desktop.Processes.ShellLaunchResult

Package: `CP.ReactiveUI.Primitives.Windows`. [API index](../api-reference-generated.md).

## Callable members

- [P:CP.ReactiveUI.Primitives.Windows.Desktop.Processes.ShellLaunchResult.ErrorCode](#api-1c63e1a22c86)
- [P:CP.ReactiveUI.Primitives.Windows.Desktop.Processes.ShellLaunchResult.IsSuccess](#api-28b4be9694a8)
- [P:CP.ReactiveUI.Primitives.Windows.Desktop.Processes.ShellLaunchResult.Message](#api-adad3ca3b445)
- [P:CP.ReactiveUI.Primitives.Windows.Desktop.Processes.ShellLaunchResult.ProcessId](#api-4fba84809ca3)
- [P:CP.ReactiveUI.Primitives.Windows.Desktop.Processes.ShellLaunchResult.Status](#api-ff3ed3b0a639)

<a id="api-1c63e1a22c86"></a>

## `P:CP.ReactiveUI.Primitives.Windows.Desktop.Processes.ShellLaunchResult.ErrorCode`

Gets the Windows error code, or 0 when the target was opened.

```csharp
public int CP.ReactiveUI.Primitives.Windows.Desktop.Processes.ShellLaunchResult.ErrorCode { get; }
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Processes/ShellLaunchResult.cs:70`.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Desktop.Processes.ShellLaunchResult receiver)
    {
        _ = receiver.@ErrorCode;
    }
}
```

<a id="api-28b4be9694a8"></a>

## `P:CP.ReactiveUI.Primitives.Windows.Desktop.Processes.ShellLaunchResult.IsSuccess`

Gets a value indicating whether the target was opened.

```csharp
public bool CP.ReactiveUI.Primitives.Windows.Desktop.Processes.ShellLaunchResult.IsSuccess { get; }
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Processes/ShellLaunchResult.cs:82`.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Desktop.Processes.ShellLaunchResult receiver)
    {
        _ = receiver.@IsSuccess;
    }
}
```

<a id="api-adad3ca3b445"></a>

## `P:CP.ReactiveUI.Primitives.Windows.Desktop.Processes.ShellLaunchResult.Message`

Gets the message for the error code, or an empty text when the target was opened.

```csharp
public string CP.ReactiveUI.Primitives.Windows.Desktop.Processes.ShellLaunchResult.Message { get; }
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Processes/ShellLaunchResult.cs:73`.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Desktop.Processes.ShellLaunchResult receiver)
    {
        _ = receiver.@Message;
    }
}
```

<a id="api-4fba84809ca3"></a>

## `P:CP.ReactiveUI.Primitives.Windows.Desktop.Processes.ShellLaunchResult.ProcessId`

Gets the identifier of the started process. It is null when an application that was already running opened the target, and when Windows does not tell which process did.

```csharp
public int? CP.ReactiveUI.Primitives.Windows.Desktop.Processes.ShellLaunchResult.ProcessId { get; }
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Processes/ShellLaunchResult.cs:79`.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Desktop.Processes.ShellLaunchResult receiver)
    {
        _ = receiver.@ProcessId;
    }
}
```

<a id="api-ff3ed3b0a639"></a>

## `P:CP.ReactiveUI.Primitives.Windows.Desktop.Processes.ShellLaunchResult.Status`

Gets the outcome.

```csharp
public CP.ReactiveUI.Primitives.Windows.Desktop.Processes.ShellLaunchStatus CP.ReactiveUI.Primitives.Windows.Desktop.Processes.ShellLaunchResult.Status { get; }
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Processes/ShellLaunchResult.cs:67`.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Desktop.Processes.ShellLaunchResult receiver)
    {
        _ = receiver.@Status;
    }
}
```
