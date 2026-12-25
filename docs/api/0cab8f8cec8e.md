<!-- GENERATED PUBLIC API REFERENCE: tools/generate-api-reference.cs -->

<a href="../../README.md">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="../../assets/branding/logo-dark.svg">
    <source media="(prefers-color-scheme: light)" srcset="../../assets/branding/logo-light.svg">
    <img alt="CP.ReactiveUI.Primitives.Windows" src="../../assets/branding/logo-light.svg" height="64">
  </picture>
</a>

# CP.ReactiveUI.Primitives.Windows.Desktop.Input.Pointers.PointerInput

Package: `CP.ReactiveUI.Primitives.Windows`. [API index](../api-reference-generated.md).

## Callable members

- [M:CP.ReactiveUI.Primitives.Windows.Desktop.Input.Pointers.PointerInput.#ctor](#api-3680cc73d4a1)
- [M:CP.ReactiveUI.Primitives.Windows.Desktop.Input.Pointers.PointerInput.Equals(CP.ReactiveUI.Primitives.Windows.Desktop.Input.Pointers.PointerInput)](#api-64ee26a5a31e)
- [M:CP.ReactiveUI.Primitives.Windows.Desktop.Input.Pointers.PointerInput.Equals(System.Object)](#api-ef20fe939c8d)
- [M:CP.ReactiveUI.Primitives.Windows.Desktop.Input.Pointers.PointerInput.GetHashCode](#api-eb79d2e97235)
- [M:CP.ReactiveUI.Primitives.Windows.Desktop.Input.Pointers.PointerInput.ToString](#api-d2e7bee71fb5)
- [M:CP.ReactiveUI.Primitives.Windows.Desktop.Input.Pointers.PointerInput.op_Equality(CP.ReactiveUI.Primitives.Windows.Desktop.Input.Pointers.PointerInput,CP.ReactiveUI.Primitives.Windows.Desktop.Input.Pointers.PointerInput)](#api-53c79a63a59a)
- [M:CP.ReactiveUI.Primitives.Windows.Desktop.Input.Pointers.PointerInput.op_Inequality(CP.ReactiveUI.Primitives.Windows.Desktop.Input.Pointers.PointerInput,CP.ReactiveUI.Primitives.Windows.Desktop.Input.Pointers.PointerInput)](#api-a9dcce8d2b14)
- [P:CP.ReactiveUI.Primitives.Windows.Desktop.Input.Pointers.PointerInput.Action](#api-cc9583d5e2c0)
- [P:CP.ReactiveUI.Primitives.Windows.Desktop.Input.Pointers.PointerInput.ContactArea](#api-41ae3ffffc28)
- [P:CP.ReactiveUI.Primitives.Windows.Desktop.Input.Pointers.PointerInput.Device](#api-f2da2b27fdfc)
- [P:CP.ReactiveUI.Primitives.Windows.Desktop.Input.Pointers.PointerInput.IsCanceled](#api-783eb1f750a5)
- [P:CP.ReactiveUI.Primitives.Windows.Desktop.Input.Pointers.PointerInput.IsConfident](#api-89b889a8bcf0)
- [P:CP.ReactiveUI.Primitives.Windows.Desktop.Input.Pointers.PointerInput.IsInContact](#api-fcb224e927f1)
- [P:CP.ReactiveUI.Primitives.Windows.Desktop.Input.Pointers.PointerInput.IsPrimary](#api-83c6b2e7afbe)
- [P:CP.ReactiveUI.Primitives.Windows.Desktop.Input.Pointers.PointerInput.PenButtons](#api-6198be699406)
- [P:CP.ReactiveUI.Primitives.Windows.Desktop.Input.Pointers.PointerInput.PointerId](#api-fc80b7fb12c4)
- [P:CP.ReactiveUI.Primitives.Windows.Desktop.Input.Pointers.PointerInput.Position](#api-a961d2ab1745)
- [P:CP.ReactiveUI.Primitives.Windows.Desktop.Input.Pointers.PointerInput.Pressure](#api-f04a1fd51c92)
- [P:CP.ReactiveUI.Primitives.Windows.Desktop.Input.Pointers.PointerInput.Rotation](#api-056a9670aaac)
- [P:CP.ReactiveUI.Primitives.Windows.Desktop.Input.Pointers.PointerInput.TiltX](#api-9e395cf10148)
- [P:CP.ReactiveUI.Primitives.Windows.Desktop.Input.Pointers.PointerInput.TiltY](#api-23db21741dad)
- [P:CP.ReactiveUI.Primitives.Windows.Desktop.Input.Pointers.PointerInput.Timestamp](#api-e4ff32a98b42)

<a id="api-3680cc73d4a1"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Desktop.Input.Pointers.PointerInput.#ctor`

Creates the default PointerInput value.

```csharp
public CP.ReactiveUI.Primitives.Windows.Desktop.Input.Pointers.PointerInput.PointerInput()
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Input/Pointers/PointerInput.cs:15`.

```csharp
internal static class ApiExample
{
    internal static void Call()
    {
        new global::CP.ReactiveUI.Primitives.Windows.Desktop.Input.Pointers.PointerInput();
    }
}
```

<a id="api-64ee26a5a31e"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Desktop.Input.Pointers.PointerInput.Equals(CP.ReactiveUI.Primitives.Windows.Desktop.Input.Pointers.PointerInput)`

Tests equality using the generated value-equality contract for PointerInput.

```csharp
public bool CP.ReactiveUI.Primitives.Windows.Desktop.Input.Pointers.PointerInput.Equals(CP.ReactiveUI.Primitives.Windows.Desktop.Input.Pointers.PointerInput? other)
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Input/Pointers/PointerInput.cs:15`.

- `other` (`CP.ReactiveUI.Primitives.Windows.Desktop.Input.Pointers.PointerInput?`): The other supplied to this call.

```csharp
internal static class ApiExample
{
    internal static global::System.IDisposable Call(global::CP.ReactiveUI.Primitives.Windows.Desktop.Input.Pointers.PointerInput receiver, global::CP.ReactiveUI.Primitives.Windows.Desktop.Input.Pointers.PointerInput? @other, global::System.IObserver<global::System.Boolean> operationObserver)
    {
        return global::CP.ReactiveUI.Primitives.Windows.Operations.WindowsOperation.From(() => receiver.@Equals(@other)).Select(value => value).Observe().Subscribe(operationObserver);
    }
}
```

<a id="api-ef20fe939c8d"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Desktop.Input.Pointers.PointerInput.Equals(System.Object)`

Tests equality using the generated value-equality contract for PointerInput.

```csharp
public override bool CP.ReactiveUI.Primitives.Windows.Desktop.Input.Pointers.PointerInput.Equals(object? obj)
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Input/Pointers/PointerInput.cs:15`.

- `obj` (`object?`): The obj supplied to this call.

```csharp
internal static class ApiExample
{
    internal static global::System.IDisposable Call(global::CP.ReactiveUI.Primitives.Windows.Desktop.Input.Pointers.PointerInput receiver, global::System.Object? @obj, global::System.IObserver<global::System.Boolean> operationObserver)
    {
        return global::CP.ReactiveUI.Primitives.Windows.Operations.WindowsOperation.From(() => receiver.@Equals(@obj)).Select(value => value).Observe().Subscribe(operationObserver);
    }
}
```

<a id="api-eb79d2e97235"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Desktop.Input.Pointers.PointerInput.GetHashCode`

Computes a hash code consistent with the generated value-equality contract for PointerInput.

```csharp
public override int CP.ReactiveUI.Primitives.Windows.Desktop.Input.Pointers.PointerInput.GetHashCode()
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Input/Pointers/PointerInput.cs:15`.

```csharp
internal static class ApiExample
{
    internal static global::System.IDisposable Call(global::CP.ReactiveUI.Primitives.Windows.Desktop.Input.Pointers.PointerInput receiver, global::System.IObserver<global::System.Int32> operationObserver)
    {
        return global::CP.ReactiveUI.Primitives.Windows.Operations.WindowsOperation.From(() => receiver.@GetHashCode()).Select(value => value).Observe().Subscribe(operationObserver);
    }
}
```

<a id="api-d2e7bee71fb5"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Desktop.Input.Pointers.PointerInput.ToString`

Formats the value using the generated PointerInput representation.

```csharp
public override string CP.ReactiveUI.Primitives.Windows.Desktop.Input.Pointers.PointerInput.ToString()
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Input/Pointers/PointerInput.cs:15`.

```csharp
internal static class ApiExample
{
    internal static global::System.IDisposable Call(global::CP.ReactiveUI.Primitives.Windows.Desktop.Input.Pointers.PointerInput receiver, global::System.IObserver<global::System.String> operationObserver)
    {
        return global::CP.ReactiveUI.Primitives.Windows.Operations.WindowsOperation.From(() => receiver.@ToString()).Select(value => value).Observe().Subscribe(operationObserver);
    }
}
```

<a id="api-53c79a63a59a"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Desktop.Input.Pointers.PointerInput.op_Equality(CP.ReactiveUI.Primitives.Windows.Desktop.Input.Pointers.PointerInput,CP.ReactiveUI.Primitives.Windows.Desktop.Input.Pointers.PointerInput)`

Tests whether both operands have equal component values.

```csharp
public static bool CP.ReactiveUI.Primitives.Windows.Desktop.Input.Pointers.PointerInput.operator ==(CP.ReactiveUI.Primitives.Windows.Desktop.Input.Pointers.PointerInput? left, CP.ReactiveUI.Primitives.Windows.Desktop.Input.Pointers.PointerInput? right)
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Input/Pointers/PointerInput.cs:15`.

- `left` (`CP.ReactiveUI.Primitives.Windows.Desktop.Input.Pointers.PointerInput?`): The left supplied to this call.
- `right` (`CP.ReactiveUI.Primitives.Windows.Desktop.Input.Pointers.PointerInput?`): The right supplied to this call.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Desktop.Input.Pointers.PointerInput? @left, global::CP.ReactiveUI.Primitives.Windows.Desktop.Input.Pointers.PointerInput? @right)
    {
        _ = @left == @right;
    }
}
```

<a id="api-a9dcce8d2b14"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Desktop.Input.Pointers.PointerInput.op_Inequality(CP.ReactiveUI.Primitives.Windows.Desktop.Input.Pointers.PointerInput,CP.ReactiveUI.Primitives.Windows.Desktop.Input.Pointers.PointerInput)`

Tests whether the operands have different component values.

```csharp
public static bool CP.ReactiveUI.Primitives.Windows.Desktop.Input.Pointers.PointerInput.operator !=(CP.ReactiveUI.Primitives.Windows.Desktop.Input.Pointers.PointerInput? left, CP.ReactiveUI.Primitives.Windows.Desktop.Input.Pointers.PointerInput? right)
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Input/Pointers/PointerInput.cs:15`.

- `left` (`CP.ReactiveUI.Primitives.Windows.Desktop.Input.Pointers.PointerInput?`): The left supplied to this call.
- `right` (`CP.ReactiveUI.Primitives.Windows.Desktop.Input.Pointers.PointerInput?`): The right supplied to this call.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Desktop.Input.Pointers.PointerInput? @left, global::CP.ReactiveUI.Primitives.Windows.Desktop.Input.Pointers.PointerInput? @right)
    {
        _ = @left != @right;
    }
}
```

<a id="api-cc9583d5e2c0"></a>

## `P:CP.ReactiveUI.Primitives.Windows.Desktop.Input.Pointers.PointerInput.Action`

Gets what the pointer did.

```csharp
public CP.ReactiveUI.Primitives.Windows.Desktop.Input.Pointers.PointerAction CP.ReactiveUI.Primitives.Windows.Desktop.Input.Pointers.PointerInput.Action { get; init; }
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Input/Pointers/PointerInput.cs:21`.


Configuration: supply this init-only property in an object initializer when creating the containing instance.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Desktop.Input.Pointers.PointerInput receiver)
    {
        _ = receiver.@Action;
    }
}
```

<a id="api-41ae3ffffc28"></a>

## `P:CP.ReactiveUI.Primitives.Windows.Desktop.Input.Pointers.PointerInput.ContactArea`

Gets the screen area that a finger covers, in pixels, or null when the device does not report it.

```csharp
public CP.ReactiveUI.Primitives.Windows.Native.Structs.NativeRect? CP.ReactiveUI.Primitives.Windows.Desktop.Input.Pointers.PointerInput.ContactArea { get; init; }
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Input/Pointers/PointerInput.cs:57`.


Configuration: supply this init-only property in an object initializer when creating the containing instance.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Desktop.Input.Pointers.PointerInput receiver)
    {
        _ = receiver.@ContactArea;
    }
}
```

<a id="api-f2da2b27fdfc"></a>

## `P:CP.ReactiveUI.Primitives.Windows.Desktop.Input.Pointers.PointerInput.Device`

Gets the kind of device.

```csharp
public CP.ReactiveUI.Primitives.Windows.Desktop.Input.Pointers.PointerDeviceKind CP.ReactiveUI.Primitives.Windows.Desktop.Input.Pointers.PointerInput.Device { get; init; }
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Input/Pointers/PointerInput.cs:24`.


Configuration: supply this init-only property in an object initializer when creating the containing instance.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Desktop.Input.Pointers.PointerInput receiver)
    {
        _ = receiver.@Device;
    }
}
```

<a id="api-783eb1f750a5"></a>

## `P:CP.ReactiveUI.Primitives.Windows.Desktop.Input.Pointers.PointerInput.IsCanceled`

Gets a value indicating whether the interaction ended abnormally, so that its effects should be undone.

```csharp
public bool CP.ReactiveUI.Primitives.Windows.Desktop.Input.Pointers.PointerInput.IsCanceled { get; init; }
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Input/Pointers/PointerInput.cs:42`.


Configuration: supply this init-only property in an object initializer when creating the containing instance.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Desktop.Input.Pointers.PointerInput receiver)
    {
        _ = receiver.@IsCanceled;
    }
}
```

<a id="api-89b889a8bcf0"></a>

## `P:CP.ReactiveUI.Primitives.Windows.Desktop.Input.Pointers.PointerInput.IsConfident`

Gets a value indicating whether the device is confident that the input is intended, and no palm for example.

```csharp
public bool CP.ReactiveUI.Primitives.Windows.Desktop.Input.Pointers.PointerInput.IsConfident { get; init; }
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Input/Pointers/PointerInput.cs:39`.


Configuration: supply this init-only property in an object initializer when creating the containing instance.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Desktop.Input.Pointers.PointerInput receiver)
    {
        _ = receiver.@IsConfident;
    }
}
```

<a id="api-fcb224e927f1"></a>

## `P:CP.ReactiveUI.Primitives.Windows.Desktop.Input.Pointers.PointerInput.IsInContact`

Gets a value indicating whether the pointer touches the screen. This can also be so for F:CP.ReactiveUI.Primitives.Windows.Desktop.Input.Pointers.PointerAction.CaptureLost.

```csharp
public bool CP.ReactiveUI.Primitives.Windows.Desktop.Input.Pointers.PointerInput.IsInContact { get; init; }
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Input/Pointers/PointerInput.cs:33`.


Configuration: supply this init-only property in an object initializer when creating the containing instance.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Desktop.Input.Pointers.PointerInput receiver)
    {
        _ = receiver.@IsInContact;
    }
}
```

<a id="api-83c6b2e7afbe"></a>

## `P:CP.ReactiveUI.Primitives.Windows.Desktop.Input.Pointers.PointerInput.IsPrimary`

Gets a value indicating whether this is the pointer that Windows also translates to mouse input.

```csharp
public bool CP.ReactiveUI.Primitives.Windows.Desktop.Input.Pointers.PointerInput.IsPrimary { get; init; }
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Input/Pointers/PointerInput.cs:36`.


Configuration: supply this init-only property in an object initializer when creating the containing instance.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Desktop.Input.Pointers.PointerInput receiver)
    {
        _ = receiver.@IsPrimary;
    }
}
```

<a id="api-6198be699406"></a>

## `P:CP.ReactiveUI.Primitives.Windows.Desktop.Input.Pointers.PointerInput.PenButtons`

Gets the buttons of a pen.

```csharp
public CP.ReactiveUI.Primitives.Windows.Desktop.Input.Pointers.PenButtons CP.ReactiveUI.Primitives.Windows.Desktop.Input.Pointers.PointerInput.PenButtons { get; init; }
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Input/Pointers/PointerInput.cs:60`.


Configuration: supply this init-only property in an object initializer when creating the containing instance.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Desktop.Input.Pointers.PointerInput receiver)
    {
        _ = receiver.@PenButtons;
    }
}
```

<a id="api-fc80b7fb12c4"></a>

## `P:CP.ReactiveUI.Primitives.Windows.Desktop.Input.Pointers.PointerInput.PointerId`

Gets the identifier of the pointer, which stays the same until the pointer goes out of range.

```csharp
public uint CP.ReactiveUI.Primitives.Windows.Desktop.Input.Pointers.PointerInput.PointerId { get; init; }
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Input/Pointers/PointerInput.cs:18`.


Configuration: supply this init-only property in an object initializer when creating the containing instance.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Desktop.Input.Pointers.PointerInput receiver)
    {
        _ = receiver.@PointerId;
    }
}
```

<a id="api-a961d2ab1745"></a>

## `P:CP.ReactiveUI.Primitives.Windows.Desktop.Input.Pointers.PointerInput.Position`

Gets the position on the screen, in pixels.

```csharp
public CP.ReactiveUI.Primitives.Windows.Native.Structs.NativePoint CP.ReactiveUI.Primitives.Windows.Desktop.Input.Pointers.PointerInput.Position { get; init; }
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Input/Pointers/PointerInput.cs:27`.


Configuration: supply this init-only property in an object initializer when creating the containing instance.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Desktop.Input.Pointers.PointerInput receiver)
    {
        _ = receiver.@Position;
    }
}
```

<a id="api-f04a1fd51c92"></a>

## `P:CP.ReactiveUI.Primitives.Windows.Desktop.Input.Pointers.PointerInput.Pressure`

Gets the pressure from 0 to 1, or null when the device does not report it.

```csharp
public double? CP.ReactiveUI.Primitives.Windows.Desktop.Input.Pointers.PointerInput.Pressure { get; init; }
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Input/Pointers/PointerInput.cs:45`.


Configuration: supply this init-only property in an object initializer when creating the containing instance.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Desktop.Input.Pointers.PointerInput receiver)
    {
        _ = receiver.@Pressure;
    }
}
```

<a id="api-056a9670aaac"></a>

## `P:CP.ReactiveUI.Primitives.Windows.Desktop.Input.Pointers.PointerInput.Rotation`

Gets the clockwise rotation from 0 to 359 degrees, or null when the device does not report it.

```csharp
public int? CP.ReactiveUI.Primitives.Windows.Desktop.Input.Pointers.PointerInput.Rotation { get; init; }
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Input/Pointers/PointerInput.cs:48`.


Configuration: supply this init-only property in an object initializer when creating the containing instance.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Desktop.Input.Pointers.PointerInput receiver)
    {
        _ = receiver.@Rotation;
    }
}
```

<a id="api-9e395cf10148"></a>

## `P:CP.ReactiveUI.Primitives.Windows.Desktop.Input.Pointers.PointerInput.TiltX`

Gets the tilt of a pen to the right, from -90 to 90 degrees, or null when the device does not report it.

```csharp
public int? CP.ReactiveUI.Primitives.Windows.Desktop.Input.Pointers.PointerInput.TiltX { get; init; }
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Input/Pointers/PointerInput.cs:51`.


Configuration: supply this init-only property in an object initializer when creating the containing instance.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Desktop.Input.Pointers.PointerInput receiver)
    {
        _ = receiver.@TiltX;
    }
}
```

<a id="api-23db21741dad"></a>

## `P:CP.ReactiveUI.Primitives.Windows.Desktop.Input.Pointers.PointerInput.TiltY`

Gets the tilt of a pen toward the user, from -90 to 90 degrees, or null when the device does not report it.

```csharp
public int? CP.ReactiveUI.Primitives.Windows.Desktop.Input.Pointers.PointerInput.TiltY { get; init; }
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Input/Pointers/PointerInput.cs:54`.


Configuration: supply this init-only property in an object initializer when creating the containing instance.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Desktop.Input.Pointers.PointerInput receiver)
    {
        _ = receiver.@TiltY;
    }
}
```

<a id="api-e4ff32a98b42"></a>

## `P:CP.ReactiveUI.Primitives.Windows.Desktop.Input.Pointers.PointerInput.Timestamp`

Gets the local time of the input.

```csharp
public System.DateTimeOffset CP.ReactiveUI.Primitives.Windows.Desktop.Input.Pointers.PointerInput.Timestamp { get; init; }
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Input/Pointers/PointerInput.cs:30`.


Configuration: supply this init-only property in an object initializer when creating the containing instance.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Desktop.Input.Pointers.PointerInput receiver)
    {
        _ = receiver.@Timestamp;
    }
}
```
