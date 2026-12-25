<!-- GENERATED PUBLIC API REFERENCE: tools/generate-api-reference.cs -->

<a href="../../README.md">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="../../assets/branding/logo-dark.svg">
    <source media="(prefers-color-scheme: light)" srcset="../../assets/branding/logo-light.svg">
    <img alt="CP.ReactiveUI.Primitives.Windows" src="../../assets/branding/logo-light.svg" height="64">
  </picture>
</a>

# CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Taskbar.AppBarPlacement

Package: `CP.ReactiveUI.Primitives.Windows`. [API index](../api-reference-generated.md).

## Callable members

- [M:CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Taskbar.AppBarPlacement.#ctor(CP.ReactiveUI.Primitives.Windows.Native.Structs.NativeRect,System.Boolean)](#api-e9bf4b601348)
- [M:CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Taskbar.AppBarPlacement.Deconstruct(CP.ReactiveUI.Primitives.Windows.Native.Structs.NativeRect@,System.Boolean@)](#api-f504856defe5)
- [M:CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Taskbar.AppBarPlacement.Equals(CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Taskbar.AppBarPlacement)](#api-88628bdfc874)
- [M:CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Taskbar.AppBarPlacement.Equals(System.Object)](#api-1585bf9cdebf)
- [M:CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Taskbar.AppBarPlacement.GetHashCode](#api-21ad913a7217)
- [M:CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Taskbar.AppBarPlacement.ToString](#api-ffed57e15faa)
- [M:CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Taskbar.AppBarPlacement.op_Equality(CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Taskbar.AppBarPlacement,CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Taskbar.AppBarPlacement)](#api-fdfd15b63cbc)
- [M:CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Taskbar.AppBarPlacement.op_Inequality(CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Taskbar.AppBarPlacement,CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Taskbar.AppBarPlacement)](#api-31854c06f8b5)
- [P:CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Taskbar.AppBarPlacement.Bounds](#api-053aeee552aa)
- [P:CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Taskbar.AppBarPlacement.IsFullScreenAppOpen](#api-2e44b18f2df3)

<a id="api-e9bf4b601348"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Taskbar.AppBarPlacement.#ctor(CP.ReactiveUI.Primitives.Windows.Native.Structs.NativeRect,System.Boolean)`

Describes where Windows placed an app bar.

```csharp
public CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Taskbar.AppBarPlacement.AppBarPlacement(CP.ReactiveUI.Primitives.Windows.Native.Structs.NativeRect Bounds, bool IsFullScreenAppOpen)
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Shell/Taskbar/AppBarPlacement.cs:18`.

- `Bounds` (`CP.ReactiveUI.Primitives.Windows.Native.Structs.NativeRect`): The bounds in physical pixels, which other windows leave free when they are maximized.
- `IsFullScreenAppOpen` (`bool`): Whether another application uses the complete display, so that the app bar is behind it.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Native.Structs.NativeRect @Bounds, global::System.Boolean @IsFullScreenAppOpen)
    {
        new global::CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Taskbar.AppBarPlacement(@Bounds, @IsFullScreenAppOpen);
    }
}
```

<a id="api-f504856defe5"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Taskbar.AppBarPlacement.Deconstruct(CP.ReactiveUI.Primitives.Windows.Native.Structs.NativeRect@,System.Boolean@)`

Copies the value's components into the corresponding output parameters.

```csharp
public void CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Taskbar.AppBarPlacement.Deconstruct(out CP.ReactiveUI.Primitives.Windows.Native.Structs.NativeRect Bounds, out bool IsFullScreenAppOpen)
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Shell/Taskbar/AppBarPlacement.cs:18`.

- `Bounds` (`CP.ReactiveUI.Primitives.Windows.Native.Structs.NativeRect`): The bounds in physical pixels, which other windows leave free when they are maximized.
- `IsFullScreenAppOpen` (`bool`): Whether another application uses the complete display, so that the app bar is behind it.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Taskbar.AppBarPlacement receiver, out global::CP.ReactiveUI.Primitives.Windows.Native.Structs.NativeRect @Bounds, out global::System.Boolean @IsFullScreenAppOpen)
    {
        receiver.@Deconstruct(out @Bounds, out @IsFullScreenAppOpen);
    }
}
```

<a id="api-88628bdfc874"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Taskbar.AppBarPlacement.Equals(CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Taskbar.AppBarPlacement)`

Tests equality using the generated value-equality contract for AppBarPlacement.

```csharp
public bool CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Taskbar.AppBarPlacement.Equals(CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Taskbar.AppBarPlacement? other)
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Shell/Taskbar/AppBarPlacement.cs:18`.

- `other` (`CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Taskbar.AppBarPlacement?`): The other supplied to this call.

```csharp
internal static class ApiExample
{
    internal static global::System.IDisposable Call(global::CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Taskbar.AppBarPlacement receiver, global::CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Taskbar.AppBarPlacement? @other, global::System.IObserver<global::System.Boolean> operationObserver)
    {
        return global::CP.ReactiveUI.Primitives.Windows.Operations.WindowsOperation.From(() => receiver.@Equals(@other)).Select(value => value).Observe().Subscribe(operationObserver);
    }
}
```

<a id="api-1585bf9cdebf"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Taskbar.AppBarPlacement.Equals(System.Object)`

Tests equality using the generated value-equality contract for AppBarPlacement.

```csharp
public override bool CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Taskbar.AppBarPlacement.Equals(object? obj)
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Shell/Taskbar/AppBarPlacement.cs:18`.

- `obj` (`object?`): The obj supplied to this call.

```csharp
internal static class ApiExample
{
    internal static global::System.IDisposable Call(global::CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Taskbar.AppBarPlacement receiver, global::System.Object? @obj, global::System.IObserver<global::System.Boolean> operationObserver)
    {
        return global::CP.ReactiveUI.Primitives.Windows.Operations.WindowsOperation.From(() => receiver.@Equals(@obj)).Select(value => value).Observe().Subscribe(operationObserver);
    }
}
```

<a id="api-21ad913a7217"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Taskbar.AppBarPlacement.GetHashCode`

Computes a hash code consistent with the generated value-equality contract for AppBarPlacement.

```csharp
public override int CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Taskbar.AppBarPlacement.GetHashCode()
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Shell/Taskbar/AppBarPlacement.cs:18`.

```csharp
internal static class ApiExample
{
    internal static global::System.IDisposable Call(global::CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Taskbar.AppBarPlacement receiver, global::System.IObserver<global::System.Int32> operationObserver)
    {
        return global::CP.ReactiveUI.Primitives.Windows.Operations.WindowsOperation.From(() => receiver.@GetHashCode()).Select(value => value).Observe().Subscribe(operationObserver);
    }
}
```

<a id="api-ffed57e15faa"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Taskbar.AppBarPlacement.ToString`

Formats the value using the generated AppBarPlacement representation.

```csharp
public override string CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Taskbar.AppBarPlacement.ToString()
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Shell/Taskbar/AppBarPlacement.cs:18`.

```csharp
internal static class ApiExample
{
    internal static global::System.IDisposable Call(global::CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Taskbar.AppBarPlacement receiver, global::System.IObserver<global::System.String> operationObserver)
    {
        return global::CP.ReactiveUI.Primitives.Windows.Operations.WindowsOperation.From(() => receiver.@ToString()).Select(value => value).Observe().Subscribe(operationObserver);
    }
}
```

<a id="api-fdfd15b63cbc"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Taskbar.AppBarPlacement.op_Equality(CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Taskbar.AppBarPlacement,CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Taskbar.AppBarPlacement)`

Tests whether both operands have equal component values.

```csharp
public static bool CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Taskbar.AppBarPlacement.operator ==(CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Taskbar.AppBarPlacement? left, CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Taskbar.AppBarPlacement? right)
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Shell/Taskbar/AppBarPlacement.cs:18`.

- `left` (`CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Taskbar.AppBarPlacement?`): The left supplied to this call.
- `right` (`CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Taskbar.AppBarPlacement?`): The right supplied to this call.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Taskbar.AppBarPlacement? @left, global::CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Taskbar.AppBarPlacement? @right)
    {
        _ = @left == @right;
    }
}
```

<a id="api-31854c06f8b5"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Taskbar.AppBarPlacement.op_Inequality(CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Taskbar.AppBarPlacement,CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Taskbar.AppBarPlacement)`

Tests whether the operands have different component values.

```csharp
public static bool CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Taskbar.AppBarPlacement.operator !=(CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Taskbar.AppBarPlacement? left, CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Taskbar.AppBarPlacement? right)
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Shell/Taskbar/AppBarPlacement.cs:18`.

- `left` (`CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Taskbar.AppBarPlacement?`): The left supplied to this call.
- `right` (`CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Taskbar.AppBarPlacement?`): The right supplied to this call.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Taskbar.AppBarPlacement? @left, global::CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Taskbar.AppBarPlacement? @right)
    {
        _ = @left != @right;
    }
}
```

<a id="api-053aeee552aa"></a>

## `P:CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Taskbar.AppBarPlacement.Bounds`

Gets or initializes the bounds in physical pixels, which other windows leave free when they are maximized.

```csharp
public CP.ReactiveUI.Primitives.Windows.Native.Structs.NativeRect CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Taskbar.AppBarPlacement.Bounds { get; init; }
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Shell/Taskbar/AppBarPlacement.cs:18`.


Configuration: supply this init-only property in an object initializer when creating the containing instance.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Taskbar.AppBarPlacement receiver)
    {
        _ = receiver.@Bounds;
    }
}
```

<a id="api-2e44b18f2df3"></a>

## `P:CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Taskbar.AppBarPlacement.IsFullScreenAppOpen`

Gets or initializes whether another application uses the complete display, so that the app bar is behind it.

```csharp
public bool CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Taskbar.AppBarPlacement.IsFullScreenAppOpen { get; init; }
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Shell/Taskbar/AppBarPlacement.cs:18`.


Configuration: supply this init-only property in an object initializer when creating the containing instance.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Taskbar.AppBarPlacement receiver)
    {
        _ = receiver.@IsFullScreenAppOpen;
    }
}
```
