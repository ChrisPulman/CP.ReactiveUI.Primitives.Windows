<!-- GENERATED PUBLIC API REFERENCE: tools/generate-api-reference.cs -->

<a href="../../README.md">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="../../assets/branding/logo-dark.svg">
    <source media="(prefers-color-scheme: light)" srcset="../../assets/branding/logo-light.svg">
    <img alt="CP.ReactiveUI.Primitives.Windows" src="../../assets/branding/logo-light.svg" height="64">
  </picture>
</a>

# CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Appearance.AccessibilitySnapshot

Package: `CP.ReactiveUI.Primitives.Windows.Reactive`. [API index](../api-reference-generated.md).

## Callable members

- [M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Appearance.AccessibilitySnapshot.#ctor](#api-7cabf8fb0f03)
- [M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Appearance.AccessibilitySnapshot.Equals(CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Appearance.AccessibilitySnapshot)](#api-91f78f382657)
- [M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Appearance.AccessibilitySnapshot.Equals(System.Object)](#api-7819b3174959)
- [M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Appearance.AccessibilitySnapshot.GetHashCode](#api-c7980e2c7cd1)
- [M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Appearance.AccessibilitySnapshot.ToString](#api-20abd820eda3)
- [M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Appearance.AccessibilitySnapshot.op_Equality(CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Appearance.AccessibilitySnapshot,CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Appearance.AccessibilitySnapshot)](#api-88513cabfadd)
- [M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Appearance.AccessibilitySnapshot.op_Inequality(CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Appearance.AccessibilitySnapshot,CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Appearance.AccessibilitySnapshot)](#api-965bf12c7d6d)
- [P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Appearance.AccessibilitySnapshot.AreAccessKeysUnderlined](#api-daececd926ce)
- [P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Appearance.AccessibilitySnapshot.AreAnimationsEnabled](#api-d92ec8d7fbae)
- [P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Appearance.AccessibilitySnapshot.CaretBlinkInterval](#api-7d5d8e735641)
- [P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Appearance.AccessibilitySnapshot.CaretWidth](#api-c1f7a9ad0f92)
- [P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Appearance.AccessibilitySnapshot.FocusBorderHeight](#api-12cfecbd5666)
- [P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Appearance.AccessibilitySnapshot.FocusBorderWidth](#api-672a8df5946d)
- [P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Appearance.AccessibilitySnapshot.HighContrastScheme](#api-348f0714e58c)
- [P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Appearance.AccessibilitySnapshot.IsHighContrast](#api-127da162d8fa)
- [P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Appearance.AccessibilitySnapshot.IsKeyboardPreferred](#api-25435085dee5)
- [P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Appearance.AccessibilitySnapshot.IsScreenReaderPresent](#api-5b899d14efde)
- [P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Appearance.AccessibilitySnapshot.MessageDuration](#api-f0a8e2ddb099)
- [P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Appearance.AccessibilitySnapshot.TextScaleFactor](#api-8188837e71cd)

<a id="api-7cabf8fb0f03"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Appearance.AccessibilitySnapshot.#ctor`

Creates the default AccessibilitySnapshot value.

```csharp
public CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Appearance.AccessibilitySnapshot.AccessibilitySnapshot()
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Appearance/AccessibilitySnapshot.cs:15`.

```csharp
internal static class ApiExample
{
    internal static void Call()
    {
        new global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Appearance.AccessibilitySnapshot();
    }
}
```

<a id="api-91f78f382657"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Appearance.AccessibilitySnapshot.Equals(CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Appearance.AccessibilitySnapshot)`

Tests equality using the generated value-equality contract for AccessibilitySnapshot.

```csharp
public bool CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Appearance.AccessibilitySnapshot.Equals(CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Appearance.AccessibilitySnapshot? other)
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Appearance/AccessibilitySnapshot.cs:15`.

- `other` (`CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Appearance.AccessibilitySnapshot?`): The other supplied to this call.

```csharp
internal static class ApiExample
{
    internal static global::System.IDisposable Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Appearance.AccessibilitySnapshot receiver, global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Appearance.AccessibilitySnapshot? @other, global::System.IObserver<global::System.Boolean> operationObserver)
    {
        return global::CP.ReactiveUI.Primitives.Windows.Operations.WindowsOperation.From(() => receiver.@Equals(@other)).Select(value => value).Observe().Subscribe(operationObserver);
    }
}
```

<a id="api-7819b3174959"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Appearance.AccessibilitySnapshot.Equals(System.Object)`

Tests equality using the generated value-equality contract for AccessibilitySnapshot.

```csharp
public override bool CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Appearance.AccessibilitySnapshot.Equals(object? obj)
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Appearance/AccessibilitySnapshot.cs:15`.

- `obj` (`object?`): The obj supplied to this call.

```csharp
internal static class ApiExample
{
    internal static global::System.IDisposable Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Appearance.AccessibilitySnapshot receiver, global::System.Object? @obj, global::System.IObserver<global::System.Boolean> operationObserver)
    {
        return global::CP.ReactiveUI.Primitives.Windows.Operations.WindowsOperation.From(() => receiver.@Equals(@obj)).Select(value => value).Observe().Subscribe(operationObserver);
    }
}
```

<a id="api-c7980e2c7cd1"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Appearance.AccessibilitySnapshot.GetHashCode`

Computes a hash code consistent with the generated value-equality contract for AccessibilitySnapshot.

```csharp
public override int CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Appearance.AccessibilitySnapshot.GetHashCode()
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Appearance/AccessibilitySnapshot.cs:15`.

```csharp
internal static class ApiExample
{
    internal static global::System.IDisposable Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Appearance.AccessibilitySnapshot receiver, global::System.IObserver<global::System.Int32> operationObserver)
    {
        return global::CP.ReactiveUI.Primitives.Windows.Operations.WindowsOperation.From(() => receiver.@GetHashCode()).Select(value => value).Observe().Subscribe(operationObserver);
    }
}
```

<a id="api-20abd820eda3"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Appearance.AccessibilitySnapshot.ToString`

Formats the value using the generated AccessibilitySnapshot representation.

```csharp
public override string CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Appearance.AccessibilitySnapshot.ToString()
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Appearance/AccessibilitySnapshot.cs:15`.

```csharp
internal static class ApiExample
{
    internal static global::System.IDisposable Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Appearance.AccessibilitySnapshot receiver, global::System.IObserver<global::System.String> operationObserver)
    {
        return global::CP.ReactiveUI.Primitives.Windows.Operations.WindowsOperation.From(() => receiver.@ToString()).Select(value => value).Observe().Subscribe(operationObserver);
    }
}
```

<a id="api-88513cabfadd"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Appearance.AccessibilitySnapshot.op_Equality(CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Appearance.AccessibilitySnapshot,CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Appearance.AccessibilitySnapshot)`

Tests whether both operands have equal component values.

```csharp
public static bool CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Appearance.AccessibilitySnapshot.operator ==(CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Appearance.AccessibilitySnapshot? left, CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Appearance.AccessibilitySnapshot? right)
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Appearance/AccessibilitySnapshot.cs:15`.

- `left` (`CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Appearance.AccessibilitySnapshot?`): The left supplied to this call.
- `right` (`CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Appearance.AccessibilitySnapshot?`): The right supplied to this call.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Appearance.AccessibilitySnapshot? @left, global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Appearance.AccessibilitySnapshot? @right)
    {
        _ = @left == @right;
    }
}
```

<a id="api-965bf12c7d6d"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Appearance.AccessibilitySnapshot.op_Inequality(CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Appearance.AccessibilitySnapshot,CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Appearance.AccessibilitySnapshot)`

Tests whether the operands have different component values.

```csharp
public static bool CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Appearance.AccessibilitySnapshot.operator !=(CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Appearance.AccessibilitySnapshot? left, CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Appearance.AccessibilitySnapshot? right)
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Appearance/AccessibilitySnapshot.cs:15`.

- `left` (`CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Appearance.AccessibilitySnapshot?`): The left supplied to this call.
- `right` (`CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Appearance.AccessibilitySnapshot?`): The right supplied to this call.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Appearance.AccessibilitySnapshot? @left, global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Appearance.AccessibilitySnapshot? @right)
    {
        _ = @left != @right;
    }
}
```

<a id="api-daececd926ce"></a>

## `P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Appearance.AccessibilitySnapshot.AreAccessKeysUnderlined`

Gets a value indicating whether access keys are always underlined.

```csharp
public bool CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Appearance.AccessibilitySnapshot.AreAccessKeysUnderlined { get; init; }
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Appearance/AccessibilitySnapshot.cs:30`.


Configuration: supply this init-only property in an object initializer when creating the containing instance.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Appearance.AccessibilitySnapshot receiver)
    {
        _ = receiver.@AreAccessKeysUnderlined;
    }
}
```

<a id="api-d92ec8d7fbae"></a>

## `P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Appearance.AccessibilitySnapshot.AreAnimationsEnabled`

Gets a value indicating whether animations inside windows are allowed.

```csharp
public bool CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Appearance.AccessibilitySnapshot.AreAnimationsEnabled { get; init; }
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Appearance/AccessibilitySnapshot.cs:18`.


Configuration: supply this init-only property in an object initializer when creating the containing instance.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Appearance.AccessibilitySnapshot receiver)
    {
        _ = receiver.@AreAnimationsEnabled;
    }
}
```

<a id="api-7d5d8e735641"></a>

## `P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Appearance.AccessibilitySnapshot.CaretBlinkInterval`

Gets the time between two changes of the caret, or null when the caret does not blink.

```csharp
public System.TimeSpan? CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Appearance.AccessibilitySnapshot.CaretBlinkInterval { get; init; }
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Appearance/AccessibilitySnapshot.cs:48`.


Configuration: supply this init-only property in an object initializer when creating the containing instance.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Appearance.AccessibilitySnapshot receiver)
    {
        _ = receiver.@CaretBlinkInterval;
    }
}
```

<a id="api-c1f7a9ad0f92"></a>

## `P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Appearance.AccessibilitySnapshot.CaretWidth`

Gets the width of the caret in pixels.

```csharp
public int CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Appearance.AccessibilitySnapshot.CaretWidth { get; init; }
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Appearance/AccessibilitySnapshot.cs:45`.


Configuration: supply this init-only property in an object initializer when creating the containing instance.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Appearance.AccessibilitySnapshot receiver)
    {
        _ = receiver.@CaretWidth;
    }
}
```

<a id="api-12cfecbd5666"></a>

## `P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Appearance.AccessibilitySnapshot.FocusBorderHeight`

Gets the height in pixels of the top and bottom edges of the focus rectangle.

```csharp
public int CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Appearance.AccessibilitySnapshot.FocusBorderHeight { get; init; }
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Appearance/AccessibilitySnapshot.cs:42`.


Configuration: supply this init-only property in an object initializer when creating the containing instance.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Appearance.AccessibilitySnapshot receiver)
    {
        _ = receiver.@FocusBorderHeight;
    }
}
```

<a id="api-672a8df5946d"></a>

## `P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Appearance.AccessibilitySnapshot.FocusBorderWidth`

Gets the width in pixels of the left and right edges of the focus rectangle.

```csharp
public int CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Appearance.AccessibilitySnapshot.FocusBorderWidth { get; init; }
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Appearance/AccessibilitySnapshot.cs:39`.


Configuration: supply this init-only property in an object initializer when creating the containing instance.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Appearance.AccessibilitySnapshot receiver)
    {
        _ = receiver.@FocusBorderWidth;
    }
}
```

<a id="api-348f0714e58c"></a>

## `P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Appearance.AccessibilitySnapshot.HighContrastScheme`

Gets the name of the active contrast theme, or null when none is active.

```csharp
public string? CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Appearance.AccessibilitySnapshot.HighContrastScheme { get; init; }
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Appearance/AccessibilitySnapshot.cs:24`.


Configuration: supply this init-only property in an object initializer when creating the containing instance.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Appearance.AccessibilitySnapshot receiver)
    {
        _ = receiver.@HighContrastScheme;
    }
}
```

<a id="api-127da162d8fa"></a>

## `P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Appearance.AccessibilitySnapshot.IsHighContrast`

Gets a value indicating whether a contrast theme is active.

```csharp
public bool CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Appearance.AccessibilitySnapshot.IsHighContrast { get; init; }
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Appearance/AccessibilitySnapshot.cs:21`.


Configuration: supply this init-only property in an object initializer when creating the containing instance.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Appearance.AccessibilitySnapshot receiver)
    {
        _ = receiver.@IsHighContrast;
    }
}
```

<a id="api-25435085dee5"></a>

## `P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Appearance.AccessibilitySnapshot.IsKeyboardPreferred`

Gets a value indicating whether the user prefers the keyboard to the mouse.

```csharp
public bool CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Appearance.AccessibilitySnapshot.IsKeyboardPreferred { get; init; }
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Appearance/AccessibilitySnapshot.cs:33`.


Configuration: supply this init-only property in an object initializer when creating the containing instance.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Appearance.AccessibilitySnapshot receiver)
    {
        _ = receiver.@IsKeyboardPreferred;
    }
}
```

<a id="api-5b899d14efde"></a>

## `P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Appearance.AccessibilitySnapshot.IsScreenReaderPresent`

Gets a value indicating whether a screen reader announced itself to Windows. Narrator does not.

```csharp
public bool CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Appearance.AccessibilitySnapshot.IsScreenReaderPresent { get; init; }
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Appearance/AccessibilitySnapshot.cs:27`.


Configuration: supply this init-only property in an object initializer when creating the containing instance.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Appearance.AccessibilitySnapshot receiver)
    {
        _ = receiver.@IsScreenReaderPresent;
    }
}
```

<a id="api-f0a8e2ddb099"></a>

## `P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Appearance.AccessibilitySnapshot.MessageDuration`

Gets the time for which a message that disappears by itself should stay.

```csharp
public System.TimeSpan CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Appearance.AccessibilitySnapshot.MessageDuration { get; init; }
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Appearance/AccessibilitySnapshot.cs:51`.


Configuration: supply this init-only property in an object initializer when creating the containing instance.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Appearance.AccessibilitySnapshot receiver)
    {
        _ = receiver.@MessageDuration;
    }
}
```

<a id="api-8188837e71cd"></a>

## `P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Appearance.AccessibilitySnapshot.TextScaleFactor`

Gets the factor from 1 to 2.25 by which the user enlarges text. It does not include the display scale.

```csharp
public double CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Appearance.AccessibilitySnapshot.TextScaleFactor { get; init; }
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Appearance/AccessibilitySnapshot.cs:36`.


Configuration: supply this init-only property in an object initializer when creating the containing instance.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Appearance.AccessibilitySnapshot receiver)
    {
        _ = receiver.@TextScaleFactor;
    }
}
```
