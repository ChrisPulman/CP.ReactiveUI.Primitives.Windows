<!-- GENERATED PUBLIC API REFERENCE: tools/generate-api-reference.cs -->

<a href="../../README.md">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="../../assets/branding/logo-dark.svg">
    <source media="(prefers-color-scheme: light)" srcset="../../assets/branding/logo-light.svg">
    <img alt="CP.ReactiveUI.Primitives.Windows" src="../../assets/branding/logo-light.svg" height="64">
  </picture>
</a>

# CP.ReactiveUI.Primitives.Windows.Desktop.Security.StoredCredential

Package: `CP.ReactiveUI.Primitives.Windows`. [API index](../api-reference-generated.md).

## Callable members

- [M:CP.ReactiveUI.Primitives.Windows.Desktop.Security.StoredCredential.#ctor(System.String,System.String,System.Byte[])](#api-b39913eda2c1)
- [M:CP.ReactiveUI.Primitives.Windows.Desktop.Security.StoredCredential.#ctor(System.String,System.String,System.String)](#api-88919d2cba87)
- [M:CP.ReactiveUI.Primitives.Windows.Desktop.Security.StoredCredential.GetPassword](#api-d058dd7655b2)
- [M:CP.ReactiveUI.Primitives.Windows.Desktop.Security.StoredCredential.GetSecret](#api-85af487d62f9)
- [M:CP.ReactiveUI.Primitives.Windows.Desktop.Security.StoredCredential.ToString](#api-cb0ff1f82abd)
- [P:CP.ReactiveUI.Primitives.Windows.Desktop.Security.StoredCredential.Comment](#api-fe2488990f58)
- [P:CP.ReactiveUI.Primitives.Windows.Desktop.Security.StoredCredential.Kind](#api-1fa8cc3b4060)
- [P:CP.ReactiveUI.Primitives.Windows.Desktop.Security.StoredCredential.LastWritten](#api-8e3c6920b3fe)
- [P:CP.ReactiveUI.Primitives.Windows.Desktop.Security.StoredCredential.Persistence](#api-5e69f1f80784)
- [P:CP.ReactiveUI.Primitives.Windows.Desktop.Security.StoredCredential.TargetName](#api-72e140ae9ab9)
- [P:CP.ReactiveUI.Primitives.Windows.Desktop.Security.StoredCredential.UserName](#api-25507a52fd2c)

<a id="api-b39913eda2c1"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Desktop.Security.StoredCredential.#ctor(System.String,System.String,System.Byte[])`

Initializes a new instance of the CP.ReactiveUI.Primitives.Windows.Desktop.Security.StoredCredential class with secret bytes.

```csharp
public CP.ReactiveUI.Primitives.Windows.Desktop.Security.StoredCredential.StoredCredential(string targetName, string? userName, byte[] secret)
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Security/StoredCredential.cs:41`.

- `targetName` (`string`): The unique name, for example Company.Product/server.
- `userName` (`string?`): The user name, or null.
- `secret` (`byte[]`): The secret, up to 2560 bytes. It is copied.

```csharp
internal static class ApiExample
{
    internal static void Call(global::System.String @targetName, global::System.String? @userName, global::System.Byte[] @secret)
    {
        new global::CP.ReactiveUI.Primitives.Windows.Desktop.Security.StoredCredential(@targetName, @userName, @secret);
    }
}
```

<a id="api-88919d2cba87"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Desktop.Security.StoredCredential.#ctor(System.String,System.String,System.String)`

Initializes a new instance of the CP.ReactiveUI.Primitives.Windows.Desktop.Security.StoredCredential class with a password, which is stored as UTF-16.

```csharp
public CP.ReactiveUI.Primitives.Windows.Desktop.Security.StoredCredential.StoredCredential(string targetName, string? userName, string password)
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Security/StoredCredential.cs:32`.

- `targetName` (`string`): The unique name, for example Company.Product/server.
- `userName` (`string?`): The user name, or null.
- `password` (`string`): The password, up to 1280 characters.

```csharp
internal static class ApiExample
{
    internal static void Call(global::System.String @targetName, global::System.String? @userName, global::System.String @password)
    {
        new global::CP.ReactiveUI.Primitives.Windows.Desktop.Security.StoredCredential(@targetName, @userName, @password);
    }
}
```

<a id="api-d058dd7655b2"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Desktop.Security.StoredCredential.GetPassword`

Reads the secret as UTF-16 text. The text stays in memory until the garbage collector frees it.

```csharp
public string CP.ReactiveUI.Primitives.Windows.Desktop.Security.StoredCredential.GetPassword()
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Security/StoredCredential.cs:82`.

```csharp
internal static class ApiExample
{
    internal static global::System.IDisposable Call(global::CP.ReactiveUI.Primitives.Windows.Desktop.Security.StoredCredential receiver, global::System.IObserver<global::System.String> operationObserver)
    {
        return global::CP.ReactiveUI.Primitives.Windows.Operations.WindowsOperation.From(() => receiver.@GetPassword()).Select(value => value).Observe().Subscribe(operationObserver);
    }
}
```

<a id="api-85af487d62f9"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Desktop.Security.StoredCredential.GetSecret`

Copies the secret. Clear the array after use, for example with M:System.Array.Clear(System.Array,System.Int32,System.Int32).

```csharp
public byte[] CP.ReactiveUI.Primitives.Windows.Desktop.Security.StoredCredential.GetSecret()
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Security/StoredCredential.cs:77`.

```csharp
internal static class ApiExample
{
    internal static global::System.IDisposable Call(global::CP.ReactiveUI.Primitives.Windows.Desktop.Security.StoredCredential receiver, global::System.IObserver<global::System.Byte[]> operationObserver)
    {
        return global::CP.ReactiveUI.Primitives.Windows.Operations.WindowsOperation.From(() => receiver.@GetSecret()).Select(value => value).Observe().Subscribe(operationObserver);
    }
}
```

<a id="api-cb0ff1f82abd"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Desktop.Security.StoredCredential.ToString`

Returns a string that represents the current object.

```csharp
public override string CP.ReactiveUI.Primitives.Windows.Desktop.Security.StoredCredential.ToString()
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Security/StoredCredential.cs:85`.

```csharp
internal static class ApiExample
{
    internal static global::System.IDisposable Call(global::CP.ReactiveUI.Primitives.Windows.Desktop.Security.StoredCredential receiver, global::System.IObserver<global::System.String> operationObserver)
    {
        return global::CP.ReactiveUI.Primitives.Windows.Operations.WindowsOperation.From(() => receiver.@ToString()).Select(value => value).Observe().Subscribe(operationObserver);
    }
}
```

<a id="api-fe2488990f58"></a>

## `P:CP.ReactiveUI.Primitives.Windows.Desktop.Security.StoredCredential.Comment`

Gets the comment, up to 256 characters, or null.

```csharp
public string? CP.ReactiveUI.Primitives.Windows.Desktop.Security.StoredCredential.Comment { get; init; }
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Security/StoredCredential.cs:69`.


Configuration: supply this init-only property in an object initializer when creating the containing instance.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Desktop.Security.StoredCredential receiver)
    {
        _ = receiver.@Comment;
    }
}
```

<a id="api-1fa8cc3b4060"></a>

## `P:CP.ReactiveUI.Primitives.Windows.Desktop.Security.StoredCredential.Kind`

Gets the kind of credential. Windows can return kinds that this enumeration does not name, for example certificates.

```csharp
public CP.ReactiveUI.Primitives.Windows.Desktop.Security.CredentialKind CP.ReactiveUI.Primitives.Windows.Desktop.Security.StoredCredential.Kind { get; init; }
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Security/StoredCredential.cs:63`.


Configuration: supply this init-only property in an object initializer when creating the containing instance.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Desktop.Security.StoredCredential receiver)
    {
        _ = receiver.@Kind;
    }
}
```

<a id="api-8e3c6920b3fe"></a>

## `P:CP.ReactiveUI.Primitives.Windows.Desktop.Security.StoredCredential.LastWritten`

Gets when the credential was last written, or null before it is stored.

```csharp
public System.DateTimeOffset? CP.ReactiveUI.Primitives.Windows.Desktop.Security.StoredCredential.LastWritten { get; internal init; }
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Security/StoredCredential.cs:72`.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Desktop.Security.StoredCredential receiver)
    {
        _ = receiver.@LastWritten;
    }
}
```

<a id="api-5e69f1f80784"></a>

## `P:CP.ReactiveUI.Primitives.Windows.Desktop.Security.StoredCredential.Persistence`

Gets how long Windows keeps the credential.

```csharp
public CP.ReactiveUI.Primitives.Windows.Desktop.Security.CredentialPersistence CP.ReactiveUI.Primitives.Windows.Desktop.Security.StoredCredential.Persistence { get; init; }
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Security/StoredCredential.cs:66`.


Configuration: supply this init-only property in an object initializer when creating the containing instance.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Desktop.Security.StoredCredential receiver)
    {
        _ = receiver.@Persistence;
    }
}
```

<a id="api-72e140ae9ab9"></a>

## `P:CP.ReactiveUI.Primitives.Windows.Desktop.Security.StoredCredential.TargetName`

Gets the unique name. Windows ignores its case.

```csharp
public string CP.ReactiveUI.Primitives.Windows.Desktop.Security.StoredCredential.TargetName { get; }
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Security/StoredCredential.cs:57`.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Desktop.Security.StoredCredential receiver)
    {
        _ = receiver.@TargetName;
    }
}
```

<a id="api-25507a52fd2c"></a>

## `P:CP.ReactiveUI.Primitives.Windows.Desktop.Security.StoredCredential.UserName`

Gets the user name, or null.

```csharp
public string? CP.ReactiveUI.Primitives.Windows.Desktop.Security.StoredCredential.UserName { get; }
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Security/StoredCredential.cs:60`.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Desktop.Security.StoredCredential receiver)
    {
        _ = receiver.@UserName;
    }
}
```
