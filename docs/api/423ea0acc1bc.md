<!-- GENERATED PUBLIC API REFERENCE: tools/generate-api-reference.cs -->

<a href="../../README.md">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="../../assets/branding/logo-dark.svg">
    <source media="(prefers-color-scheme: light)" srcset="../../assets/branding/logo-light.svg">
    <img alt="CP.ReactiveUI.Primitives.Windows" src="../../assets/branding/logo-light.svg" height="64">
  </picture>
</a>

# CP.ReactiveUI.Primitives.Windows.Desktop.Security.CredentialPromptOptions

Package: `CP.ReactiveUI.Primitives.Windows`. [API index](../api-reference-generated.md).

## Callable members

- [M:CP.ReactiveUI.Primitives.Windows.Desktop.Security.CredentialPromptOptions.#ctor](#api-3f0556a47206)
- [P:CP.ReactiveUI.Primitives.Windows.Desktop.Security.CredentialPromptOptions.Caption](#api-7e4defe35564)
- [P:CP.ReactiveUI.Primitives.Windows.Desktop.Security.CredentialPromptOptions.IsSaveSelected](#api-485547730bd8)
- [P:CP.ReactiveUI.Primitives.Windows.Desktop.Security.CredentialPromptOptions.Message](#api-9407ad2cffda)
- [P:CP.ReactiveUI.Primitives.Windows.Desktop.Security.CredentialPromptOptions.PreviousError](#api-87a45fac2232)
- [P:CP.ReactiveUI.Primitives.Windows.Desktop.Security.CredentialPromptOptions.ShowsSaveOption](#api-18e57e472b58)
- [P:CP.ReactiveUI.Primitives.Windows.Desktop.Security.CredentialPromptOptions.UserName](#api-e7fe67e4953c)

<a id="api-3f0556a47206"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Desktop.Security.CredentialPromptOptions.#ctor`

Creates the default CredentialPromptOptions value.

```csharp
public CP.ReactiveUI.Primitives.Windows.Desktop.Security.CredentialPromptOptions.CredentialPromptOptions()
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Security/CredentialPromptOptions.cs:15`.

```csharp
internal static class ApiExample
{
    internal static void Call()
    {
        new global::CP.ReactiveUI.Primitives.Windows.Desktop.Security.CredentialPromptOptions();
    }
}
```

<a id="api-7e4defe35564"></a>

## `P:CP.ReactiveUI.Primitives.Windows.Desktop.Security.CredentialPromptOptions.Caption`

Gets the title, up to 128 characters, or null for the title of Windows.

```csharp
public string? CP.ReactiveUI.Primitives.Windows.Desktop.Security.CredentialPromptOptions.Caption { get; init; }
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Security/CredentialPromptOptions.cs:18`.


Configuration: supply this init-only property in an object initializer when creating the containing instance.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Desktop.Security.CredentialPromptOptions receiver)
    {
        _ = receiver.@Caption;
    }
}
```

<a id="api-485547730bd8"></a>

## `P:CP.ReactiveUI.Primitives.Windows.Desktop.Security.CredentialPromptOptions.IsSaveSelected`

Gets a value indicating whether the check box is selected at the start.

```csharp
public bool CP.ReactiveUI.Primitives.Windows.Desktop.Security.CredentialPromptOptions.IsSaveSelected { get; init; }
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Security/CredentialPromptOptions.cs:33`.


Configuration: supply this init-only property in an object initializer when creating the containing instance.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Desktop.Security.CredentialPromptOptions receiver)
    {
        _ = receiver.@IsSaveSelected;
    }
}
```

<a id="api-9407ad2cffda"></a>

## `P:CP.ReactiveUI.Primitives.Windows.Desktop.Security.CredentialPromptOptions.Message`

Gets the text above the fields, up to 1024 characters, or null.

```csharp
public string? CP.ReactiveUI.Primitives.Windows.Desktop.Security.CredentialPromptOptions.Message { get; init; }
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Security/CredentialPromptOptions.cs:21`.


Configuration: supply this init-only property in an object initializer when creating the containing instance.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Desktop.Security.CredentialPromptOptions receiver)
    {
        _ = receiver.@Message;
    }
}
```

<a id="api-87a45fac2232"></a>

## `P:CP.ReactiveUI.Primitives.Windows.Desktop.Security.CredentialPromptOptions.PreviousError`

Gets the Windows error of the last sign-in, whose text the dialog shows, or zero. For example, 1326 is a wrong user name or password.

```csharp
public int CP.ReactiveUI.Primitives.Windows.Desktop.Security.CredentialPromptOptions.PreviousError { get; init; }
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Security/CredentialPromptOptions.cs:27`.


Configuration: supply this init-only property in an object initializer when creating the containing instance.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Desktop.Security.CredentialPromptOptions receiver)
    {
        _ = receiver.@PreviousError;
    }
}
```

<a id="api-18e57e472b58"></a>

## `P:CP.ReactiveUI.Primitives.Windows.Desktop.Security.CredentialPromptOptions.ShowsSaveOption`

Gets a value indicating whether the dialog shows the check box to remember the credentials.

```csharp
public bool CP.ReactiveUI.Primitives.Windows.Desktop.Security.CredentialPromptOptions.ShowsSaveOption { get; init; }
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Security/CredentialPromptOptions.cs:30`.


Configuration: supply this init-only property in an object initializer when creating the containing instance.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Desktop.Security.CredentialPromptOptions receiver)
    {
        _ = receiver.@ShowsSaveOption;
    }
}
```

<a id="api-e7fe67e4953c"></a>

## `P:CP.ReactiveUI.Primitives.Windows.Desktop.Security.CredentialPromptOptions.UserName`

Gets the user name to show at the start, or null.

```csharp
public string? CP.ReactiveUI.Primitives.Windows.Desktop.Security.CredentialPromptOptions.UserName { get; init; }
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Security/CredentialPromptOptions.cs:24`.


Configuration: supply this init-only property in an object initializer when creating the containing instance.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Desktop.Security.CredentialPromptOptions receiver)
    {
        _ = receiver.@UserName;
    }
}
```
