<!-- GENERATED PUBLIC API REFERENCE: tools/generate-api-reference.cs -->

<a href="../../README.md">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="../../assets/branding/logo-dark.svg">
    <source media="(prefers-color-scheme: light)" srcset="../../assets/branding/logo-light.svg">
    <img alt="CP.ReactiveUI.Primitives.Windows" src="../../assets/branding/logo-light.svg" height="64">
  </picture>
</a>

# CP.ReactiveUI.Primitives.Windows.Desktop.Security.CredentialPrompt

Package: `CP.ReactiveUI.Primitives.Windows`. [API index](../api-reference-generated.md).

## Callable members

- [M:CP.ReactiveUI.Primitives.Windows.Desktop.Security.CredentialPrompt.Show(CP.ReactiveUI.Primitives.Windows.Desktop.Security.CredentialPromptOptions)](#api-01b29316d56b)
- [M:CP.ReactiveUI.Primitives.Windows.Desktop.Security.CredentialPrompt.Show(CP.ReactiveUI.Primitives.Windows.Desktop.Security.CredentialPromptOptions,System.IntPtr)](#api-c7554645654f)
- [M:CP.ReactiveUI.Primitives.Windows.Desktop.Security.CredentialPrompt.Show(CP.ReactiveUI.Primitives.Windows.Desktop.Security.CredentialPromptOptions,System.IntPtr)](#api-1651f0643778)

<a id="api-01b29316d56b"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Desktop.Security.CredentialPrompt.Show(CP.ReactiveUI.Primitives.Windows.Desktop.Security.CredentialPromptOptions)`

Shows the dialog without an owner and waits for the user.

```csharp
public static CP.ReactiveUI.Primitives.Windows.Desktop.Security.CredentialPromptResult? CP.ReactiveUI.Primitives.Windows.Desktop.Security.CredentialPrompt.Show(CP.ReactiveUI.Primitives.Windows.Desktop.Security.CredentialPromptOptions options)
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Security/CredentialPrompt.cs:41`.

- `options` (`CP.ReactiveUI.Primitives.Windows.Desktop.Security.CredentialPromptOptions`): The settings of the dialog.

```csharp
internal static class ApiExample
{
    internal static global::System.IDisposable Call(global::CP.ReactiveUI.Primitives.Windows.Desktop.Security.CredentialPromptOptions @options, global::System.IObserver<global::CP.ReactiveUI.Primitives.Windows.Desktop.Security.CredentialPromptResult?> operationObserver)
    {
        return global::CP.ReactiveUI.Primitives.Windows.Operations.WindowsOperation.From(() => global::CP.ReactiveUI.Primitives.Windows.Desktop.Security.CredentialPrompt.@Show(@options)).Select(value => value).Observe().Subscribe(operationObserver);
    }
}
```

<a id="api-c7554645654f"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Desktop.Security.CredentialPrompt.Show(CP.ReactiveUI.Primitives.Windows.Desktop.Security.CredentialPromptOptions,System.IntPtr)`

Shows the dialog in front of a window and waits for the user.

```csharp
public static CP.ReactiveUI.Primitives.Windows.Desktop.Security.CredentialPromptResult? CP.ReactiveUI.Primitives.Windows.Desktop.Security.CredentialPrompt.Show(CP.ReactiveUI.Primitives.Windows.Desktop.Security.CredentialPromptOptions options, System.IntPtr ownerHandle)
```

Availability: net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Security/CredentialPrompt.cs:50`.

- `options` (`CP.ReactiveUI.Primitives.Windows.Desktop.Security.CredentialPromptOptions`): The settings of the dialog.
- `ownerHandle` (`System.IntPtr`): The window that owns the dialog, or zero. The user cannot use this window while the dialog is open.

```csharp
internal static class ApiExample
{
    internal static global::System.IDisposable Call(global::CP.ReactiveUI.Primitives.Windows.Desktop.Security.CredentialPromptOptions @options, global::System.IntPtr @ownerHandle, global::System.IObserver<global::CP.ReactiveUI.Primitives.Windows.Desktop.Security.CredentialPromptResult?> operationObserver)
    {
        return global::CP.ReactiveUI.Primitives.Windows.Operations.WindowsOperation.From(() => global::CP.ReactiveUI.Primitives.Windows.Desktop.Security.CredentialPrompt.@Show(@options, @ownerHandle)).Select(value => value).Observe().Subscribe(operationObserver);
    }
}
```

<a id="api-1651f0643778"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Desktop.Security.CredentialPrompt.Show(CP.ReactiveUI.Primitives.Windows.Desktop.Security.CredentialPromptOptions,System.IntPtr)`

Shows the dialog in front of a window and waits for the user.

```csharp
public static CP.ReactiveUI.Primitives.Windows.Desktop.Security.CredentialPromptResult? CP.ReactiveUI.Primitives.Windows.Desktop.Security.CredentialPrompt.Show(CP.ReactiveUI.Primitives.Windows.Desktop.Security.CredentialPromptOptions options, nint ownerHandle)
```

Availability: net10.0-windows, net11.0-windows. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Security/CredentialPrompt.cs:50`.

- `options` (`CP.ReactiveUI.Primitives.Windows.Desktop.Security.CredentialPromptOptions`): The settings of the dialog.
- `ownerHandle` (`nint`): The window that owns the dialog, or zero. The user cannot use this window while the dialog is open.

```csharp
internal static class ApiExample
{
    internal static global::System.IDisposable Call(global::CP.ReactiveUI.Primitives.Windows.Desktop.Security.CredentialPromptOptions @options, nint @ownerHandle, global::System.IObserver<global::CP.ReactiveUI.Primitives.Windows.Desktop.Security.CredentialPromptResult?> operationObserver)
    {
        return global::CP.ReactiveUI.Primitives.Windows.Operations.WindowsOperation.From(() => global::CP.ReactiveUI.Primitives.Windows.Desktop.Security.CredentialPrompt.@Show(@options, @ownerHandle)).Select(value => value).Observe().Subscribe(operationObserver);
    }
}
```
