<!-- GENERATED PUBLIC API REFERENCE: tools/generate-api-reference.cs -->

<a href="../../README.md">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="../../assets/branding/logo-dark.svg">
    <source media="(prefers-color-scheme: light)" srcset="../../assets/branding/logo-light.svg">
    <img alt="CP.ReactiveUI.Primitives.Windows" src="../../assets/branding/logo-light.svg" height="64">
  </picture>
</a>

# CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.FileSystemMonitorOptions

Package: `CP.ReactiveUI.Primitives.Windows.Reactive`. [API index](../api-reference-generated.md).

## Callable members

- [M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.FileSystemMonitorOptions.#ctor(System.String)](#api-7e7bc73a618a)
- [M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.FileSystemMonitorOptions.WithBufferSize(System.Int32)](#api-11d1b26cc22e)
- [M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.FileSystemMonitorOptions.WithFilters(System.String[])](#api-3695b0ccfb7d)
- [M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.FileSystemMonitorOptions.WithNotifyFilters(System.IO.NotifyFilters)](#api-c2efacd1c2c2)
- [M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.FileSystemMonitorOptions.WithRetryInterval(System.TimeSpan)](#api-afc908c8dc89)
- [M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.FileSystemMonitorOptions.WithSubdirectories](#api-3d7cb6c00005)
- [P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.FileSystemMonitorOptions.BufferSize](#api-ce65ef558730)
- [P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.FileSystemMonitorOptions.Directory](#api-d3618cae26dc)
- [P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.FileSystemMonitorOptions.Filters](#api-e4d941f01a54)
- [P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.FileSystemMonitorOptions.IncludesSubdirectories](#api-686df054899c)
- [P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.FileSystemMonitorOptions.NotifyFilters](#api-6c0437638de9)
- [P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.FileSystemMonitorOptions.RetryInterval](#api-390b759a4f73)

<a id="api-7e7bc73a618a"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.FileSystemMonitorOptions.#ctor(System.String)`

Initializes a new instance of the CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.FileSystemMonitorOptions class that watches every file and folder directly in a folder.

```csharp
public CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.FileSystemMonitorOptions.FileSystemMonitorOptions(string directory)
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Shell/Files/FileSystemMonitorOptions.cs:36`.

- `directory` (`string`): The folder. A relative path starts at the current directory of this moment.

```csharp
internal static class ApiExample
{
    internal static void Call(global::System.String @directory)
    {
        new global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.FileSystemMonitorOptions(@directory);
    }
}
```

<a id="api-11d1b26cc22e"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.FileSystemMonitorOptions.WithBufferSize(System.Int32)`

Sets the size of the change buffer. Windows collects the changes in it while the previous ones are handed over. The largest size, which new options have, loses the fewest changes. A smaller one saves memory of the system that cannot be swapped out.

```csharp
public CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.FileSystemMonitorOptions CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.FileSystemMonitorOptions.WithBufferSize(int bytes)
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Shell/Files/FileSystemMonitorOptions.cs:120`.

- `bytes` (`int`): The size, from 4,096 to 65,536 bytes.

```csharp
internal static class ApiExample
{
    internal static global::System.IDisposable Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.FileSystemMonitorOptions receiver, global::System.Int32 @bytes, global::System.IObserver<global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.FileSystemMonitorOptions> operationObserver)
    {
        return global::CP.ReactiveUI.Primitives.Windows.Operations.WindowsOperation.From(() => receiver.@WithBufferSize(@bytes)).Select(value => value).Observe().Subscribe(operationObserver);
    }
}
```

<a id="api-3695b0ccfb7d"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.FileSystemMonitorOptions.WithFilters(System.String[])`

Reports only names that match one of the patterns, such as *.csv. The new patterns replace the previous ones.

```csharp
public CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.FileSystemMonitorOptions CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.FileSystemMonitorOptions.WithFilters(params string[] patterns)
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Shell/Files/FileSystemMonitorOptions.cs:84`.

- `patterns` (`string[]`): The patterns for the name without the folder. * stands for any characters, also for none, and ? for one character. Case is ignored. *.* matches every name, as everywhere in Windows. Without a pattern every name matches.

```csharp
internal static class ApiExample
{
    internal static global::System.IDisposable Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.FileSystemMonitorOptions receiver, global::System.String[] @patterns, global::System.IObserver<global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.FileSystemMonitorOptions> operationObserver)
    {
        return global::CP.ReactiveUI.Primitives.Windows.Operations.WindowsOperation.From(() => receiver.@WithFilters(@patterns)).Select(value => value).Observe().Subscribe(operationObserver);
    }
}
```

<a id="api-c2efacd1c2c2"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.FileSystemMonitorOptions.WithNotifyFilters(System.IO.NotifyFilters)`

Selects the kinds of changes that Windows reports.

```csharp
public CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.FileSystemMonitorOptions CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.FileSystemMonitorOptions.WithNotifyFilters(System.IO.NotifyFilters notifyFilters)
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Shell/Files/FileSystemMonitorOptions.cs:108`.

- `notifyFilters` (`System.IO.NotifyFilters`): The kinds. Without the names a new or deleted file is not reported.

```csharp
internal static class ApiExample
{
    internal static global::System.IDisposable Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.FileSystemMonitorOptions receiver, global::System.IO.NotifyFilters @notifyFilters, global::System.IObserver<global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.FileSystemMonitorOptions> operationObserver)
    {
        return global::CP.ReactiveUI.Primitives.Windows.Operations.WindowsOperation.From(() => receiver.@WithNotifyFilters(@notifyFilters)).Select(value => value).Observe().Subscribe(operationObserver);
    }
}
```

<a id="api-afc908c8dc89"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.FileSystemMonitorOptions.WithRetryInterval(System.TimeSpan)`

Sets the delay between two attempts to watch a folder that became unavailable.

```csharp
public CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.FileSystemMonitorOptions CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.FileSystemMonitorOptions.WithRetryInterval(System.TimeSpan interval)
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Shell/Files/FileSystemMonitorOptions.cs:128`.

- `interval` (`System.TimeSpan`): The delay.

```csharp
internal static class ApiExample
{
    internal static global::System.IDisposable Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.FileSystemMonitorOptions receiver, global::System.TimeSpan @interval, global::System.IObserver<global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.FileSystemMonitorOptions> operationObserver)
    {
        return global::CP.ReactiveUI.Primitives.Windows.Operations.WindowsOperation.From(() => receiver.@WithRetryInterval(@interval)).Select(value => value).Observe().Subscribe(operationObserver);
    }
}
```

<a id="api-3d7cb6c00005"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.FileSystemMonitorOptions.WithSubdirectories`

Watches all subfolders too.

```csharp
public CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.FileSystemMonitorOptions CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.FileSystemMonitorOptions.WithSubdirectories()
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Shell/Files/FileSystemMonitorOptions.cs:102`.

```csharp
internal static class ApiExample
{
    internal static global::System.IDisposable Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.FileSystemMonitorOptions receiver, global::System.IObserver<global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.FileSystemMonitorOptions> operationObserver)
    {
        return global::CP.ReactiveUI.Primitives.Windows.Operations.WindowsOperation.From(() => receiver.@WithSubdirectories()).Select(value => value).Observe().Subscribe(operationObserver);
    }
}
```

<a id="api-ce65ef558730"></a>

## `P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.FileSystemMonitorOptions.BufferSize`

Gets the size of the change buffer in bytes. New options have 65,536 bytes.

```csharp
public int CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.FileSystemMonitorOptions.BufferSize { get; private init; }
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Shell/Files/FileSystemMonitorOptions.cs:71`.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.FileSystemMonitorOptions receiver)
    {
        _ = receiver.@BufferSize;
    }
}
```

<a id="api-d3618cae26dc"></a>

## `P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.FileSystemMonitorOptions.Directory`

Gets the full path of the watched folder.

```csharp
public string CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.FileSystemMonitorOptions.Directory { get; }
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Shell/Files/FileSystemMonitorOptions.cs:59`.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.FileSystemMonitorOptions receiver)
    {
        _ = receiver.@Directory;
    }
}
```

<a id="api-e4d941f01a54"></a>

## `P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.FileSystemMonitorOptions.Filters`

Gets the name patterns. An empty list matches every name.

```csharp
public System.Collections.Generic.IReadOnlyList<string> CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.FileSystemMonitorOptions.Filters { get; private init; }
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Shell/Files/FileSystemMonitorOptions.cs:62`.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.FileSystemMonitorOptions receiver)
    {
        _ = receiver.@Filters;
    }
}
```

<a id="api-686df054899c"></a>

## `P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.FileSystemMonitorOptions.IncludesSubdirectories`

Gets a value indicating whether subfolders are watched too.

```csharp
public bool CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.FileSystemMonitorOptions.IncludesSubdirectories { get; private init; }
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Shell/Files/FileSystemMonitorOptions.cs:65`.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.FileSystemMonitorOptions receiver)
    {
        _ = receiver.@IncludesSubdirectories;
    }
}
```

<a id="api-6c0437638de9"></a>

## `P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.FileSystemMonitorOptions.NotifyFilters`

Gets the kinds of changes that Windows reports. New options have names, the last write and the size.

```csharp
public System.IO.NotifyFilters CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.FileSystemMonitorOptions.NotifyFilters { get; private init; }
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Shell/Files/FileSystemMonitorOptions.cs:68`.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.FileSystemMonitorOptions receiver)
    {
        _ = receiver.@NotifyFilters;
    }
}
```

<a id="api-390b759a4f73"></a>

## `P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.FileSystemMonitorOptions.RetryInterval`

Gets the delay between two attempts to watch a folder that became unavailable. New options have 5 seconds.

```csharp
public System.TimeSpan CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.FileSystemMonitorOptions.RetryInterval { get; private init; }
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Shell/Files/FileSystemMonitorOptions.cs:74`.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files.FileSystemMonitorOptions receiver)
    {
        _ = receiver.@RetryInterval;
    }
}
```
