<!-- GENERATED PUBLIC API REFERENCE: tools/generate-api-reference.cs -->

<a href="../../README.md">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="../../assets/branding/logo-dark.svg">
    <source media="(prefers-color-scheme: light)" srcset="../../assets/branding/logo-light.svg">
    <img alt="CP.ReactiveUI.Primitives.Windows" src="../../assets/branding/logo-light.svg" height="64">
  </picture>
</a>

# CP.ReactiveUI.Primitives.Windows.Desktop.Windows.SystemTimeChange

Package: `CP.ReactiveUI.Primitives.Windows`. [API index](../api-reference-generated.md).

## Callable members

- [M:CP.ReactiveUI.Primitives.Windows.Desktop.Windows.SystemTimeChange.#ctor(System.DateTimeOffset,System.String,System.Boolean)](#api-7a8a3937a086)
- [M:CP.ReactiveUI.Primitives.Windows.Desktop.Windows.SystemTimeChange.#ctor](#api-44114ad8f886)
- [M:CP.ReactiveUI.Primitives.Windows.Desktop.Windows.SystemTimeChange.Deconstruct(System.DateTimeOffset@,System.String@,System.Boolean@)](#api-c471756da696)
- [M:CP.ReactiveUI.Primitives.Windows.Desktop.Windows.SystemTimeChange.Equals(CP.ReactiveUI.Primitives.Windows.Desktop.Windows.SystemTimeChange)](#api-d876cdeb7335)
- [M:CP.ReactiveUI.Primitives.Windows.Desktop.Windows.SystemTimeChange.Equals(System.Object)](#api-7a5e95aa7fff)
- [M:CP.ReactiveUI.Primitives.Windows.Desktop.Windows.SystemTimeChange.GetHashCode](#api-484c7697bfcc)
- [M:CP.ReactiveUI.Primitives.Windows.Desktop.Windows.SystemTimeChange.ToString](#api-9ceed419525a)
- [M:CP.ReactiveUI.Primitives.Windows.Desktop.Windows.SystemTimeChange.op_Equality(CP.ReactiveUI.Primitives.Windows.Desktop.Windows.SystemTimeChange,CP.ReactiveUI.Primitives.Windows.Desktop.Windows.SystemTimeChange)](#api-493c52236c6e)
- [M:CP.ReactiveUI.Primitives.Windows.Desktop.Windows.SystemTimeChange.op_Inequality(CP.ReactiveUI.Primitives.Windows.Desktop.Windows.SystemTimeChange,CP.ReactiveUI.Primitives.Windows.Desktop.Windows.SystemTimeChange)](#api-c97e1f41bea5)
- [P:CP.ReactiveUI.Primitives.Windows.Desktop.Windows.SystemTimeChange.Now](#api-41e28fdccc9c)
- [P:CP.ReactiveUI.Primitives.Windows.Desktop.Windows.SystemTimeChange.TimeZoneChanged](#api-a47731773585)
- [P:CP.ReactiveUI.Primitives.Windows.Desktop.Windows.SystemTimeChange.TimeZoneId](#api-843c05193da1)

<a id="api-7a8a3937a086"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Desktop.Windows.SystemTimeChange.#ctor(System.DateTimeOffset,System.String,System.Boolean)`

Describes the local time after a change of the clock or the time zone.

```csharp
public CP.ReactiveUI.Primitives.Windows.Desktop.Windows.SystemTimeChange.SystemTimeChange(System.DateTimeOffset Now, string TimeZoneId, bool TimeZoneChanged)
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Windows/SystemTimeChange.cs:18`.

- `Now` (`System.DateTimeOffset`): The local time when the change was handled.
- `TimeZoneId` (`string`): The identifier of the local time zone.
- `TimeZoneChanged` (`bool`): Whether the time zone or its offset from UTC is different from the previous one.

```csharp
internal static class ApiExample
{
    internal static void Call(global::System.DateTimeOffset @Now, global::System.String @TimeZoneId, global::System.Boolean @TimeZoneChanged)
    {
        new global::CP.ReactiveUI.Primitives.Windows.Desktop.Windows.SystemTimeChange(@Now, @TimeZoneId, @TimeZoneChanged);
    }
}
```

<a id="api-44114ad8f886"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Desktop.Windows.SystemTimeChange.#ctor`

Creates the default SystemTimeChange value.

```csharp
public CP.ReactiveUI.Primitives.Windows.Desktop.Windows.SystemTimeChange.SystemTimeChange()
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Windows/SystemTimeChange.cs:18`.

```csharp
internal static class ApiExample
{
    internal static void Call()
    {
        new global::CP.ReactiveUI.Primitives.Windows.Desktop.Windows.SystemTimeChange();
    }
}
```

<a id="api-c471756da696"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Desktop.Windows.SystemTimeChange.Deconstruct(System.DateTimeOffset@,System.String@,System.Boolean@)`

Copies the value's components into the corresponding output parameters.

```csharp
public void CP.ReactiveUI.Primitives.Windows.Desktop.Windows.SystemTimeChange.Deconstruct(out System.DateTimeOffset Now, out string TimeZoneId, out bool TimeZoneChanged)
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Windows/SystemTimeChange.cs:18`.

- `Now` (`System.DateTimeOffset`): The local time when the change was handled.
- `TimeZoneId` (`string`): The identifier of the local time zone.
- `TimeZoneChanged` (`bool`): Whether the time zone or its offset from UTC is different from the previous one.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Desktop.Windows.SystemTimeChange receiver, out global::System.DateTimeOffset @Now, out global::System.String @TimeZoneId, out global::System.Boolean @TimeZoneChanged)
    {
        receiver.@Deconstruct(out @Now, out @TimeZoneId, out @TimeZoneChanged);
    }
}
```

<a id="api-d876cdeb7335"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Desktop.Windows.SystemTimeChange.Equals(CP.ReactiveUI.Primitives.Windows.Desktop.Windows.SystemTimeChange)`

Tests equality using the generated value-equality contract for SystemTimeChange.

```csharp
public bool CP.ReactiveUI.Primitives.Windows.Desktop.Windows.SystemTimeChange.Equals(CP.ReactiveUI.Primitives.Windows.Desktop.Windows.SystemTimeChange other)
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Windows/SystemTimeChange.cs:18`.

- `other` (`CP.ReactiveUI.Primitives.Windows.Desktop.Windows.SystemTimeChange`): The other supplied to this call.

```csharp
internal static class ApiExample
{
    internal static global::System.IDisposable Call(global::CP.ReactiveUI.Primitives.Windows.Desktop.Windows.SystemTimeChange receiver, global::CP.ReactiveUI.Primitives.Windows.Desktop.Windows.SystemTimeChange @other, global::System.IObserver<global::System.Boolean> operationObserver)
    {
        return global::CP.ReactiveUI.Primitives.Windows.Operations.WindowsOperation.From(() => receiver.@Equals(@other)).Select(value => value).Observe().Subscribe(operationObserver);
    }
}
```

<a id="api-7a5e95aa7fff"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Desktop.Windows.SystemTimeChange.Equals(System.Object)`

Tests equality using the generated value-equality contract for SystemTimeChange.

```csharp
public override bool CP.ReactiveUI.Primitives.Windows.Desktop.Windows.SystemTimeChange.Equals(object obj)
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Windows/SystemTimeChange.cs:18`.

- `obj` (`object`): The obj supplied to this call.

```csharp
internal static class ApiExample
{
    internal static global::System.IDisposable Call(global::CP.ReactiveUI.Primitives.Windows.Desktop.Windows.SystemTimeChange receiver, global::System.Object @obj, global::System.IObserver<global::System.Boolean> operationObserver)
    {
        return global::CP.ReactiveUI.Primitives.Windows.Operations.WindowsOperation.From(() => receiver.@Equals(@obj)).Select(value => value).Observe().Subscribe(operationObserver);
    }
}
```

<a id="api-484c7697bfcc"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Desktop.Windows.SystemTimeChange.GetHashCode`

Computes a hash code consistent with the generated value-equality contract for SystemTimeChange.

```csharp
public override int CP.ReactiveUI.Primitives.Windows.Desktop.Windows.SystemTimeChange.GetHashCode()
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Windows/SystemTimeChange.cs:18`.

```csharp
internal static class ApiExample
{
    internal static global::System.IDisposable Call(global::CP.ReactiveUI.Primitives.Windows.Desktop.Windows.SystemTimeChange receiver, global::System.IObserver<global::System.Int32> operationObserver)
    {
        return global::CP.ReactiveUI.Primitives.Windows.Operations.WindowsOperation.From(() => receiver.@GetHashCode()).Select(value => value).Observe().Subscribe(operationObserver);
    }
}
```

<a id="api-9ceed419525a"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Desktop.Windows.SystemTimeChange.ToString`

Formats the value using the generated SystemTimeChange representation.

```csharp
public override string CP.ReactiveUI.Primitives.Windows.Desktop.Windows.SystemTimeChange.ToString()
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Windows/SystemTimeChange.cs:18`.

```csharp
internal static class ApiExample
{
    internal static global::System.IDisposable Call(global::CP.ReactiveUI.Primitives.Windows.Desktop.Windows.SystemTimeChange receiver, global::System.IObserver<global::System.String> operationObserver)
    {
        return global::CP.ReactiveUI.Primitives.Windows.Operations.WindowsOperation.From(() => receiver.@ToString()).Select(value => value).Observe().Subscribe(operationObserver);
    }
}
```

<a id="api-493c52236c6e"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Desktop.Windows.SystemTimeChange.op_Equality(CP.ReactiveUI.Primitives.Windows.Desktop.Windows.SystemTimeChange,CP.ReactiveUI.Primitives.Windows.Desktop.Windows.SystemTimeChange)`

Tests whether both operands have equal component values.

```csharp
public static bool CP.ReactiveUI.Primitives.Windows.Desktop.Windows.SystemTimeChange.operator ==(CP.ReactiveUI.Primitives.Windows.Desktop.Windows.SystemTimeChange left, CP.ReactiveUI.Primitives.Windows.Desktop.Windows.SystemTimeChange right)
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Windows/SystemTimeChange.cs:18`.

- `left` (`CP.ReactiveUI.Primitives.Windows.Desktop.Windows.SystemTimeChange`): The left supplied to this call.
- `right` (`CP.ReactiveUI.Primitives.Windows.Desktop.Windows.SystemTimeChange`): The right supplied to this call.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Desktop.Windows.SystemTimeChange @left, global::CP.ReactiveUI.Primitives.Windows.Desktop.Windows.SystemTimeChange @right)
    {
        _ = @left == @right;
    }
}
```

<a id="api-c97e1f41bea5"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Desktop.Windows.SystemTimeChange.op_Inequality(CP.ReactiveUI.Primitives.Windows.Desktop.Windows.SystemTimeChange,CP.ReactiveUI.Primitives.Windows.Desktop.Windows.SystemTimeChange)`

Tests whether the operands have different component values.

```csharp
public static bool CP.ReactiveUI.Primitives.Windows.Desktop.Windows.SystemTimeChange.operator !=(CP.ReactiveUI.Primitives.Windows.Desktop.Windows.SystemTimeChange left, CP.ReactiveUI.Primitives.Windows.Desktop.Windows.SystemTimeChange right)
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Windows/SystemTimeChange.cs:18`.

- `left` (`CP.ReactiveUI.Primitives.Windows.Desktop.Windows.SystemTimeChange`): The left supplied to this call.
- `right` (`CP.ReactiveUI.Primitives.Windows.Desktop.Windows.SystemTimeChange`): The right supplied to this call.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Desktop.Windows.SystemTimeChange @left, global::CP.ReactiveUI.Primitives.Windows.Desktop.Windows.SystemTimeChange @right)
    {
        _ = @left != @right;
    }
}
```

<a id="api-41e28fdccc9c"></a>

## `P:CP.ReactiveUI.Primitives.Windows.Desktop.Windows.SystemTimeChange.Now`

Gets or initializes the local time when the change was handled.

```csharp
public System.DateTimeOffset CP.ReactiveUI.Primitives.Windows.Desktop.Windows.SystemTimeChange.Now { get; init; }
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Windows/SystemTimeChange.cs:18`.


Configuration: supply this init-only property in an object initializer when creating the containing instance.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Desktop.Windows.SystemTimeChange receiver)
    {
        _ = receiver.@Now;
    }
}
```

<a id="api-a47731773585"></a>

## `P:CP.ReactiveUI.Primitives.Windows.Desktop.Windows.SystemTimeChange.TimeZoneChanged`

Gets or initializes whether the time zone or its offset from UTC is different from the previous one.

```csharp
public bool CP.ReactiveUI.Primitives.Windows.Desktop.Windows.SystemTimeChange.TimeZoneChanged { get; init; }
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Windows/SystemTimeChange.cs:18`.


Configuration: supply this init-only property in an object initializer when creating the containing instance.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Desktop.Windows.SystemTimeChange receiver)
    {
        _ = receiver.@TimeZoneChanged;
    }
}
```

<a id="api-843c05193da1"></a>

## `P:CP.ReactiveUI.Primitives.Windows.Desktop.Windows.SystemTimeChange.TimeZoneId`

Gets or initializes the identifier of the local time zone.

```csharp
public string CP.ReactiveUI.Primitives.Windows.Desktop.Windows.SystemTimeChange.TimeZoneId { get; init; }
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Windows/SystemTimeChange.cs:18`.


Configuration: supply this init-only property in an object initializer when creating the containing instance.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Desktop.Windows.SystemTimeChange receiver)
    {
        _ = receiver.@TimeZoneId;
    }
}
```
