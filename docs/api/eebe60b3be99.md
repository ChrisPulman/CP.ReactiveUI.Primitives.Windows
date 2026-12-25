<!-- GENERATED PUBLIC API REFERENCE: tools/generate-api-reference.cs -->

<a href="../../README.md">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="../../assets/branding/logo-dark.svg">
    <source media="(prefers-color-scheme: light)" srcset="../../assets/branding/logo-light.svg">
    <img alt="CP.ReactiveUI.Primitives.Windows" src="../../assets/branding/logo-light.svg" height="64">
  </picture>
</a>

# CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.SessionMonitoring

Package: `CP.ReactiveUI.Primitives.Windows`. [API index](../api-reference-generated.md).

## Callable members

- [M:CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.SessionMonitoring.GetCurrentSession](#api-2e1e70ff30df)
- [M:CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.SessionMonitoring.GetSessions](#api-d69693838e43)
- [M:CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.SessionMonitoring.ObserveCurrentSession](#api-ed23f6c9516d)
- [M:CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.SessionMonitoring.ObserveSessions](#api-12cfbf46d903)
- [P:CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.SessionMonitoring.ConsoleSessionId](#api-4765678500f7)
- [P:CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.SessionMonitoring.CurrentSessionId](#api-70cb52987670)
- [P:CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.SessionMonitoring.IsRemoteSession](#api-7e6dade32d97)

<a id="api-2e1e70ff30df"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.SessionMonitoring.GetCurrentSession`

Reads the session of this process.

```csharp
public static CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.WindowsSession? CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.SessionMonitoring.GetCurrentSession()
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/SystemMonitoring/SessionMonitoring.cs:46`.

```csharp
internal static class ApiExample
{
    internal static global::System.IDisposable Call(global::System.IObserver<global::CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.WindowsSession?> operationObserver)
    {
        return global::CP.ReactiveUI.Primitives.Windows.Operations.WindowsOperation.From(() => global::CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.SessionMonitoring.@GetCurrentSession()).Select(value => value).Observe().Subscribe(operationObserver);
    }
}
```

<a id="api-d69693838e43"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.SessionMonitoring.GetSessions`

Lists the sessions of this computer.

```csharp
public static System.Collections.Generic.IReadOnlyList<CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.WindowsSession> CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.SessionMonitoring.GetSessions()
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/SystemMonitoring/SessionMonitoring.cs:40`.

```csharp
internal static class ApiExample
{
    internal static global::System.IDisposable Call(global::System.IObserver<global::System.Collections.Generic.IReadOnlyList<global::CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.WindowsSession>> operationObserver)
    {
        return global::CP.ReactiveUI.Primitives.Windows.Operations.WindowsOperation.From(() => global::CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.SessionMonitoring.@GetSessions()).Select(value => value).Observe().Subscribe(operationObserver);
    }
}
```

<a id="api-ed23f6c9516d"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.SessionMonitoring.ObserveCurrentSession`

Observes the session of this process: lock and unlock, sign-in, and a local or remote connection. The current state comes first.

```csharp
public static System.IObservable<CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.WindowsSession> CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.SessionMonitoring.ObserveCurrentSession()
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/SystemMonitoring/SessionMonitoring.cs:65`.

```csharp
internal static class ApiExample
{
    internal static global::System.IDisposable Call(global::System.IObserver<global::CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.WindowsSession> operationObserver)
    {
        return ((global::System.IObservable<global::CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.WindowsSession>)(global::CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.SessionMonitoring.@ObserveCurrentSession())).Subscribe(operationObserver);
    }
}
```

<a id="api-12cfbf46d903"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.SessionMonitoring.ObserveSessions`

Observes the session list. The current list comes first.

```csharp
public static System.IObservable<System.Collections.Generic.IReadOnlyList<CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.WindowsSession>> CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.SessionMonitoring.ObserveSessions()
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/SystemMonitoring/SessionMonitoring.cs:52`.

```csharp
internal static class ApiExample
{
    internal static global::System.IDisposable Call(global::System.IObserver<global::System.Collections.Generic.IReadOnlyList<global::CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.WindowsSession>> operationObserver)
    {
        return ((global::System.IObservable<global::System.Collections.Generic.IReadOnlyList<global::CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.WindowsSession>>)(global::CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.SessionMonitoring.@ObserveSessions())).Subscribe(operationObserver);
    }
}
```

<a id="api-4765678500f7"></a>

## `P:CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.SessionMonitoring.ConsoleSessionId`

Gets the session at the physical screen, or null while none is attached.

```csharp
public static int? CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.SessionMonitoring.ConsoleSessionId { get; }
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/SystemMonitoring/SessionMonitoring.cs:28`.

```csharp
internal static class ApiExample
{
    internal static void Call()
    {
        _ = global::CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.SessionMonitoring.@ConsoleSessionId;
    }
}
```

<a id="api-70cb52987670"></a>

## `P:CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.SessionMonitoring.CurrentSessionId`

Gets the session of this process. Services run in session 0.

```csharp
public static int CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.SessionMonitoring.CurrentSessionId { get; }
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/SystemMonitoring/SessionMonitoring.cs:25`.

```csharp
internal static class ApiExample
{
    internal static void Call()
    {
        _ = global::CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.SessionMonitoring.@CurrentSessionId;
    }
}
```

<a id="api-7e6dade32d97"></a>

## `P:CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.SessionMonitoring.IsRemoteSession`

Gets a value indicating whether this process runs in a Remote Desktop session. The value changes when the user connects to the running session from another place; use M:CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.SessionMonitoring.ObserveCurrentSession to follow it.

```csharp
public static bool CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.SessionMonitoring.IsRemoteSession { get; }
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/SystemMonitoring/SessionMonitoring.cs:34`.

```csharp
internal static class ApiExample
{
    internal static void Call()
    {
        _ = global::CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.SessionMonitoring.@IsRemoteSession;
    }
}
```
