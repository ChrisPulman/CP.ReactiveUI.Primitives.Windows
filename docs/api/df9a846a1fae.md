<!-- GENERATED PUBLIC API REFERENCE: tools/generate-api-reference.cs -->

<a href="../../README.md">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="../../assets/branding/logo-dark.svg">
    <source media="(prefers-color-scheme: light)" srcset="../../assets/branding/logo-light.svg">
    <img alt="CP.ReactiveUI.Primitives.Windows" src="../../assets/branding/logo-light.svg" height="64">
  </picture>
</a>

# CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.EventLogFilter

Package: `CP.ReactiveUI.Primitives.Windows`. [API index](../api-reference-generated.md).

## Callable members

- [M:CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.EventLogFilter.#ctor(System.String)](#api-c65db54bde7d)
- [M:CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.EventLogFilter.#ctor(System.String,System.String)](#api-25e629f659dd)
- [M:CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.EventLogFilter.Deconstruct(System.String@,System.String@)](#api-c959bc49c4c1)
- [M:CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.EventLogFilter.Equals(CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.EventLogFilter)](#api-d47721257967)
- [M:CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.EventLogFilter.Equals(System.Object)](#api-5c6b4f954fe4)
- [M:CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.EventLogFilter.ForProvider(System.String,System.String)](#api-64671be148ac)
- [M:CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.EventLogFilter.ForSeverity(System.String,CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.EventLogSeverity)](#api-e81735d28528)
- [M:CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.EventLogFilter.GetHashCode](#api-8d3cd12ec4b6)
- [M:CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.EventLogFilter.ToString](#api-20c21caf1a11)
- [M:CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.EventLogFilter.op_Equality(CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.EventLogFilter,CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.EventLogFilter)](#api-a1060ddd2576)
- [M:CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.EventLogFilter.op_Inequality(CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.EventLogFilter,CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.EventLogFilter)](#api-49bf876f99d2)
- [P:CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.EventLogFilter.IncludesMessages](#api-10e7430f900f)
- [P:CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.EventLogFilter.LogName](#api-a9ef45ac4dce)
- [P:CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.EventLogFilter.Query](#api-ec632d6bffcd)

<a id="api-c65db54bde7d"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.EventLogFilter.#ctor(System.String)`

Initializes a new instance of the CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.EventLogFilter class that selects every event of a log.

```csharp
public CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.EventLogFilter.EventLogFilter(string logName)
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/SystemMonitoring/EventLogFilter.cs:26`.

- `logName` (`string`): The Admin or Operational channel, for example Application.

```csharp
internal static class ApiExample
{
    internal static void Call(global::System.String @logName)
    {
        new global::CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.EventLogFilter(@logName);
    }
}
```

<a id="api-25e629f659dd"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.EventLogFilter.#ctor(System.String,System.String)`

Selects events of one log.

```csharp
public CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.EventLogFilter.EventLogFilter(string LogName, string Query)
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/SystemMonitoring/EventLogFilter.cs:22`.

- `LogName` (`string`): The Admin or Operational channel, for example Application.
- `Query` (`string`): The XPath expression, or a structured XML query. * selects every event.

```csharp
internal static class ApiExample
{
    internal static void Call(global::System.String @LogName, global::System.String @Query)
    {
        new global::CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.EventLogFilter(@LogName, @Query);
    }
}
```

<a id="api-c959bc49c4c1"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.EventLogFilter.Deconstruct(System.String@,System.String@)`

Copies the value's components into the corresponding output parameters.

```csharp
public void CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.EventLogFilter.Deconstruct(out string LogName, out string Query)
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/SystemMonitoring/EventLogFilter.cs:22`.

- `LogName` (`string`): The Admin or Operational channel, for example Application.
- `Query` (`string`): The XPath expression, or a structured XML query. * selects every event.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.EventLogFilter receiver, out global::System.String @LogName, out global::System.String @Query)
    {
        receiver.@Deconstruct(out @LogName, out @Query);
    }
}
```

<a id="api-d47721257967"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.EventLogFilter.Equals(CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.EventLogFilter)`

Tests equality using the generated value-equality contract for EventLogFilter.

```csharp
public bool CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.EventLogFilter.Equals(CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.EventLogFilter? other)
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/SystemMonitoring/EventLogFilter.cs:22`.

- `other` (`CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.EventLogFilter?`): The other supplied to this call.

```csharp
internal static class ApiExample
{
    internal static global::System.IDisposable Call(global::CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.EventLogFilter receiver, global::CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.EventLogFilter? @other, global::System.IObserver<global::System.Boolean> operationObserver)
    {
        return global::CP.ReactiveUI.Primitives.Windows.Operations.WindowsOperation.From(() => receiver.@Equals(@other)).Select(value => value).Observe().Subscribe(operationObserver);
    }
}
```

<a id="api-5c6b4f954fe4"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.EventLogFilter.Equals(System.Object)`

Tests equality using the generated value-equality contract for EventLogFilter.

```csharp
public override bool CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.EventLogFilter.Equals(object? obj)
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/SystemMonitoring/EventLogFilter.cs:22`.

- `obj` (`object?`): The obj supplied to this call.

```csharp
internal static class ApiExample
{
    internal static global::System.IDisposable Call(global::CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.EventLogFilter receiver, global::System.Object? @obj, global::System.IObserver<global::System.Boolean> operationObserver)
    {
        return global::CP.ReactiveUI.Primitives.Windows.Operations.WindowsOperation.From(() => receiver.@Equals(@obj)).Select(value => value).Observe().Subscribe(operationObserver);
    }
}
```

<a id="api-64671be148ac"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.EventLogFilter.ForProvider(System.String,System.String)`

Creates a filter for the events of one provider.

```csharp
public static CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.EventLogFilter CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.EventLogFilter.ForProvider(string logName, string providerName)
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/SystemMonitoring/EventLogFilter.cs:57`.

- `logName` (`string`): The channel name.
- `providerName` (`string`): The provider or event source name.

```csharp
internal static class ApiExample
{
    internal static global::System.IDisposable Call(global::System.String @logName, global::System.String @providerName, global::System.IObserver<global::CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.EventLogFilter> operationObserver)
    {
        return global::CP.ReactiveUI.Primitives.Windows.Operations.WindowsOperation.From(() => global::CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.EventLogFilter.@ForProvider(@logName, @providerName)).Select(value => value).Observe().Subscribe(operationObserver);
    }
}
```

<a id="api-e81735d28528"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.EventLogFilter.ForSeverity(System.String,CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.EventLogSeverity)`

Creates a filter for a severity and everything that is more severe.

```csharp
public static CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.EventLogFilter CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.EventLogFilter.ForSeverity(string logName, CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.EventLogSeverity leastSevere)
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/SystemMonitoring/EventLogFilter.cs:40`.

- `logName` (`string`): The channel name.
- `leastSevere` (`CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.EventLogSeverity`): The least severe level to include.

```csharp
internal static class ApiExample
{
    internal static global::System.IDisposable Call(global::System.String @logName, global::CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.EventLogSeverity @leastSevere, global::System.IObserver<global::CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.EventLogFilter> operationObserver)
    {
        return global::CP.ReactiveUI.Primitives.Windows.Operations.WindowsOperation.From(() => global::CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.EventLogFilter.@ForSeverity(@logName, @leastSevere)).Select(value => value).Observe().Subscribe(operationObserver);
    }
}
```

<a id="api-8d3cd12ec4b6"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.EventLogFilter.GetHashCode`

Computes a hash code consistent with the generated value-equality contract for EventLogFilter.

```csharp
public override int CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.EventLogFilter.GetHashCode()
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/SystemMonitoring/EventLogFilter.cs:22`.

```csharp
internal static class ApiExample
{
    internal static global::System.IDisposable Call(global::CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.EventLogFilter receiver, global::System.IObserver<global::System.Int32> operationObserver)
    {
        return global::CP.ReactiveUI.Primitives.Windows.Operations.WindowsOperation.From(() => receiver.@GetHashCode()).Select(value => value).Observe().Subscribe(operationObserver);
    }
}
```

<a id="api-20c21caf1a11"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.EventLogFilter.ToString`

Formats the value using the generated EventLogFilter representation.

```csharp
public override string CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.EventLogFilter.ToString()
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/SystemMonitoring/EventLogFilter.cs:22`.

```csharp
internal static class ApiExample
{
    internal static global::System.IDisposable Call(global::CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.EventLogFilter receiver, global::System.IObserver<global::System.String> operationObserver)
    {
        return global::CP.ReactiveUI.Primitives.Windows.Operations.WindowsOperation.From(() => receiver.@ToString()).Select(value => value).Observe().Subscribe(operationObserver);
    }
}
```

<a id="api-a1060ddd2576"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.EventLogFilter.op_Equality(CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.EventLogFilter,CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.EventLogFilter)`

Tests whether both operands have equal component values.

```csharp
public static bool CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.EventLogFilter.operator ==(CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.EventLogFilter? left, CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.EventLogFilter? right)
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/SystemMonitoring/EventLogFilter.cs:22`.

- `left` (`CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.EventLogFilter?`): The left supplied to this call.
- `right` (`CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.EventLogFilter?`): The right supplied to this call.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.EventLogFilter? @left, global::CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.EventLogFilter? @right)
    {
        _ = @left == @right;
    }
}
```

<a id="api-49bf876f99d2"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.EventLogFilter.op_Inequality(CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.EventLogFilter,CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.EventLogFilter)`

Tests whether the operands have different component values.

```csharp
public static bool CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.EventLogFilter.operator !=(CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.EventLogFilter? left, CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.EventLogFilter? right)
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/SystemMonitoring/EventLogFilter.cs:22`.

- `left` (`CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.EventLogFilter?`): The left supplied to this call.
- `right` (`CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.EventLogFilter?`): The right supplied to this call.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.EventLogFilter? @left, global::CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.EventLogFilter? @right)
    {
        _ = @left != @right;
    }
}
```

<a id="api-10e7430f900f"></a>

## `P:CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.EventLogFilter.IncludesMessages`

Gets a value indicating whether to load the message text. Formatting needs the message file of the provider and takes longer.

```csharp
public bool CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.EventLogFilter.IncludesMessages { get; init; }
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/SystemMonitoring/EventLogFilter.cs:32`.


Configuration: supply this init-only property in an object initializer when creating the containing instance.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.EventLogFilter receiver)
    {
        _ = receiver.@IncludesMessages;
    }
}
```

<a id="api-a9ef45ac4dce"></a>

## `P:CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.EventLogFilter.LogName`

Gets or initializes the Admin or Operational channel, for example Application.

```csharp
public string CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.EventLogFilter.LogName { get; init; }
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/SystemMonitoring/EventLogFilter.cs:22`.


Configuration: supply this init-only property in an object initializer when creating the containing instance.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.EventLogFilter receiver)
    {
        _ = receiver.@LogName;
    }
}
```

<a id="api-ec632d6bffcd"></a>

## `P:CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.EventLogFilter.Query`

Gets or initializes the XPath expression, or a structured XML query. * selects every event.

```csharp
public string CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.EventLogFilter.Query { get; init; }
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/SystemMonitoring/EventLogFilter.cs:22`.


Configuration: supply this init-only property in an object initializer when creating the containing instance.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.EventLogFilter receiver)
    {
        _ = receiver.@Query;
    }
}
```
