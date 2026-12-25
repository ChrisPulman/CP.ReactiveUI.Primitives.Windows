<!-- GENERATED PUBLIC API REFERENCE: tools/generate-api-reference.cs -->

<a href="../../README.md">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="../../assets/branding/logo-dark.svg">
    <source media="(prefers-color-scheme: light)" srcset="../../assets/branding/logo-light.svg">
    <img alt="CP.ReactiveUI.Primitives.Windows" src="../../assets/branding/logo-light.svg" height="64">
  </picture>
</a>

# CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Keyboard.HotKey

Package: `CP.ReactiveUI.Primitives.Windows.Reactive`. [API index](../api-reference-generated.md).

## Callable members

- [M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Keyboard.HotKey.#ctor(CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Keyboard.HotKeyModifiers,CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Enums.VirtualKeyCode)](#api-b9acd7bf6663)
- [M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Keyboard.HotKey.#ctor](#api-cb3ae89b92c5)
- [M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Keyboard.HotKey.Deconstruct(CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Keyboard.HotKeyModifiers@,CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Enums.VirtualKeyCode@)](#api-ea3d22f3ceb8)
- [M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Keyboard.HotKey.Equals(CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Keyboard.HotKey)](#api-0043db600a47)
- [M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Keyboard.HotKey.Equals(System.Object)](#api-e733d8c595a0)
- [M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Keyboard.HotKey.GetHashCode](#api-4bd9f9868813)
- [M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Keyboard.HotKey.Parse(System.String)](#api-88d244f8a6be)
- [M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Keyboard.HotKey.ToDisplayText](#api-8d636eb9785f)
- [M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Keyboard.HotKey.ToString](#api-a904fc7f54e5)
- [M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Keyboard.HotKey.TryParse(System.String,CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Keyboard.HotKey@)](#api-c0ab05fc7c81)
- [M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Keyboard.HotKey.op_Equality(CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Keyboard.HotKey,CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Keyboard.HotKey)](#api-2567cd6e80c3)
- [M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Keyboard.HotKey.op_Inequality(CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Keyboard.HotKey,CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Keyboard.HotKey)](#api-96b3f6ac3526)
- [P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Keyboard.HotKey.IsValid](#api-05f8ae5e2efa)
- [P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Keyboard.HotKey.Key](#api-e2b34a73c556)
- [P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Keyboard.HotKey.Modifiers](#api-1787e46873ce)

<a id="api-b9acd7bf6663"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Keyboard.HotKey.#ctor(CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Keyboard.HotKeyModifiers,CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Enums.VirtualKeyCode)`

A key with its modifier keys, such as Ctrl+Alt+F5.

```csharp
public CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Keyboard.HotKey.HotKey(CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Keyboard.HotKeyModifiers Modifiers, CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Enums.VirtualKeyCode Key)
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Input/Keyboard/HotKey.cs:21`.

- `Modifiers` (`CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Keyboard.HotKeyModifiers`): The modifier keys.
- `Key` (`CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Enums.VirtualKeyCode`): The key, which is not a modifier key itself.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Keyboard.HotKeyModifiers @Modifiers, global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Enums.VirtualKeyCode @Key)
    {
        new global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Keyboard.HotKey(@Modifiers, @Key);
    }
}
```

<a id="api-cb3ae89b92c5"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Keyboard.HotKey.#ctor`

Creates the default HotKey value.

```csharp
public CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Keyboard.HotKey.HotKey()
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Input/Keyboard/HotKey.cs:21`.

```csharp
internal static class ApiExample
{
    internal static void Call()
    {
        new global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Keyboard.HotKey();
    }
}
```

<a id="api-ea3d22f3ceb8"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Keyboard.HotKey.Deconstruct(CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Keyboard.HotKeyModifiers@,CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Enums.VirtualKeyCode@)`

Copies the value's components into the corresponding output parameters.

```csharp
public void CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Keyboard.HotKey.Deconstruct(out CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Keyboard.HotKeyModifiers Modifiers, out CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Enums.VirtualKeyCode Key)
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Input/Keyboard/HotKey.cs:21`.

- `Modifiers` (`CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Keyboard.HotKeyModifiers`): The modifier keys.
- `Key` (`CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Enums.VirtualKeyCode`): The key, which is not a modifier key itself.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Keyboard.HotKey receiver, out global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Keyboard.HotKeyModifiers @Modifiers, out global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Enums.VirtualKeyCode @Key)
    {
        receiver.@Deconstruct(out @Modifiers, out @Key);
    }
}
```

<a id="api-0043db600a47"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Keyboard.HotKey.Equals(CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Keyboard.HotKey)`

Tests equality using the generated value-equality contract for HotKey.

```csharp
public bool CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Keyboard.HotKey.Equals(CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Keyboard.HotKey other)
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Input/Keyboard/HotKey.cs:21`.

- `other` (`CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Keyboard.HotKey`): The other supplied to this call.

```csharp
internal static class ApiExample
{
    internal static global::System.IDisposable Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Keyboard.HotKey receiver, global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Keyboard.HotKey @other, global::System.IObserver<global::System.Boolean> operationObserver)
    {
        return global::CP.ReactiveUI.Primitives.Windows.Operations.WindowsOperation.From(() => receiver.@Equals(@other)).Select(value => value).Observe().Subscribe(operationObserver);
    }
}
```

<a id="api-e733d8c595a0"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Keyboard.HotKey.Equals(System.Object)`

Tests equality using the generated value-equality contract for HotKey.

```csharp
public override bool CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Keyboard.HotKey.Equals(object obj)
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Input/Keyboard/HotKey.cs:21`.

- `obj` (`object`): The obj supplied to this call.

```csharp
internal static class ApiExample
{
    internal static global::System.IDisposable Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Keyboard.HotKey receiver, global::System.Object @obj, global::System.IObserver<global::System.Boolean> operationObserver)
    {
        return global::CP.ReactiveUI.Primitives.Windows.Operations.WindowsOperation.From(() => receiver.@Equals(@obj)).Select(value => value).Observe().Subscribe(operationObserver);
    }
}
```

<a id="api-4bd9f9868813"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Keyboard.HotKey.GetHashCode`

Computes a hash code consistent with the generated value-equality contract for HotKey.

```csharp
public override int CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Keyboard.HotKey.GetHashCode()
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Input/Keyboard/HotKey.cs:21`.

```csharp
internal static class ApiExample
{
    internal static global::System.IDisposable Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Keyboard.HotKey receiver, global::System.IObserver<global::System.Int32> operationObserver)
    {
        return global::CP.ReactiveUI.Primitives.Windows.Operations.WindowsOperation.From(() => receiver.@GetHashCode()).Select(value => value).Observe().Subscribe(operationObserver);
    }
}
```

<a id="api-88d244f8a6be"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Keyboard.HotKey.Parse(System.String)`

Reads a hot key from text such as Ctrl+Alt+F5, without regard to case or order.

```csharp
public static CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Keyboard.HotKey CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Keyboard.HotKey.Parse(string text)
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Input/Keyboard/HotKey.cs:61`.

- `text` (`string`): The keys, separated by plus signs.

```csharp
internal static class ApiExample
{
    internal static global::System.IDisposable Call(global::System.String @text, global::System.IObserver<global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Keyboard.HotKey> operationObserver)
    {
        return global::CP.ReactiveUI.Primitives.Windows.Operations.WindowsOperation.From(() => global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Keyboard.HotKey.@Parse(@text)).Select(value => value).Observe().Subscribe(operationObserver);
    }
}
```

<a id="api-8d636eb9785f"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Keyboard.HotKey.ToDisplayText`

Gets the text to show to the user, with the key names of the current keyboard layout.

```csharp
public string CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Keyboard.HotKey.ToDisplayText()
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Input/Keyboard/HotKey.cs:120`.

```csharp
internal static class ApiExample
{
    internal static global::System.IDisposable Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Keyboard.HotKey receiver, global::System.IObserver<global::System.String> operationObserver)
    {
        return global::CP.ReactiveUI.Primitives.Windows.Operations.WindowsOperation.From(() => receiver.@ToDisplayText()).Select(value => value).Observe().Subscribe(operationObserver);
    }
}
```

<a id="api-a904fc7f54e5"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Keyboard.HotKey.ToString`

Gets the text that M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Keyboard.HotKey.Parse(System.String) reads, which does not depend on the language of the user.

```csharp
public override string CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Keyboard.HotKey.ToString()
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Input/Keyboard/HotKey.cs:115`.

```csharp
internal static class ApiExample
{
    internal static global::System.IDisposable Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Keyboard.HotKey receiver, global::System.IObserver<global::System.String> operationObserver)
    {
        return global::CP.ReactiveUI.Primitives.Windows.Operations.WindowsOperation.From(() => receiver.@ToString()).Select(value => value).Observe().Subscribe(operationObserver);
    }
}
```

<a id="api-c0ab05fc7c81"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Keyboard.HotKey.TryParse(System.String,CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Keyboard.HotKey@)`

Reads a hot key from text such as Ctrl+Alt+F5, without regard to case or order. The modifiers are Ctrl, Alt, Shift and Win. The key is a letter, a digit, a name of CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Enums.VirtualKeyCode, or the number of a virtual key with at least two digits.

```csharp
public static bool CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Keyboard.HotKey.TryParse(string? text, out CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Keyboard.HotKey hotKey)
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Input/Keyboard/HotKey.cs:74`.

- `text` (`string?`): The keys, separated by plus signs.
- `hotKey` (`CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Keyboard.HotKey`): The hot key, or the default value.

```csharp
internal static class ApiExample
{
    internal static void Call(global::System.String? @text, out global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Keyboard.HotKey @hotKey)
    {
        _ = global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Keyboard.HotKey.@TryParse(@text, out @hotKey);
    }
}
```

<a id="api-2567cd6e80c3"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Keyboard.HotKey.op_Equality(CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Keyboard.HotKey,CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Keyboard.HotKey)`

Tests whether both operands have equal component values.

```csharp
public static bool CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Keyboard.HotKey.operator ==(CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Keyboard.HotKey left, CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Keyboard.HotKey right)
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Input/Keyboard/HotKey.cs:21`.

- `left` (`CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Keyboard.HotKey`): The left supplied to this call.
- `right` (`CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Keyboard.HotKey`): The right supplied to this call.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Keyboard.HotKey @left, global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Keyboard.HotKey @right)
    {
        _ = @left == @right;
    }
}
```

<a id="api-96b3f6ac3526"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Keyboard.HotKey.op_Inequality(CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Keyboard.HotKey,CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Keyboard.HotKey)`

Tests whether the operands have different component values.

```csharp
public static bool CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Keyboard.HotKey.operator !=(CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Keyboard.HotKey left, CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Keyboard.HotKey right)
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Input/Keyboard/HotKey.cs:21`.

- `left` (`CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Keyboard.HotKey`): The left supplied to this call.
- `right` (`CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Keyboard.HotKey`): The right supplied to this call.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Keyboard.HotKey @left, global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Keyboard.HotKey @right)
    {
        _ = @left != @right;
    }
}
```

<a id="api-05f8ae5e2efa"></a>

## `P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Keyboard.HotKey.IsValid`

Gets a value indicating whether CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Keyboard.HotKeys accepts this combination: known modifiers, and a key that is neither a modifier key nor Caps Lock, Num Lock or Scroll Lock.

```csharp
public bool CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Keyboard.HotKey.IsValid { get; }
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Input/Keyboard/HotKey.cs:54`.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Keyboard.HotKey receiver)
    {
        _ = receiver.@IsValid;
    }
}
```

<a id="api-e2b34a73c556"></a>

## `P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Keyboard.HotKey.Key`

Gets or initializes the key, which is not a modifier key itself.

```csharp
public CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Enums.VirtualKeyCode CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Keyboard.HotKey.Key { get; init; }
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Input/Keyboard/HotKey.cs:21`.


Configuration: supply this init-only property in an object initializer when creating the containing instance.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Keyboard.HotKey receiver)
    {
        _ = receiver.@Key;
    }
}
```

<a id="api-1787e46873ce"></a>

## `P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Keyboard.HotKey.Modifiers`

Gets or initializes the modifier keys.

```csharp
public CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Keyboard.HotKeyModifiers CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Keyboard.HotKey.Modifiers { get; init; }
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Input/Keyboard/HotKey.cs:21`.


Configuration: supply this init-only property in an object initializer when creating the containing instance.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Keyboard.HotKey receiver)
    {
        _ = receiver.@Modifiers;
    }
}
```
