<!-- GENERATED PUBLIC API REFERENCE: tools/generate-api-reference.cs -->

<a href="../../README.md">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="../../assets/branding/logo-dark.svg">
    <source media="(prefers-color-scheme: light)" srcset="../../assets/branding/logo-light.svg">
    <img alt="CP.ReactiveUI.Primitives.Windows" src="../../assets/branding/logo-light.svg" height="64">
  </picture>
</a>

# CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Lifecycle.CrashDump

Package: `CP.ReactiveUI.Primitives.Windows.Reactive`. [API index](../api-reference-generated.md).

## Callable members

- [M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Lifecycle.CrashDump.Write(System.Int32,System.String,CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Lifecycle.CrashDumpKind)](#api-d6686fa04bc5)
- [M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Lifecycle.CrashDump.Write(System.String,CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Lifecycle.CrashDumpKind)](#api-018bb75ab8bf)
- [M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Lifecycle.CrashDump.WriteOnUnhandledException(System.String,CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Lifecycle.CrashDumpKind,System.Int32)](#api-8af0c64a7c78)

<a id="api-d6686fa04bc5"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Lifecycle.CrashDump.Write(System.Int32,System.String,CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Lifecycle.CrashDumpKind)`

Writes a dump of a process, which stops during the call.

```csharp
public static void CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Lifecycle.CrashDump.Write(int processId, string path, CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Lifecycle.CrashDumpKind kind)
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Lifecycle/CrashDump.cs:64`.

- `processId` (`int`): The process identifier.
- `path` (`string`): The path of the new file. A missing directory is created, and an existing file is replaced.
- `kind` (`CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Lifecycle.CrashDumpKind`): How much memory the dump contains.

```csharp
internal static class ApiExample
{
    internal static global::System.IDisposable Call(global::System.Int32 @processId, global::System.String @path, global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Lifecycle.CrashDumpKind @kind, global::System.IObserver<global::ReactiveUI.Primitives.RxVoid> operationObserver)
    {
        return global::CP.ReactiveUI.Primitives.Windows.Operations.WindowsOperation.From(() => global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Lifecycle.CrashDump.@Write(@processId, @path, @kind)).Select(value => value).Observe().Subscribe(operationObserver);
    }
}
```

<a id="api-018bb75ab8bf"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Lifecycle.CrashDump.Write(System.String,CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Lifecycle.CrashDumpKind)`

Writes a dump of this process.

```csharp
public static void CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Lifecycle.CrashDump.Write(string path, CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Lifecycle.CrashDumpKind kind)
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Lifecycle/CrashDump.cs:52`.

- `path` (`string`): The path of the new file. A missing directory is created, and an existing file is replaced.
- `kind` (`CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Lifecycle.CrashDumpKind`): How much memory the dump contains.

```csharp
internal static class ApiExample
{
    internal static global::System.IDisposable Call(global::System.String @path, global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Lifecycle.CrashDumpKind @kind, global::System.IObserver<global::ReactiveUI.Primitives.RxVoid> operationObserver)
    {
        return global::CP.ReactiveUI.Primitives.Windows.Operations.WindowsOperation.From(() => global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Lifecycle.CrashDump.@Write(@path, @kind)).Select(value => value).Observe().Subscribe(operationObserver);
    }
}
```

<a id="api-8af0c64a7c78"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Lifecycle.CrashDump.WriteOnUnhandledException(System.String,CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Lifecycle.CrashDumpKind,System.Int32)`

Writes a dump when an unhandled exception ends this process.

```csharp
public static System.IDisposable CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Lifecycle.CrashDump.WriteOnUnhandledException(string directory, CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Lifecycle.CrashDumpKind kind, int maximumFileCount)
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Lifecycle/CrashDump.cs:93`.

- `directory` (`string`): The directory of the dumps. It is created when it does not exist.
- `kind` (`CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Lifecycle.CrashDumpKind`): How much memory the dumps contain.
- `maximumFileCount` (`int`): The number of dumps of this program to keep in the directory. The oldest ones are deleted.

```csharp
internal static class ApiExample
{
    internal static global::System.IDisposable Call(global::System.String @directory, global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Lifecycle.CrashDumpKind @kind, global::System.Int32 @maximumFileCount, global::System.IObserver<global::System.IDisposable> operationObserver)
    {
        return global::CP.ReactiveUI.Primitives.Windows.Operations.WindowsOperation.From(() => global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Lifecycle.CrashDump.@WriteOnUnhandledException(@directory, @kind, @maximumFileCount)).Select(value => value).Observe().Subscribe(operationObserver);
    }
}
```
