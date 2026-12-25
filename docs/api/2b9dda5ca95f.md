<!-- GENERATED PUBLIC API REFERENCE: tools/generate-api-reference.cs -->

<a href="../../README.md">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="../../assets/branding/logo-dark.svg">
    <source media="(prefers-color-scheme: light)" srcset="../../assets/branding/logo-light.svg">
    <img alt="CP.ReactiveUI.Primitives.Windows" src="../../assets/branding/logo-light.svg" height="64">
  </picture>
</a>

# CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Printing.PrintJobInfo

Package: `CP.ReactiveUI.Primitives.Windows.Reactive`. [API index](../api-reference-generated.md).

## Callable members

- [M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Printing.PrintJobInfo.#ctor(System.Int32,System.String,System.String,System.String,CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Printing.PrintJobConditions,System.String,System.Int32,System.Int32,System.Int32,System.Nullable{System.DateTimeOffset})](#api-d9931ee5a0b9)
- [M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Printing.PrintJobInfo.Deconstruct(System.Int32@,System.String@,System.String@,System.String@,CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Printing.PrintJobConditions@,System.String@,System.Int32@,System.Int32@,System.Int32@,System.Nullable{System.DateTimeOffset}@)](#api-39962cd27762)
- [M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Printing.PrintJobInfo.Equals(CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Printing.PrintJobInfo)](#api-999c444a6e47)
- [M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Printing.PrintJobInfo.Equals(System.Object)](#api-8ab3f8253122)
- [M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Printing.PrintJobInfo.GetHashCode](#api-e469619d4692)
- [M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Printing.PrintJobInfo.ToString](#api-8d724d5d5f76)
- [M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Printing.PrintJobInfo.op_Equality(CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Printing.PrintJobInfo,CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Printing.PrintJobInfo)](#api-8773d152203f)
- [M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Printing.PrintJobInfo.op_Inequality(CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Printing.PrintJobInfo,CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Printing.PrintJobInfo)](#api-6e72f750bd5d)
- [P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Printing.PrintJobInfo.Conditions](#api-2c01f7686700)
- [P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Printing.PrintJobInfo.DocumentName](#api-58427075240b)
- [P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Printing.PrintJobInfo.JobId](#api-4588c6a89ed6)
- [P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Printing.PrintJobInfo.MachineName](#api-80a938274283)
- [P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Printing.PrintJobInfo.PagesPrinted](#api-a41920669302)
- [P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Printing.PrintJobInfo.Position](#api-2d6f3bc3f0e4)
- [P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Printing.PrintJobInfo.StatusText](#api-8e46fbbc8199)
- [P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Printing.PrintJobInfo.Submitted](#api-fd019945dd04)
- [P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Printing.PrintJobInfo.TotalPages](#api-23775ea6fe4e)
- [P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Printing.PrintJobInfo.UserName](#api-4f331959a239)

<a id="api-d9931ee5a0b9"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Printing.PrintJobInfo.#ctor(System.Int32,System.String,System.String,System.String,CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Printing.PrintJobConditions,System.String,System.Int32,System.Int32,System.Int32,System.Nullable{System.DateTimeOffset})`

A job in a print queue.

```csharp
public CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Printing.PrintJobInfo.PrintJobInfo(int JobId, string? DocumentName, string? UserName, string? MachineName, CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Printing.PrintJobConditions Conditions, string? StatusText, int Position, int TotalPages, int PagesPrinted, System.DateTimeOffset? Submitted)
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Printing/PrintJobInfo.cs:25`.

- `JobId` (`int`): The identifier of the job in its queue.
- `DocumentName` (`string?`): The document name, or null.
- `UserName` (`string?`): The user who printed the job, or null.
- `MachineName` (`string?`): The computer that created the job, or null.
- `Conditions` (`CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Printing.PrintJobConditions`): The conditions of the job.
- `StatusText` (`string?`): A status text of the driver, or null. When present, it replaces .
- `Position` (`int`): The position in the queue, starting with 1.
- `TotalPages` (`int`): The number of pages, or zero when it is not known.
- `PagesPrinted` (`int`): The number of pages printed so far, or zero when it is not known.
- `Submitted` (`System.DateTimeOffset?`): When the job was created, or null.

```csharp
internal static class ApiExample
{
    internal static void Call(global::System.Int32 @JobId, global::System.String? @DocumentName, global::System.String? @UserName, global::System.String? @MachineName, global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Printing.PrintJobConditions @Conditions, global::System.String? @StatusText, global::System.Int32 @Position, global::System.Int32 @TotalPages, global::System.Int32 @PagesPrinted, global::System.DateTimeOffset? @Submitted)
    {
        new global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Printing.PrintJobInfo(@JobId, @DocumentName, @UserName, @MachineName, @Conditions, @StatusText, @Position, @TotalPages, @PagesPrinted, @Submitted);
    }
}
```

<a id="api-39962cd27762"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Printing.PrintJobInfo.Deconstruct(System.Int32@,System.String@,System.String@,System.String@,CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Printing.PrintJobConditions@,System.String@,System.Int32@,System.Int32@,System.Int32@,System.Nullable{System.DateTimeOffset}@)`

Copies the value's components into the corresponding output parameters.

```csharp
public void CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Printing.PrintJobInfo.Deconstruct(out int JobId, out string? DocumentName, out string? UserName, out string? MachineName, out CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Printing.PrintJobConditions Conditions, out string? StatusText, out int Position, out int TotalPages, out int PagesPrinted, out System.DateTimeOffset? Submitted)
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Printing/PrintJobInfo.cs:25`.

- `JobId` (`int`): The identifier of the job in its queue.
- `DocumentName` (`string?`): The document name, or null.
- `UserName` (`string?`): The user who printed the job, or null.
- `MachineName` (`string?`): The computer that created the job, or null.
- `Conditions` (`CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Printing.PrintJobConditions`): The conditions of the job.
- `StatusText` (`string?`): A status text of the driver, or null. When present, it replaces .
- `Position` (`int`): The position in the queue, starting with 1.
- `TotalPages` (`int`): The number of pages, or zero when it is not known.
- `PagesPrinted` (`int`): The number of pages printed so far, or zero when it is not known.
- `Submitted` (`System.DateTimeOffset?`): When the job was created, or null.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Printing.PrintJobInfo receiver, out global::System.Int32 @JobId, out global::System.String? @DocumentName, out global::System.String? @UserName, out global::System.String? @MachineName, out global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Printing.PrintJobConditions @Conditions, out global::System.String? @StatusText, out global::System.Int32 @Position, out global::System.Int32 @TotalPages, out global::System.Int32 @PagesPrinted, out global::System.DateTimeOffset? @Submitted)
    {
        receiver.@Deconstruct(out @JobId, out @DocumentName, out @UserName, out @MachineName, out @Conditions, out @StatusText, out @Position, out @TotalPages, out @PagesPrinted, out @Submitted);
    }
}
```

<a id="api-999c444a6e47"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Printing.PrintJobInfo.Equals(CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Printing.PrintJobInfo)`

Tests equality using the generated value-equality contract for PrintJobInfo.

```csharp
public bool CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Printing.PrintJobInfo.Equals(CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Printing.PrintJobInfo? other)
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Printing/PrintJobInfo.cs:25`.

- `other` (`CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Printing.PrintJobInfo?`): The other supplied to this call.

```csharp
internal static class ApiExample
{
    internal static global::System.IDisposable Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Printing.PrintJobInfo receiver, global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Printing.PrintJobInfo? @other, global::System.IObserver<global::System.Boolean> operationObserver)
    {
        return global::CP.ReactiveUI.Primitives.Windows.Operations.WindowsOperation.From(() => receiver.@Equals(@other)).Select(value => value).Observe().Subscribe(operationObserver);
    }
}
```

<a id="api-8ab3f8253122"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Printing.PrintJobInfo.Equals(System.Object)`

Tests equality using the generated value-equality contract for PrintJobInfo.

```csharp
public override bool CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Printing.PrintJobInfo.Equals(object? obj)
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Printing/PrintJobInfo.cs:25`.

- `obj` (`object?`): The obj supplied to this call.

```csharp
internal static class ApiExample
{
    internal static global::System.IDisposable Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Printing.PrintJobInfo receiver, global::System.Object? @obj, global::System.IObserver<global::System.Boolean> operationObserver)
    {
        return global::CP.ReactiveUI.Primitives.Windows.Operations.WindowsOperation.From(() => receiver.@Equals(@obj)).Select(value => value).Observe().Subscribe(operationObserver);
    }
}
```

<a id="api-e469619d4692"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Printing.PrintJobInfo.GetHashCode`

Computes a hash code consistent with the generated value-equality contract for PrintJobInfo.

```csharp
public override int CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Printing.PrintJobInfo.GetHashCode()
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Printing/PrintJobInfo.cs:25`.

```csharp
internal static class ApiExample
{
    internal static global::System.IDisposable Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Printing.PrintJobInfo receiver, global::System.IObserver<global::System.Int32> operationObserver)
    {
        return global::CP.ReactiveUI.Primitives.Windows.Operations.WindowsOperation.From(() => receiver.@GetHashCode()).Select(value => value).Observe().Subscribe(operationObserver);
    }
}
```

<a id="api-8d724d5d5f76"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Printing.PrintJobInfo.ToString`

Formats the value using the generated PrintJobInfo representation.

```csharp
public override string CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Printing.PrintJobInfo.ToString()
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Printing/PrintJobInfo.cs:25`.

```csharp
internal static class ApiExample
{
    internal static global::System.IDisposable Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Printing.PrintJobInfo receiver, global::System.IObserver<global::System.String> operationObserver)
    {
        return global::CP.ReactiveUI.Primitives.Windows.Operations.WindowsOperation.From(() => receiver.@ToString()).Select(value => value).Observe().Subscribe(operationObserver);
    }
}
```

<a id="api-8773d152203f"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Printing.PrintJobInfo.op_Equality(CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Printing.PrintJobInfo,CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Printing.PrintJobInfo)`

Tests whether both operands have equal component values.

```csharp
public static bool CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Printing.PrintJobInfo.operator ==(CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Printing.PrintJobInfo? left, CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Printing.PrintJobInfo? right)
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Printing/PrintJobInfo.cs:25`.

- `left` (`CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Printing.PrintJobInfo?`): The left supplied to this call.
- `right` (`CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Printing.PrintJobInfo?`): The right supplied to this call.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Printing.PrintJobInfo? @left, global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Printing.PrintJobInfo? @right)
    {
        _ = @left == @right;
    }
}
```

<a id="api-6e72f750bd5d"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Printing.PrintJobInfo.op_Inequality(CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Printing.PrintJobInfo,CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Printing.PrintJobInfo)`

Tests whether the operands have different component values.

```csharp
public static bool CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Printing.PrintJobInfo.operator !=(CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Printing.PrintJobInfo? left, CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Printing.PrintJobInfo? right)
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Printing/PrintJobInfo.cs:25`.

- `left` (`CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Printing.PrintJobInfo?`): The left supplied to this call.
- `right` (`CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Printing.PrintJobInfo?`): The right supplied to this call.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Printing.PrintJobInfo? @left, global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Printing.PrintJobInfo? @right)
    {
        _ = @left != @right;
    }
}
```

<a id="api-2c01f7686700"></a>

## `P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Printing.PrintJobInfo.Conditions`

Gets or initializes the conditions of the job.

```csharp
public CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Printing.PrintJobConditions CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Printing.PrintJobInfo.Conditions { get; init; }
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Printing/PrintJobInfo.cs:30`.


Configuration: supply this init-only property in an object initializer when creating the containing instance.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Printing.PrintJobInfo receiver)
    {
        _ = receiver.@Conditions;
    }
}
```

<a id="api-58427075240b"></a>

## `P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Printing.PrintJobInfo.DocumentName`

Gets or initializes the document name, or null.

```csharp
public string? CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Printing.PrintJobInfo.DocumentName { get; init; }
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Printing/PrintJobInfo.cs:27`.


Configuration: supply this init-only property in an object initializer when creating the containing instance.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Printing.PrintJobInfo receiver)
    {
        _ = receiver.@DocumentName;
    }
}
```

<a id="api-4588c6a89ed6"></a>

## `P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Printing.PrintJobInfo.JobId`

Gets or initializes the identifier of the job in its queue.

```csharp
public int CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Printing.PrintJobInfo.JobId { get; init; }
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Printing/PrintJobInfo.cs:26`.


Configuration: supply this init-only property in an object initializer when creating the containing instance.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Printing.PrintJobInfo receiver)
    {
        _ = receiver.@JobId;
    }
}
```

<a id="api-80a938274283"></a>

## `P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Printing.PrintJobInfo.MachineName`

Gets or initializes the computer that created the job, or null.

```csharp
public string? CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Printing.PrintJobInfo.MachineName { get; init; }
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Printing/PrintJobInfo.cs:29`.


Configuration: supply this init-only property in an object initializer when creating the containing instance.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Printing.PrintJobInfo receiver)
    {
        _ = receiver.@MachineName;
    }
}
```

<a id="api-a41920669302"></a>

## `P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Printing.PrintJobInfo.PagesPrinted`

Gets or initializes the number of pages printed so far, or zero when it is not known.

```csharp
public int CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Printing.PrintJobInfo.PagesPrinted { get; init; }
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Printing/PrintJobInfo.cs:34`.


Configuration: supply this init-only property in an object initializer when creating the containing instance.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Printing.PrintJobInfo receiver)
    {
        _ = receiver.@PagesPrinted;
    }
}
```

<a id="api-2d6f3bc3f0e4"></a>

## `P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Printing.PrintJobInfo.Position`

Gets or initializes the position in the queue, starting with 1.

```csharp
public int CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Printing.PrintJobInfo.Position { get; init; }
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Printing/PrintJobInfo.cs:32`.


Configuration: supply this init-only property in an object initializer when creating the containing instance.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Printing.PrintJobInfo receiver)
    {
        _ = receiver.@Position;
    }
}
```

<a id="api-8e46fbbc8199"></a>

## `P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Printing.PrintJobInfo.StatusText`

Gets or initializes a status text of the driver, or null. When present, it replaces .

```csharp
public string? CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Printing.PrintJobInfo.StatusText { get; init; }
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Printing/PrintJobInfo.cs:31`.


Configuration: supply this init-only property in an object initializer when creating the containing instance.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Printing.PrintJobInfo receiver)
    {
        _ = receiver.@StatusText;
    }
}
```

<a id="api-fd019945dd04"></a>

## `P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Printing.PrintJobInfo.Submitted`

Gets or initializes when the job was created, or null.

```csharp
public System.DateTimeOffset? CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Printing.PrintJobInfo.Submitted { get; init; }
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Printing/PrintJobInfo.cs:35`.


Configuration: supply this init-only property in an object initializer when creating the containing instance.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Printing.PrintJobInfo receiver)
    {
        _ = receiver.@Submitted;
    }
}
```

<a id="api-23775ea6fe4e"></a>

## `P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Printing.PrintJobInfo.TotalPages`

Gets or initializes the number of pages, or zero when it is not known.

```csharp
public int CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Printing.PrintJobInfo.TotalPages { get; init; }
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Printing/PrintJobInfo.cs:33`.


Configuration: supply this init-only property in an object initializer when creating the containing instance.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Printing.PrintJobInfo receiver)
    {
        _ = receiver.@TotalPages;
    }
}
```

<a id="api-4f331959a239"></a>

## `P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Printing.PrintJobInfo.UserName`

Gets or initializes the user who printed the job, or null.

```csharp
public string? CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Printing.PrintJobInfo.UserName { get; init; }
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Printing/PrintJobInfo.cs:28`.


Configuration: supply this init-only property in an object initializer when creating the containing instance.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Printing.PrintJobInfo receiver)
    {
        _ = receiver.@UserName;
    }
}
```
