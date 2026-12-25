<!-- GENERATED PUBLIC API REFERENCE: tools/generate-api-reference.cs -->

<a href="../../README.md">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="../../assets/branding/logo-dark.svg">
    <source media="(prefers-color-scheme: light)" srcset="../../assets/branding/logo-light.svg">
    <img alt="CP.ReactiveUI.Primitives.Windows" src="../../assets/branding/logo-light.svg" height="64">
  </picture>
</a>

# CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.ProcessLifetimeChange

Package: `CP.ReactiveUI.Primitives.Windows.Reactive`. [API index](../api-reference-generated.md).

## Callable members

- [M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.ProcessLifetimeChange.#ctor(CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.ProcessLifetimeKind,System.Int32,System.String,System.Nullable{System.DateTimeOffset})](#api-e5010d2b20eb)
- [M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.ProcessLifetimeChange.#ctor](#api-3358c07423cb)
- [M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.ProcessLifetimeChange.Deconstruct(CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.ProcessLifetimeKind@,System.Int32@,System.String@,System.Nullable{System.DateTimeOffset}@)](#api-79f131b7cbc3)
- [M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.ProcessLifetimeChange.Equals(CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.ProcessLifetimeChange)](#api-264ad69a192b)
- [M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.ProcessLifetimeChange.Equals(System.Object)](#api-1f3347076697)
- [M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.ProcessLifetimeChange.GetHashCode](#api-adee103ce8f3)
- [M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.ProcessLifetimeChange.ToString](#api-574599b29b57)
- [M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.ProcessLifetimeChange.op_Equality(CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.ProcessLifetimeChange,CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.ProcessLifetimeChange)](#api-755c9638368c)
- [M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.ProcessLifetimeChange.op_Inequality(CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.ProcessLifetimeChange,CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.ProcessLifetimeChange)](#api-0f693b9ec59b)
- [P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.ProcessLifetimeChange.Kind](#api-850cc7a64a46)
- [P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.ProcessLifetimeChange.ProcessId](#api-cafcfc3ec9c9)
- [P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.ProcessLifetimeChange.ProcessName](#api-3bce975c6083)
- [P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.ProcessLifetimeChange.StartTimeUtc](#api-ac1544637d20)

<a id="api-e5010d2b20eb"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.ProcessLifetimeChange.#ctor(CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.ProcessLifetimeKind,System.Int32,System.String,System.Nullable{System.DateTimeOffset})`

Describes one change in the list of processes.

```csharp
public CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.ProcessLifetimeChange.ProcessLifetimeChange(CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.ProcessLifetimeKind Kind, int ProcessId, string ProcessName, System.DateTimeOffset? StartTimeUtc)
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/SystemMonitoring/ProcessLifetimeChange.cs:20`.

- `Kind` (`CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.ProcessLifetimeKind`): The kind of the change.
- `ProcessId` (`int`): The process identifier. Windows uses it again for another process after the end.
- `ProcessName` (`string`): The name of the program without its extension.
- `StartTimeUtc` (`System.DateTimeOffset?`): The start time, or null when this process may not read it.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.ProcessLifetimeKind @Kind, global::System.Int32 @ProcessId, global::System.String @ProcessName, global::System.DateTimeOffset? @StartTimeUtc)
    {
        new global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.ProcessLifetimeChange(@Kind, @ProcessId, @ProcessName, @StartTimeUtc);
    }
}
```

<a id="api-3358c07423cb"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.ProcessLifetimeChange.#ctor`

Creates the default ProcessLifetimeChange value.

```csharp
public CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.ProcessLifetimeChange.ProcessLifetimeChange()
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/SystemMonitoring/ProcessLifetimeChange.cs:20`.

```csharp
internal static class ApiExample
{
    internal static void Call()
    {
        new global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.ProcessLifetimeChange();
    }
}
```

<a id="api-79f131b7cbc3"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.ProcessLifetimeChange.Deconstruct(CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.ProcessLifetimeKind@,System.Int32@,System.String@,System.Nullable{System.DateTimeOffset}@)`

Copies the value's components into the corresponding output parameters.

```csharp
public void CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.ProcessLifetimeChange.Deconstruct(out CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.ProcessLifetimeKind Kind, out int ProcessId, out string ProcessName, out System.DateTimeOffset? StartTimeUtc)
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/SystemMonitoring/ProcessLifetimeChange.cs:20`.

- `Kind` (`CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.ProcessLifetimeKind`): The kind of the change.
- `ProcessId` (`int`): The process identifier. Windows uses it again for another process after the end.
- `ProcessName` (`string`): The name of the program without its extension.
- `StartTimeUtc` (`System.DateTimeOffset?`): The start time, or null when this process may not read it.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.ProcessLifetimeChange receiver, out global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.ProcessLifetimeKind @Kind, out global::System.Int32 @ProcessId, out global::System.String @ProcessName, out global::System.DateTimeOffset? @StartTimeUtc)
    {
        receiver.@Deconstruct(out @Kind, out @ProcessId, out @ProcessName, out @StartTimeUtc);
    }
}
```

<a id="api-264ad69a192b"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.ProcessLifetimeChange.Equals(CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.ProcessLifetimeChange)`

Tests equality using the generated value-equality contract for ProcessLifetimeChange.

```csharp
public bool CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.ProcessLifetimeChange.Equals(CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.ProcessLifetimeChange other)
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/SystemMonitoring/ProcessLifetimeChange.cs:20`.

- `other` (`CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.ProcessLifetimeChange`): The other supplied to this call.

```csharp
internal static class ApiExample
{
    internal static global::System.IDisposable Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.ProcessLifetimeChange receiver, global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.ProcessLifetimeChange @other, global::System.IObserver<global::System.Boolean> operationObserver)
    {
        return global::CP.ReactiveUI.Primitives.Windows.Operations.WindowsOperation.From(() => receiver.@Equals(@other)).Select(value => value).Observe().Subscribe(operationObserver);
    }
}
```

<a id="api-1f3347076697"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.ProcessLifetimeChange.Equals(System.Object)`

Tests equality using the generated value-equality contract for ProcessLifetimeChange.

```csharp
public override bool CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.ProcessLifetimeChange.Equals(object obj)
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/SystemMonitoring/ProcessLifetimeChange.cs:20`.

- `obj` (`object`): The obj supplied to this call.

```csharp
internal static class ApiExample
{
    internal static global::System.IDisposable Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.ProcessLifetimeChange receiver, global::System.Object @obj, global::System.IObserver<global::System.Boolean> operationObserver)
    {
        return global::CP.ReactiveUI.Primitives.Windows.Operations.WindowsOperation.From(() => receiver.@Equals(@obj)).Select(value => value).Observe().Subscribe(operationObserver);
    }
}
```

<a id="api-adee103ce8f3"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.ProcessLifetimeChange.GetHashCode`

Computes a hash code consistent with the generated value-equality contract for ProcessLifetimeChange.

```csharp
public override int CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.ProcessLifetimeChange.GetHashCode()
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/SystemMonitoring/ProcessLifetimeChange.cs:20`.

```csharp
internal static class ApiExample
{
    internal static global::System.IDisposable Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.ProcessLifetimeChange receiver, global::System.IObserver<global::System.Int32> operationObserver)
    {
        return global::CP.ReactiveUI.Primitives.Windows.Operations.WindowsOperation.From(() => receiver.@GetHashCode()).Select(value => value).Observe().Subscribe(operationObserver);
    }
}
```

<a id="api-574599b29b57"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.ProcessLifetimeChange.ToString`

Formats the value using the generated ProcessLifetimeChange representation.

```csharp
public override string CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.ProcessLifetimeChange.ToString()
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/SystemMonitoring/ProcessLifetimeChange.cs:20`.

```csharp
internal static class ApiExample
{
    internal static global::System.IDisposable Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.ProcessLifetimeChange receiver, global::System.IObserver<global::System.String> operationObserver)
    {
        return global::CP.ReactiveUI.Primitives.Windows.Operations.WindowsOperation.From(() => receiver.@ToString()).Select(value => value).Observe().Subscribe(operationObserver);
    }
}
```

<a id="api-755c9638368c"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.ProcessLifetimeChange.op_Equality(CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.ProcessLifetimeChange,CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.ProcessLifetimeChange)`

Tests whether both operands have equal component values.

```csharp
public static bool CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.ProcessLifetimeChange.operator ==(CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.ProcessLifetimeChange left, CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.ProcessLifetimeChange right)
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/SystemMonitoring/ProcessLifetimeChange.cs:20`.

- `left` (`CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.ProcessLifetimeChange`): The left supplied to this call.
- `right` (`CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.ProcessLifetimeChange`): The right supplied to this call.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.ProcessLifetimeChange @left, global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.ProcessLifetimeChange @right)
    {
        _ = @left == @right;
    }
}
```

<a id="api-0f693b9ec59b"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.ProcessLifetimeChange.op_Inequality(CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.ProcessLifetimeChange,CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.ProcessLifetimeChange)`

Tests whether the operands have different component values.

```csharp
public static bool CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.ProcessLifetimeChange.operator !=(CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.ProcessLifetimeChange left, CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.ProcessLifetimeChange right)
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/SystemMonitoring/ProcessLifetimeChange.cs:20`.

- `left` (`CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.ProcessLifetimeChange`): The left supplied to this call.
- `right` (`CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.ProcessLifetimeChange`): The right supplied to this call.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.ProcessLifetimeChange @left, global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.ProcessLifetimeChange @right)
    {
        _ = @left != @right;
    }
}
```

<a id="api-850cc7a64a46"></a>

## `P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.ProcessLifetimeChange.Kind`

Gets or initializes the kind of the change.

```csharp
public CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.ProcessLifetimeKind CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.ProcessLifetimeChange.Kind { get; init; }
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/SystemMonitoring/ProcessLifetimeChange.cs:20`.


Configuration: supply this init-only property in an object initializer when creating the containing instance.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.ProcessLifetimeChange receiver)
    {
        _ = receiver.@Kind;
    }
}
```

<a id="api-cafcfc3ec9c9"></a>

## `P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.ProcessLifetimeChange.ProcessId`

Gets or initializes the process identifier. Windows uses it again for another process after the end.

```csharp
public int CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.ProcessLifetimeChange.ProcessId { get; init; }
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/SystemMonitoring/ProcessLifetimeChange.cs:20`.


Configuration: supply this init-only property in an object initializer when creating the containing instance.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.ProcessLifetimeChange receiver)
    {
        _ = receiver.@ProcessId;
    }
}
```

<a id="api-3bce975c6083"></a>

## `P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.ProcessLifetimeChange.ProcessName`

Gets or initializes the name of the program without its extension.

```csharp
public string CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.ProcessLifetimeChange.ProcessName { get; init; }
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/SystemMonitoring/ProcessLifetimeChange.cs:20`.


Configuration: supply this init-only property in an object initializer when creating the containing instance.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.ProcessLifetimeChange receiver)
    {
        _ = receiver.@ProcessName;
    }
}
```

<a id="api-ac1544637d20"></a>

## `P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.ProcessLifetimeChange.StartTimeUtc`

Gets or initializes the start time, or null when this process may not read it.

```csharp
public System.DateTimeOffset? CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.ProcessLifetimeChange.StartTimeUtc { get; init; }
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/SystemMonitoring/ProcessLifetimeChange.cs:20`.


Configuration: supply this init-only property in an object initializer when creating the containing instance.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.ProcessLifetimeChange receiver)
    {
        _ = receiver.@StartTimeUtc;
    }
}
```
