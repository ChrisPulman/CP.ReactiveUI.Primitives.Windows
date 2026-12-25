<!-- GENERATED PUBLIC API REFERENCE: tools/generate-api-reference.cs -->

<a href="../../README.md">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="../../assets/branding/logo-dark.svg">
    <source media="(prefers-color-scheme: light)" srcset="../../assets/branding/logo-light.svg">
    <img alt="CP.ReactiveUI.Primitives.Windows" src="../../assets/branding/logo-light.svg" height="64">
  </picture>
</a>

# CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Taskbar.TaskbarSnapshot

Package: `CP.ReactiveUI.Primitives.Windows.Reactive`. [API index](../api-reference-generated.md).

## Callable members

- [M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Taskbar.TaskbarSnapshot.#ctor(System.Boolean,CP.ReactiveUI.Primitives.Windows.Native.Shell.Enums.AppBarEdges,CP.ReactiveUI.Primitives.Windows.Native.Structs.NativeRect,System.Boolean)](#api-07b8be030e00)
- [M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Taskbar.TaskbarSnapshot.Deconstruct(System.Boolean@,CP.ReactiveUI.Primitives.Windows.Native.Shell.Enums.AppBarEdges@,CP.ReactiveUI.Primitives.Windows.Native.Structs.NativeRect@,System.Boolean@)](#api-c45ae21a42da)
- [M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Taskbar.TaskbarSnapshot.Equals(CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Taskbar.TaskbarSnapshot)](#api-f8369f547546)
- [M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Taskbar.TaskbarSnapshot.Equals(System.Object)](#api-aa7d71ccb75c)
- [M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Taskbar.TaskbarSnapshot.GetHashCode](#api-89a34e1285b1)
- [M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Taskbar.TaskbarSnapshot.ToString](#api-ae97399e6c30)
- [M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Taskbar.TaskbarSnapshot.op_Equality(CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Taskbar.TaskbarSnapshot,CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Taskbar.TaskbarSnapshot)](#api-dc2ad59b4e5b)
- [M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Taskbar.TaskbarSnapshot.op_Inequality(CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Taskbar.TaskbarSnapshot,CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Taskbar.TaskbarSnapshot)](#api-e7a1562c1f46)
- [P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Taskbar.TaskbarSnapshot.Bounds](#api-a2bbcc10ec2a)
- [P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Taskbar.TaskbarSnapshot.Edge](#api-c26019609dfd)
- [P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Taskbar.TaskbarSnapshot.IsAutoHide](#api-8931c01cca45)
- [P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Taskbar.TaskbarSnapshot.IsPresent](#api-517284d3b97f)

<a id="api-07b8be030e00"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Taskbar.TaskbarSnapshot.#ctor(System.Boolean,CP.ReactiveUI.Primitives.Windows.Native.Shell.Enums.AppBarEdges,CP.ReactiveUI.Primitives.Windows.Native.Structs.NativeRect,System.Boolean)`

Describes the taskbar of the primary display.

```csharp
public CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Taskbar.TaskbarSnapshot.TaskbarSnapshot(bool IsPresent, CP.ReactiveUI.Primitives.Windows.Native.Shell.Enums.AppBarEdges Edge, CP.ReactiveUI.Primitives.Windows.Native.Structs.NativeRect Bounds, bool IsAutoHide)
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Shell/Taskbar/TaskbarSnapshot.cs:20`.

- `IsPresent` (`bool`): Whether there is a taskbar. It is missing while Explorer restarts and in the session of the services.
- `Edge` (`CP.ReactiveUI.Primitives.Windows.Native.Shell.Enums.AppBarEdges`): The screen edge of the taskbar. It has no meaning when there is no taskbar.
- `Bounds` (`CP.ReactiveUI.Primitives.Windows.Native.Structs.NativeRect`): The bounds in physical pixels, which are empty when there is no taskbar.
- `IsAutoHide` (`bool`): Whether the taskbar hides itself. The bounds are then the ones of the visible taskbar.

```csharp
internal static class ApiExample
{
    internal static void Call(global::System.Boolean @IsPresent, global::CP.ReactiveUI.Primitives.Windows.Native.Shell.Enums.AppBarEdges @Edge, global::CP.ReactiveUI.Primitives.Windows.Native.Structs.NativeRect @Bounds, global::System.Boolean @IsAutoHide)
    {
        new global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Taskbar.TaskbarSnapshot(@IsPresent, @Edge, @Bounds, @IsAutoHide);
    }
}
```

<a id="api-c45ae21a42da"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Taskbar.TaskbarSnapshot.Deconstruct(System.Boolean@,CP.ReactiveUI.Primitives.Windows.Native.Shell.Enums.AppBarEdges@,CP.ReactiveUI.Primitives.Windows.Native.Structs.NativeRect@,System.Boolean@)`

Copies the value's components into the corresponding output parameters.

```csharp
public void CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Taskbar.TaskbarSnapshot.Deconstruct(out bool IsPresent, out CP.ReactiveUI.Primitives.Windows.Native.Shell.Enums.AppBarEdges Edge, out CP.ReactiveUI.Primitives.Windows.Native.Structs.NativeRect Bounds, out bool IsAutoHide)
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Shell/Taskbar/TaskbarSnapshot.cs:20`.

- `IsPresent` (`bool`): Whether there is a taskbar. It is missing while Explorer restarts and in the session of the services.
- `Edge` (`CP.ReactiveUI.Primitives.Windows.Native.Shell.Enums.AppBarEdges`): The screen edge of the taskbar. It has no meaning when there is no taskbar.
- `Bounds` (`CP.ReactiveUI.Primitives.Windows.Native.Structs.NativeRect`): The bounds in physical pixels, which are empty when there is no taskbar.
- `IsAutoHide` (`bool`): Whether the taskbar hides itself. The bounds are then the ones of the visible taskbar.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Taskbar.TaskbarSnapshot receiver, out global::System.Boolean @IsPresent, out global::CP.ReactiveUI.Primitives.Windows.Native.Shell.Enums.AppBarEdges @Edge, out global::CP.ReactiveUI.Primitives.Windows.Native.Structs.NativeRect @Bounds, out global::System.Boolean @IsAutoHide)
    {
        receiver.@Deconstruct(out @IsPresent, out @Edge, out @Bounds, out @IsAutoHide);
    }
}
```

<a id="api-f8369f547546"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Taskbar.TaskbarSnapshot.Equals(CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Taskbar.TaskbarSnapshot)`

Tests equality using the generated value-equality contract for TaskbarSnapshot.

```csharp
public bool CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Taskbar.TaskbarSnapshot.Equals(CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Taskbar.TaskbarSnapshot? other)
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Shell/Taskbar/TaskbarSnapshot.cs:20`.

- `other` (`CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Taskbar.TaskbarSnapshot?`): The other supplied to this call.

```csharp
internal static class ApiExample
{
    internal static global::System.IDisposable Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Taskbar.TaskbarSnapshot receiver, global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Taskbar.TaskbarSnapshot? @other, global::System.IObserver<global::System.Boolean> operationObserver)
    {
        return global::CP.ReactiveUI.Primitives.Windows.Operations.WindowsOperation.From(() => receiver.@Equals(@other)).Select(value => value).Observe().Subscribe(operationObserver);
    }
}
```

<a id="api-aa7d71ccb75c"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Taskbar.TaskbarSnapshot.Equals(System.Object)`

Tests equality using the generated value-equality contract for TaskbarSnapshot.

```csharp
public override bool CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Taskbar.TaskbarSnapshot.Equals(object? obj)
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Shell/Taskbar/TaskbarSnapshot.cs:20`.

- `obj` (`object?`): The obj supplied to this call.

```csharp
internal static class ApiExample
{
    internal static global::System.IDisposable Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Taskbar.TaskbarSnapshot receiver, global::System.Object? @obj, global::System.IObserver<global::System.Boolean> operationObserver)
    {
        return global::CP.ReactiveUI.Primitives.Windows.Operations.WindowsOperation.From(() => receiver.@Equals(@obj)).Select(value => value).Observe().Subscribe(operationObserver);
    }
}
```

<a id="api-89a34e1285b1"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Taskbar.TaskbarSnapshot.GetHashCode`

Computes a hash code consistent with the generated value-equality contract for TaskbarSnapshot.

```csharp
public override int CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Taskbar.TaskbarSnapshot.GetHashCode()
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Shell/Taskbar/TaskbarSnapshot.cs:20`.

```csharp
internal static class ApiExample
{
    internal static global::System.IDisposable Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Taskbar.TaskbarSnapshot receiver, global::System.IObserver<global::System.Int32> operationObserver)
    {
        return global::CP.ReactiveUI.Primitives.Windows.Operations.WindowsOperation.From(() => receiver.@GetHashCode()).Select(value => value).Observe().Subscribe(operationObserver);
    }
}
```

<a id="api-ae97399e6c30"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Taskbar.TaskbarSnapshot.ToString`

Formats the value using the generated TaskbarSnapshot representation.

```csharp
public override string CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Taskbar.TaskbarSnapshot.ToString()
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Shell/Taskbar/TaskbarSnapshot.cs:20`.

```csharp
internal static class ApiExample
{
    internal static global::System.IDisposable Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Taskbar.TaskbarSnapshot receiver, global::System.IObserver<global::System.String> operationObserver)
    {
        return global::CP.ReactiveUI.Primitives.Windows.Operations.WindowsOperation.From(() => receiver.@ToString()).Select(value => value).Observe().Subscribe(operationObserver);
    }
}
```

<a id="api-dc2ad59b4e5b"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Taskbar.TaskbarSnapshot.op_Equality(CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Taskbar.TaskbarSnapshot,CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Taskbar.TaskbarSnapshot)`

Tests whether both operands have equal component values.

```csharp
public static bool CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Taskbar.TaskbarSnapshot.operator ==(CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Taskbar.TaskbarSnapshot? left, CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Taskbar.TaskbarSnapshot? right)
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Shell/Taskbar/TaskbarSnapshot.cs:20`.

- `left` (`CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Taskbar.TaskbarSnapshot?`): The left supplied to this call.
- `right` (`CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Taskbar.TaskbarSnapshot?`): The right supplied to this call.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Taskbar.TaskbarSnapshot? @left, global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Taskbar.TaskbarSnapshot? @right)
    {
        _ = @left == @right;
    }
}
```

<a id="api-e7a1562c1f46"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Taskbar.TaskbarSnapshot.op_Inequality(CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Taskbar.TaskbarSnapshot,CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Taskbar.TaskbarSnapshot)`

Tests whether the operands have different component values.

```csharp
public static bool CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Taskbar.TaskbarSnapshot.operator !=(CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Taskbar.TaskbarSnapshot? left, CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Taskbar.TaskbarSnapshot? right)
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Shell/Taskbar/TaskbarSnapshot.cs:20`.

- `left` (`CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Taskbar.TaskbarSnapshot?`): The left supplied to this call.
- `right` (`CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Taskbar.TaskbarSnapshot?`): The right supplied to this call.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Taskbar.TaskbarSnapshot? @left, global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Taskbar.TaskbarSnapshot? @right)
    {
        _ = @left != @right;
    }
}
```

<a id="api-a2bbcc10ec2a"></a>

## `P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Taskbar.TaskbarSnapshot.Bounds`

Gets or initializes the bounds in physical pixels, which are empty when there is no taskbar.

```csharp
public CP.ReactiveUI.Primitives.Windows.Native.Structs.NativeRect CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Taskbar.TaskbarSnapshot.Bounds { get; init; }
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Shell/Taskbar/TaskbarSnapshot.cs:20`.


Configuration: supply this init-only property in an object initializer when creating the containing instance.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Taskbar.TaskbarSnapshot receiver)
    {
        _ = receiver.@Bounds;
    }
}
```

<a id="api-c26019609dfd"></a>

## `P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Taskbar.TaskbarSnapshot.Edge`

Gets or initializes the screen edge of the taskbar. It has no meaning when there is no taskbar.

```csharp
public CP.ReactiveUI.Primitives.Windows.Native.Shell.Enums.AppBarEdges CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Taskbar.TaskbarSnapshot.Edge { get; init; }
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Shell/Taskbar/TaskbarSnapshot.cs:20`.


Configuration: supply this init-only property in an object initializer when creating the containing instance.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Taskbar.TaskbarSnapshot receiver)
    {
        _ = receiver.@Edge;
    }
}
```

<a id="api-8931c01cca45"></a>

## `P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Taskbar.TaskbarSnapshot.IsAutoHide`

Gets or initializes whether the taskbar hides itself. The bounds are then the ones of the visible taskbar.

```csharp
public bool CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Taskbar.TaskbarSnapshot.IsAutoHide { get; init; }
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Shell/Taskbar/TaskbarSnapshot.cs:20`.


Configuration: supply this init-only property in an object initializer when creating the containing instance.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Taskbar.TaskbarSnapshot receiver)
    {
        _ = receiver.@IsAutoHide;
    }
}
```

<a id="api-517284d3b97f"></a>

## `P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Taskbar.TaskbarSnapshot.IsPresent`

Gets or initializes whether there is a taskbar. It is missing while Explorer restarts and in the session of the services.

```csharp
public bool CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Taskbar.TaskbarSnapshot.IsPresent { get; init; }
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Shell/Taskbar/TaskbarSnapshot.cs:20`.


Configuration: supply this init-only property in an object initializer when creating the containing instance.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Taskbar.TaskbarSnapshot receiver)
    {
        _ = receiver.@IsPresent;
    }
}
```
