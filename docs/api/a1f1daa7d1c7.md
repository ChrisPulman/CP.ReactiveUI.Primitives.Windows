<!-- GENERATED PUBLIC API REFERENCE: tools/generate-api-reference.cs -->

<a href="../../README.md">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="../../assets/branding/logo-dark.svg">
    <source media="(prefers-color-scheme: light)" srcset="../../assets/branding/logo-light.svg">
    <img alt="CP.ReactiveUI.Primitives.Windows" src="../../assets/branding/logo-light.svg" height="64">
  </picture>
</a>

# CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Structs.LockKeyState

Package: `CP.ReactiveUI.Primitives.Windows.Reactive`. [API index](../api-reference-generated.md).

## Callable members

- [M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Structs.LockKeyState.#ctor(System.Boolean,System.Boolean,System.Boolean)](#api-f6d9ac89a292)
- [M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Structs.LockKeyState.#ctor](#api-7004c18214d4)
- [M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Structs.LockKeyState.Deconstruct(System.Boolean@,System.Boolean@,System.Boolean@)](#api-fb7f4577b155)
- [M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Structs.LockKeyState.Equals(CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Structs.LockKeyState)](#api-0248538334f1)
- [M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Structs.LockKeyState.Equals(System.Object)](#api-1e370127c63b)
- [M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Structs.LockKeyState.GetHashCode](#api-a42ba15bcbfb)
- [M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Structs.LockKeyState.ToString](#api-d38e4ef84eee)
- [M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Structs.LockKeyState.op_Equality(CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Structs.LockKeyState,CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Structs.LockKeyState)](#api-02e454a7fc1a)
- [M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Structs.LockKeyState.op_Inequality(CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Structs.LockKeyState,CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Structs.LockKeyState)](#api-b6ea1bc4fb37)
- [P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Structs.LockKeyState.CapsLock](#api-f0463dd9fc56)
- [P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Structs.LockKeyState.NumLock](#api-74cfa3fc7fa0)
- [P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Structs.LockKeyState.ScrollLock](#api-b9438a61ba03)

<a id="api-f6d9ac89a292"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Structs.LockKeyState.#ctor(System.Boolean,System.Boolean,System.Boolean)`

The state of the lock keys.

```csharp
public CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Structs.LockKeyState.LockKeyState(bool CapsLock, bool NumLock, bool ScrollLock)
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Input/Structs/LockKeyState.cs:18`.

- `CapsLock` (`bool`): Whether Caps Lock is on.
- `NumLock` (`bool`): Whether Num Lock is on.
- `ScrollLock` (`bool`): Whether Scroll Lock is on.

```csharp
internal static class ApiExample
{
    internal static void Call(global::System.Boolean @CapsLock, global::System.Boolean @NumLock, global::System.Boolean @ScrollLock)
    {
        new global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Structs.LockKeyState(@CapsLock, @NumLock, @ScrollLock);
    }
}
```

<a id="api-7004c18214d4"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Structs.LockKeyState.#ctor`

Creates the default LockKeyState value.

```csharp
public CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Structs.LockKeyState.LockKeyState()
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Input/Structs/LockKeyState.cs:18`.

```csharp
internal static class ApiExample
{
    internal static void Call()
    {
        new global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Structs.LockKeyState();
    }
}
```

<a id="api-fb7f4577b155"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Structs.LockKeyState.Deconstruct(System.Boolean@,System.Boolean@,System.Boolean@)`

Copies the value's components into the corresponding output parameters.

```csharp
public void CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Structs.LockKeyState.Deconstruct(out bool CapsLock, out bool NumLock, out bool ScrollLock)
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Input/Structs/LockKeyState.cs:18`.

- `CapsLock` (`bool`): Whether Caps Lock is on.
- `NumLock` (`bool`): Whether Num Lock is on.
- `ScrollLock` (`bool`): Whether Scroll Lock is on.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Structs.LockKeyState receiver, out global::System.Boolean @CapsLock, out global::System.Boolean @NumLock, out global::System.Boolean @ScrollLock)
    {
        receiver.@Deconstruct(out @CapsLock, out @NumLock, out @ScrollLock);
    }
}
```

<a id="api-0248538334f1"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Structs.LockKeyState.Equals(CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Structs.LockKeyState)`

Tests equality using the generated value-equality contract for LockKeyState.

```csharp
public bool CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Structs.LockKeyState.Equals(CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Structs.LockKeyState other)
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Input/Structs/LockKeyState.cs:18`.

- `other` (`CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Structs.LockKeyState`): The other supplied to this call.

```csharp
internal static class ApiExample
{
    internal static global::System.IDisposable Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Structs.LockKeyState receiver, global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Structs.LockKeyState @other, global::System.IObserver<global::System.Boolean> operationObserver)
    {
        return global::CP.ReactiveUI.Primitives.Windows.Operations.WindowsOperation.From(() => receiver.@Equals(@other)).Select(value => value).Observe().Subscribe(operationObserver);
    }
}
```

<a id="api-1e370127c63b"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Structs.LockKeyState.Equals(System.Object)`

Tests equality using the generated value-equality contract for LockKeyState.

```csharp
public override bool CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Structs.LockKeyState.Equals(object obj)
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Input/Structs/LockKeyState.cs:18`.

- `obj` (`object`): The obj supplied to this call.

```csharp
internal static class ApiExample
{
    internal static global::System.IDisposable Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Structs.LockKeyState receiver, global::System.Object @obj, global::System.IObserver<global::System.Boolean> operationObserver)
    {
        return global::CP.ReactiveUI.Primitives.Windows.Operations.WindowsOperation.From(() => receiver.@Equals(@obj)).Select(value => value).Observe().Subscribe(operationObserver);
    }
}
```

<a id="api-a42ba15bcbfb"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Structs.LockKeyState.GetHashCode`

Computes a hash code consistent with the generated value-equality contract for LockKeyState.

```csharp
public override int CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Structs.LockKeyState.GetHashCode()
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Input/Structs/LockKeyState.cs:18`.

```csharp
internal static class ApiExample
{
    internal static global::System.IDisposable Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Structs.LockKeyState receiver, global::System.IObserver<global::System.Int32> operationObserver)
    {
        return global::CP.ReactiveUI.Primitives.Windows.Operations.WindowsOperation.From(() => receiver.@GetHashCode()).Select(value => value).Observe().Subscribe(operationObserver);
    }
}
```

<a id="api-d38e4ef84eee"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Structs.LockKeyState.ToString`

Formats the value using the generated LockKeyState representation.

```csharp
public override string CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Structs.LockKeyState.ToString()
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Input/Structs/LockKeyState.cs:18`.

```csharp
internal static class ApiExample
{
    internal static global::System.IDisposable Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Structs.LockKeyState receiver, global::System.IObserver<global::System.String> operationObserver)
    {
        return global::CP.ReactiveUI.Primitives.Windows.Operations.WindowsOperation.From(() => receiver.@ToString()).Select(value => value).Observe().Subscribe(operationObserver);
    }
}
```

<a id="api-02e454a7fc1a"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Structs.LockKeyState.op_Equality(CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Structs.LockKeyState,CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Structs.LockKeyState)`

Tests whether both operands have equal component values.

```csharp
public static bool CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Structs.LockKeyState.operator ==(CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Structs.LockKeyState left, CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Structs.LockKeyState right)
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Input/Structs/LockKeyState.cs:18`.

- `left` (`CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Structs.LockKeyState`): The left supplied to this call.
- `right` (`CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Structs.LockKeyState`): The right supplied to this call.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Structs.LockKeyState @left, global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Structs.LockKeyState @right)
    {
        _ = @left == @right;
    }
}
```

<a id="api-b6ea1bc4fb37"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Structs.LockKeyState.op_Inequality(CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Structs.LockKeyState,CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Structs.LockKeyState)`

Tests whether the operands have different component values.

```csharp
public static bool CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Structs.LockKeyState.operator !=(CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Structs.LockKeyState left, CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Structs.LockKeyState right)
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Input/Structs/LockKeyState.cs:18`.

- `left` (`CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Structs.LockKeyState`): The left supplied to this call.
- `right` (`CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Structs.LockKeyState`): The right supplied to this call.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Structs.LockKeyState @left, global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Structs.LockKeyState @right)
    {
        _ = @left != @right;
    }
}
```

<a id="api-f0463dd9fc56"></a>

## `P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Structs.LockKeyState.CapsLock`

Gets or initializes whether Caps Lock is on.

```csharp
public bool CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Structs.LockKeyState.CapsLock { get; init; }
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Input/Structs/LockKeyState.cs:18`.


Configuration: supply this init-only property in an object initializer when creating the containing instance.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Structs.LockKeyState receiver)
    {
        _ = receiver.@CapsLock;
    }
}
```

<a id="api-74cfa3fc7fa0"></a>

## `P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Structs.LockKeyState.NumLock`

Gets or initializes whether Num Lock is on.

```csharp
public bool CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Structs.LockKeyState.NumLock { get; init; }
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Input/Structs/LockKeyState.cs:18`.


Configuration: supply this init-only property in an object initializer when creating the containing instance.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Structs.LockKeyState receiver)
    {
        _ = receiver.@NumLock;
    }
}
```

<a id="api-b9438a61ba03"></a>

## `P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Structs.LockKeyState.ScrollLock`

Gets or initializes whether Scroll Lock is on.

```csharp
public bool CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Structs.LockKeyState.ScrollLock { get; init; }
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Input/Structs/LockKeyState.cs:18`.


Configuration: supply this init-only property in an object initializer when creating the containing instance.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Structs.LockKeyState receiver)
    {
        _ = receiver.@ScrollLock;
    }
}
```
