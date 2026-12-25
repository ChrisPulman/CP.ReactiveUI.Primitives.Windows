<!-- GENERATED PUBLIC API REFERENCE: tools/generate-api-reference.cs -->

<a href="../../README.md">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="../../assets/branding/logo-dark.svg">
    <source media="(prefers-color-scheme: light)" srcset="../../assets/branding/logo-light.svg">
    <img alt="CP.ReactiveUI.Primitives.Windows" src="../../assets/branding/logo-light.svg" height="64">
  </picture>
</a>

# CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.RecycleBinInfo

Package: `CP.ReactiveUI.Primitives.Windows.Reactive`. [API index](../api-reference-generated.md).

## Callable members

- [M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.RecycleBinInfo.#ctor](#api-1b89c77861ea)
- [M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.RecycleBinInfo.Equals(CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.RecycleBinInfo)](#api-9e4e95b939fd)
- [M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.RecycleBinInfo.Equals(System.Object)](#api-086a3b102b57)
- [M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.RecycleBinInfo.GetHashCode](#api-51d0d7a4f972)
- [M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.RecycleBinInfo.ToString](#api-112cedbeb4d1)
- [M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.RecycleBinInfo.op_Equality(CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.RecycleBinInfo,CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.RecycleBinInfo)](#api-7464048ee0b0)
- [M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.RecycleBinInfo.op_Inequality(CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.RecycleBinInfo,CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.RecycleBinInfo)](#api-8c66a5205250)
- [P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.RecycleBinInfo.ItemCount](#api-49963e74b5cf)
- [P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.RecycleBinInfo.TotalBytes](#api-4d9353758b07)

<a id="api-1b89c77861ea"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.RecycleBinInfo.#ctor`

Creates the default RecycleBinInfo value.

```csharp
public CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.RecycleBinInfo.RecycleBinInfo()
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Shell/Files/RecycleBinInfo.cs:14`.

```csharp
internal static class ApiExample
{
    internal static void Call()
    {
        new global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.RecycleBinInfo();
    }
}
```

<a id="api-9e4e95b939fd"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.RecycleBinInfo.Equals(CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.RecycleBinInfo)`

Tests equality using the generated value-equality contract for RecycleBinInfo.

```csharp
public bool CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.RecycleBinInfo.Equals(CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.RecycleBinInfo? other)
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Shell/Files/RecycleBinInfo.cs:14`.

- `other` (`CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.RecycleBinInfo?`): The other supplied to this call.

```csharp
internal static class ApiExample
{
    internal static global::System.IDisposable Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.RecycleBinInfo receiver, global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.RecycleBinInfo? @other, global::System.IObserver<global::System.Boolean> operationObserver)
    {
        return global::CP.ReactiveUI.Primitives.Windows.Operations.WindowsOperation.From(() => receiver.@Equals(@other)).Select(value => value).Observe().Subscribe(operationObserver);
    }
}
```

<a id="api-086a3b102b57"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.RecycleBinInfo.Equals(System.Object)`

Tests equality using the generated value-equality contract for RecycleBinInfo.

```csharp
public override bool CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.RecycleBinInfo.Equals(object? obj)
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Shell/Files/RecycleBinInfo.cs:14`.

- `obj` (`object?`): The obj supplied to this call.

```csharp
internal static class ApiExample
{
    internal static global::System.IDisposable Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.RecycleBinInfo receiver, global::System.Object? @obj, global::System.IObserver<global::System.Boolean> operationObserver)
    {
        return global::CP.ReactiveUI.Primitives.Windows.Operations.WindowsOperation.From(() => receiver.@Equals(@obj)).Select(value => value).Observe().Subscribe(operationObserver);
    }
}
```

<a id="api-51d0d7a4f972"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.RecycleBinInfo.GetHashCode`

Computes a hash code consistent with the generated value-equality contract for RecycleBinInfo.

```csharp
public override int CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.RecycleBinInfo.GetHashCode()
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Shell/Files/RecycleBinInfo.cs:14`.

```csharp
internal static class ApiExample
{
    internal static global::System.IDisposable Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.RecycleBinInfo receiver, global::System.IObserver<global::System.Int32> operationObserver)
    {
        return global::CP.ReactiveUI.Primitives.Windows.Operations.WindowsOperation.From(() => receiver.@GetHashCode()).Select(value => value).Observe().Subscribe(operationObserver);
    }
}
```

<a id="api-112cedbeb4d1"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.RecycleBinInfo.ToString`

Formats the value using the generated RecycleBinInfo representation.

```csharp
public override string CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.RecycleBinInfo.ToString()
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Shell/Files/RecycleBinInfo.cs:14`.

```csharp
internal static class ApiExample
{
    internal static global::System.IDisposable Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.RecycleBinInfo receiver, global::System.IObserver<global::System.String> operationObserver)
    {
        return global::CP.ReactiveUI.Primitives.Windows.Operations.WindowsOperation.From(() => receiver.@ToString()).Select(value => value).Observe().Subscribe(operationObserver);
    }
}
```

<a id="api-7464048ee0b0"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.RecycleBinInfo.op_Equality(CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.RecycleBinInfo,CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.RecycleBinInfo)`

Tests whether both operands have equal component values.

```csharp
public static bool CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.RecycleBinInfo.operator ==(CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.RecycleBinInfo? left, CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.RecycleBinInfo? right)
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Shell/Files/RecycleBinInfo.cs:14`.

- `left` (`CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.RecycleBinInfo?`): The left supplied to this call.
- `right` (`CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.RecycleBinInfo?`): The right supplied to this call.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.RecycleBinInfo? @left, global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.RecycleBinInfo? @right)
    {
        _ = @left == @right;
    }
}
```

<a id="api-8c66a5205250"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.RecycleBinInfo.op_Inequality(CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.RecycleBinInfo,CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.RecycleBinInfo)`

Tests whether the operands have different component values.

```csharp
public static bool CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.RecycleBinInfo.operator !=(CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.RecycleBinInfo? left, CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.RecycleBinInfo? right)
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Shell/Files/RecycleBinInfo.cs:14`.

- `left` (`CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.RecycleBinInfo?`): The left supplied to this call.
- `right` (`CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.RecycleBinInfo?`): The right supplied to this call.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.RecycleBinInfo? @left, global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.RecycleBinInfo? @right)
    {
        _ = @left != @right;
    }
}
```

<a id="api-49963e74b5cf"></a>

## `P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.RecycleBinInfo.ItemCount`

Gets the number of items.

```csharp
public long CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.RecycleBinInfo.ItemCount { get; internal init; }
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Shell/Files/RecycleBinInfo.cs:17`.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.RecycleBinInfo receiver)
    {
        _ = receiver.@ItemCount;
    }
}
```

<a id="api-4d9353758b07"></a>

## `P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.RecycleBinInfo.TotalBytes`

Gets the size of all items in bytes.

```csharp
public long CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.RecycleBinInfo.TotalBytes { get; internal init; }
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Shell/Files/RecycleBinInfo.cs:20`.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.RecycleBinInfo receiver)
    {
        _ = receiver.@TotalBytes;
    }
}
```
