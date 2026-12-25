<!-- GENERATED PUBLIC API REFERENCE: tools/generate-api-reference.cs -->

<a href="../../README.md">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="../../assets/branding/logo-dark.svg">
    <source media="(prefers-color-scheme: light)" srcset="../../assets/branding/logo-light.svg">
    <img alt="CP.ReactiveUI.Primitives.Windows" src="../../assets/branding/logo-light.svg" height="64">
  </picture>
</a>

# CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Structs.KeyboardLayout

Package: `CP.ReactiveUI.Primitives.Windows.Reactive`. [API index](../api-reference-generated.md).

## Callable members

- [M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Structs.KeyboardLayout.#ctor(System.Int64)](#api-6d7c31a7b88c)
- [M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Structs.KeyboardLayout.#ctor](#api-030777cae336)
- [M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Structs.KeyboardLayout.Deconstruct(System.Int64@)](#api-e63fff621b64)
- [M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Structs.KeyboardLayout.Equals(CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Structs.KeyboardLayout)](#api-a3c3a0fae4da)
- [M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Structs.KeyboardLayout.Equals(System.Object)](#api-d81353b81ddb)
- [M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Structs.KeyboardLayout.GetHashCode](#api-58b3d9e88765)
- [M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Structs.KeyboardLayout.ToString](#api-d37de2c541a1)
- [M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Structs.KeyboardLayout.op_Equality(CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Structs.KeyboardLayout,CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Structs.KeyboardLayout)](#api-15fea9f2081b)
- [M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Structs.KeyboardLayout.op_Inequality(CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Structs.KeyboardLayout,CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Structs.KeyboardLayout)](#api-3f3a258b9924)
- [P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Structs.KeyboardLayout.Culture](#api-1e9189c5058a)
- [P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Structs.KeyboardLayout.Handle](#api-eafcd81e0c7c)
- [P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Structs.KeyboardLayout.LanguageId](#api-07bbaaa9ea3e)

<a id="api-6d7c31a7b88c"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Structs.KeyboardLayout.#ctor(System.Int64)`

An input language with its keyboard layout or input method.

```csharp
public CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Structs.KeyboardLayout.KeyboardLayout(long Handle)
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Input/Structs/KeyboardLayout.cs:20`.

- `Handle` (`long`): The input locale identifier (HKL) of Windows, or zero for the default value. It is a number for the user session, not a handle to close.

```csharp
internal static class ApiExample
{
    internal static void Call(global::System.Int64 @Handle)
    {
        new global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Structs.KeyboardLayout(@Handle);
    }
}
```

<a id="api-030777cae336"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Structs.KeyboardLayout.#ctor`

Creates the default KeyboardLayout value.

```csharp
public CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Structs.KeyboardLayout.KeyboardLayout()
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Input/Structs/KeyboardLayout.cs:20`.

```csharp
internal static class ApiExample
{
    internal static void Call()
    {
        new global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Structs.KeyboardLayout();
    }
}
```

<a id="api-e63fff621b64"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Structs.KeyboardLayout.Deconstruct(System.Int64@)`

Copies the value's components into the corresponding output parameters.

```csharp
public void CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Structs.KeyboardLayout.Deconstruct(out long Handle)
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Input/Structs/KeyboardLayout.cs:20`.

- `Handle` (`long`): The input locale identifier (HKL) of Windows, or zero for the default value. It is a number for the user session, not a handle to close.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Structs.KeyboardLayout receiver, out global::System.Int64 @Handle)
    {
        receiver.@Deconstruct(out @Handle);
    }
}
```

<a id="api-a3c3a0fae4da"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Structs.KeyboardLayout.Equals(CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Structs.KeyboardLayout)`

Tests equality using the generated value-equality contract for KeyboardLayout.

```csharp
public bool CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Structs.KeyboardLayout.Equals(CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Structs.KeyboardLayout other)
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Input/Structs/KeyboardLayout.cs:20`.

- `other` (`CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Structs.KeyboardLayout`): The other supplied to this call.

```csharp
internal static class ApiExample
{
    internal static global::System.IDisposable Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Structs.KeyboardLayout receiver, global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Structs.KeyboardLayout @other, global::System.IObserver<global::System.Boolean> operationObserver)
    {
        return global::CP.ReactiveUI.Primitives.Windows.Operations.WindowsOperation.From(() => receiver.@Equals(@other)).Select(value => value).Observe().Subscribe(operationObserver);
    }
}
```

<a id="api-d81353b81ddb"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Structs.KeyboardLayout.Equals(System.Object)`

Tests equality using the generated value-equality contract for KeyboardLayout.

```csharp
public override bool CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Structs.KeyboardLayout.Equals(object obj)
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Input/Structs/KeyboardLayout.cs:20`.

- `obj` (`object`): The obj supplied to this call.

```csharp
internal static class ApiExample
{
    internal static global::System.IDisposable Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Structs.KeyboardLayout receiver, global::System.Object @obj, global::System.IObserver<global::System.Boolean> operationObserver)
    {
        return global::CP.ReactiveUI.Primitives.Windows.Operations.WindowsOperation.From(() => receiver.@Equals(@obj)).Select(value => value).Observe().Subscribe(operationObserver);
    }
}
```

<a id="api-58b3d9e88765"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Structs.KeyboardLayout.GetHashCode`

Computes a hash code consistent with the generated value-equality contract for KeyboardLayout.

```csharp
public override int CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Structs.KeyboardLayout.GetHashCode()
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Input/Structs/KeyboardLayout.cs:20`.

```csharp
internal static class ApiExample
{
    internal static global::System.IDisposable Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Structs.KeyboardLayout receiver, global::System.IObserver<global::System.Int32> operationObserver)
    {
        return global::CP.ReactiveUI.Primitives.Windows.Operations.WindowsOperation.From(() => receiver.@GetHashCode()).Select(value => value).Observe().Subscribe(operationObserver);
    }
}
```

<a id="api-d37de2c541a1"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Structs.KeyboardLayout.ToString`

Formats the value using the generated KeyboardLayout representation.

```csharp
public override string CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Structs.KeyboardLayout.ToString()
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Input/Structs/KeyboardLayout.cs:20`.

```csharp
internal static class ApiExample
{
    internal static global::System.IDisposable Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Structs.KeyboardLayout receiver, global::System.IObserver<global::System.String> operationObserver)
    {
        return global::CP.ReactiveUI.Primitives.Windows.Operations.WindowsOperation.From(() => receiver.@ToString()).Select(value => value).Observe().Subscribe(operationObserver);
    }
}
```

<a id="api-15fea9f2081b"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Structs.KeyboardLayout.op_Equality(CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Structs.KeyboardLayout,CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Structs.KeyboardLayout)`

Tests whether both operands have equal component values.

```csharp
public static bool CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Structs.KeyboardLayout.operator ==(CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Structs.KeyboardLayout left, CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Structs.KeyboardLayout right)
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Input/Structs/KeyboardLayout.cs:20`.

- `left` (`CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Structs.KeyboardLayout`): The left supplied to this call.
- `right` (`CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Structs.KeyboardLayout`): The right supplied to this call.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Structs.KeyboardLayout @left, global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Structs.KeyboardLayout @right)
    {
        _ = @left == @right;
    }
}
```

<a id="api-3f3a258b9924"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Structs.KeyboardLayout.op_Inequality(CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Structs.KeyboardLayout,CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Structs.KeyboardLayout)`

Tests whether the operands have different component values.

```csharp
public static bool CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Structs.KeyboardLayout.operator !=(CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Structs.KeyboardLayout left, CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Structs.KeyboardLayout right)
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Input/Structs/KeyboardLayout.cs:20`.

- `left` (`CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Structs.KeyboardLayout`): The left supplied to this call.
- `right` (`CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Structs.KeyboardLayout`): The right supplied to this call.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Structs.KeyboardLayout @left, global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Structs.KeyboardLayout @right)
    {
        _ = @left != @right;
    }
}
```

<a id="api-1e9189c5058a"></a>

## `P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Structs.KeyboardLayout.Culture`

Gets the culture of the language, or null when .NET does not know the language identifier. It is always null in applications with invariant globalization.

```csharp
public System.Globalization.CultureInfo? CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Structs.KeyboardLayout.Culture { get; }
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Input/Structs/KeyboardLayout.cs:32`.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Structs.KeyboardLayout receiver)
    {
        _ = receiver.@Culture;
    }
}
```

<a id="api-eafcd81e0c7c"></a>

## `P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Structs.KeyboardLayout.Handle`

Gets or initializes the input locale identifier (HKL) of Windows, or zero for the default value. It is a number for the user session, not a handle to close.

```csharp
public long CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Structs.KeyboardLayout.Handle { get; init; }
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Input/Structs/KeyboardLayout.cs:20`.


Configuration: supply this init-only property in an object initializer when creating the containing instance.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Structs.KeyboardLayout receiver)
    {
        _ = receiver.@Handle;
    }
}
```

<a id="api-07bbaaa9ea3e"></a>

## `P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Structs.KeyboardLayout.LanguageId`

Gets the language identifier (LANGID).

```csharp
public int CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Structs.KeyboardLayout.LanguageId { get; }
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Input/Structs/KeyboardLayout.cs:26`.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Structs.KeyboardLayout receiver)
    {
        _ = receiver.@LanguageId;
    }
}
```
