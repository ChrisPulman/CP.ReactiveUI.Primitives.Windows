<!-- GENERATED PUBLIC API REFERENCE: tools/generate-api-reference.cs -->

<a href="../../README.md">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="../../assets/branding/logo-dark.svg">
    <source media="(prefers-color-scheme: light)" srcset="../../assets/branding/logo-light.svg">
    <img alt="CP.ReactiveUI.Primitives.Windows" src="../../assets/branding/logo-light.svg" height="64">
  </picture>
</a>

# CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.StorageSpace

Package: `CP.ReactiveUI.Primitives.Windows`. [API index](../api-reference-generated.md).

## Callable members

- [M:CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.StorageSpace.#ctor](#api-7e3de315f331)
- [M:CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.StorageSpace.Equals(CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.StorageSpace)](#api-b786fc435a13)
- [M:CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.StorageSpace.Equals(System.Object)](#api-49a08eac1eb5)
- [M:CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.StorageSpace.GetHashCode](#api-68cd3d417f08)
- [M:CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.StorageSpace.ToString](#api-41627615334e)
- [M:CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.StorageSpace.op_Equality(CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.StorageSpace,CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.StorageSpace)](#api-1fc2340beca6)
- [M:CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.StorageSpace.op_Inequality(CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.StorageSpace,CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.StorageSpace)](#api-343f87509853)
- [P:CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.StorageSpace.AvailableBytes](#api-1b6ce8e33373)
- [P:CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.StorageSpace.AvailableFraction](#api-c3ab0ee354b8)
- [P:CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.StorageSpace.Directory](#api-d041e9b0ebef)
- [P:CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.StorageSpace.FreeBytes](#api-c914a6a47def)
- [P:CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.StorageSpace.TotalBytes](#api-a574ecb7eb5b)

<a id="api-7e3de315f331"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.StorageSpace.#ctor`

Creates the default StorageSpace value.

```csharp
public CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.StorageSpace.StorageSpace()
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/SystemMonitoring/StorageSpace.cs:14`.

```csharp
internal static class ApiExample
{
    internal static void Call()
    {
        new global::CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.StorageSpace();
    }
}
```

<a id="api-b786fc435a13"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.StorageSpace.Equals(CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.StorageSpace)`

Tests equality using the generated value-equality contract for StorageSpace.

```csharp
public bool CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.StorageSpace.Equals(CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.StorageSpace? other)
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/SystemMonitoring/StorageSpace.cs:14`.

- `other` (`CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.StorageSpace?`): The other supplied to this call.

```csharp
internal static class ApiExample
{
    internal static global::System.IDisposable Call(global::CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.StorageSpace receiver, global::CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.StorageSpace? @other, global::System.IObserver<global::System.Boolean> operationObserver)
    {
        return global::CP.ReactiveUI.Primitives.Windows.Operations.WindowsOperation.From(() => receiver.@Equals(@other)).Select(value => value).Observe().Subscribe(operationObserver);
    }
}
```

<a id="api-49a08eac1eb5"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.StorageSpace.Equals(System.Object)`

Tests equality using the generated value-equality contract for StorageSpace.

```csharp
public override bool CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.StorageSpace.Equals(object? obj)
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/SystemMonitoring/StorageSpace.cs:14`.

- `obj` (`object?`): The obj supplied to this call.

```csharp
internal static class ApiExample
{
    internal static global::System.IDisposable Call(global::CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.StorageSpace receiver, global::System.Object? @obj, global::System.IObserver<global::System.Boolean> operationObserver)
    {
        return global::CP.ReactiveUI.Primitives.Windows.Operations.WindowsOperation.From(() => receiver.@Equals(@obj)).Select(value => value).Observe().Subscribe(operationObserver);
    }
}
```

<a id="api-68cd3d417f08"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.StorageSpace.GetHashCode`

Computes a hash code consistent with the generated value-equality contract for StorageSpace.

```csharp
public override int CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.StorageSpace.GetHashCode()
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/SystemMonitoring/StorageSpace.cs:14`.

```csharp
internal static class ApiExample
{
    internal static global::System.IDisposable Call(global::CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.StorageSpace receiver, global::System.IObserver<global::System.Int32> operationObserver)
    {
        return global::CP.ReactiveUI.Primitives.Windows.Operations.WindowsOperation.From(() => receiver.@GetHashCode()).Select(value => value).Observe().Subscribe(operationObserver);
    }
}
```

<a id="api-41627615334e"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.StorageSpace.ToString`

Formats the value using the generated StorageSpace representation.

```csharp
public override string CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.StorageSpace.ToString()
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/SystemMonitoring/StorageSpace.cs:14`.

```csharp
internal static class ApiExample
{
    internal static global::System.IDisposable Call(global::CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.StorageSpace receiver, global::System.IObserver<global::System.String> operationObserver)
    {
        return global::CP.ReactiveUI.Primitives.Windows.Operations.WindowsOperation.From(() => receiver.@ToString()).Select(value => value).Observe().Subscribe(operationObserver);
    }
}
```

<a id="api-1fc2340beca6"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.StorageSpace.op_Equality(CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.StorageSpace,CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.StorageSpace)`

Tests whether both operands have equal component values.

```csharp
public static bool CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.StorageSpace.operator ==(CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.StorageSpace? left, CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.StorageSpace? right)
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/SystemMonitoring/StorageSpace.cs:14`.

- `left` (`CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.StorageSpace?`): The left supplied to this call.
- `right` (`CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.StorageSpace?`): The right supplied to this call.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.StorageSpace? @left, global::CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.StorageSpace? @right)
    {
        _ = @left == @right;
    }
}
```

<a id="api-343f87509853"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.StorageSpace.op_Inequality(CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.StorageSpace,CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.StorageSpace)`

Tests whether the operands have different component values.

```csharp
public static bool CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.StorageSpace.operator !=(CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.StorageSpace? left, CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.StorageSpace? right)
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/SystemMonitoring/StorageSpace.cs:14`.

- `left` (`CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.StorageSpace?`): The left supplied to this call.
- `right` (`CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.StorageSpace?`): The right supplied to this call.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.StorageSpace? @left, global::CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.StorageSpace? @right)
    {
        _ = @left != @right;
    }
}
```

<a id="api-1b6ce8e33373"></a>

## `P:CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.StorageSpace.AvailableBytes`

Gets the free bytes that the current user can use. A quota can make this smaller than P:CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.StorageSpace.FreeBytes.

```csharp
public long CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.StorageSpace.AvailableBytes { get; internal init; }
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/SystemMonitoring/StorageSpace.cs:20`.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.StorageSpace receiver)
    {
        _ = receiver.@AvailableBytes;
    }
}
```

<a id="api-c3ab0ee354b8"></a>

## `P:CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.StorageSpace.AvailableFraction`

Gets the available share of the volume, from 0 to 1.

```csharp
public double CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.StorageSpace.AvailableFraction { get; }
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/SystemMonitoring/StorageSpace.cs:29`.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.StorageSpace receiver)
    {
        _ = receiver.@AvailableFraction;
    }
}
```

<a id="api-d041e9b0ebef"></a>

## `P:CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.StorageSpace.Directory`

Gets the full path of the folder that was read.

```csharp
public string CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.StorageSpace.Directory { get; internal init; }
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/SystemMonitoring/StorageSpace.cs:17`.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.StorageSpace receiver)
    {
        _ = receiver.@Directory;
    }
}
```

<a id="api-c914a6a47def"></a>

## `P:CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.StorageSpace.FreeBytes`

Gets the free bytes of the volume.

```csharp
public long CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.StorageSpace.FreeBytes { get; internal init; }
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/SystemMonitoring/StorageSpace.cs:23`.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.StorageSpace receiver)
    {
        _ = receiver.@FreeBytes;
    }
}
```

<a id="api-a574ecb7eb5b"></a>

## `P:CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.StorageSpace.TotalBytes`

Gets the size of the volume in bytes. With a quota this is the part that the current user can use.

```csharp
public long CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.StorageSpace.TotalBytes { get; internal init; }
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/SystemMonitoring/StorageSpace.cs:26`.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.StorageSpace receiver)
    {
        _ = receiver.@TotalBytes;
    }
}
```
