<!-- GENERATED PUBLIC API REFERENCE: tools/generate-api-reference.cs -->

<a href="../../README.md">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="../../assets/branding/logo-dark.svg">
    <source media="(prefers-color-scheme: light)" srcset="../../assets/branding/logo-light.svg">
    <img alt="CP.ReactiveUI.Primitives.Windows" src="../../assets/branding/logo-light.svg" height="64">
  </picture>
</a>

# CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Security.StoredCredential

Package: `CP.ReactiveUI.Primitives.Windows.Reactive`. [API index](../api-reference-generated.md).

## Callable members

- [M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Security.StoredCredential.#ctor(System.String,System.String,System.Byte[])](#api-2ee0ca315f52)
- [M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Security.StoredCredential.#ctor(System.String,System.String,System.String)](#api-99de2a78ec39)
- [M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Security.StoredCredential.GetPassword](#api-bf62aa39aae2)
- [M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Security.StoredCredential.GetSecret](#api-c125f5b2fe2a)
- [M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Security.StoredCredential.ToString](#api-96dee1fea420)
- [P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Security.StoredCredential.Comment](#api-40abd0aed37c)
- [P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Security.StoredCredential.Kind](#api-bbff967b6e32)
- [P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Security.StoredCredential.LastWritten](#api-f6ba055cf22e)
- [P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Security.StoredCredential.Persistence](#api-f1d06bf2e16b)
- [P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Security.StoredCredential.TargetName](#api-f808b88043b5)
- [P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Security.StoredCredential.UserName](#api-c2e5b9e49695)

<a id="api-2ee0ca315f52"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Security.StoredCredential.#ctor(System.String,System.String,System.Byte[])`

Initializes a new instance of the CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Security.StoredCredential class with secret bytes.

```csharp
public CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Security.StoredCredential.StoredCredential(string targetName, string? userName, byte[] secret)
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
        new global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Security.StoredCredential(@targetName, @userName, @secret);
    }
}
```

<a id="api-99de2a78ec39"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Security.StoredCredential.#ctor(System.String,System.String,System.String)`

Initializes a new instance of the CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Security.StoredCredential class with a password, which is stored as UTF-16.

```csharp
public CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Security.StoredCredential.StoredCredential(string targetName, string? userName, string password)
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
        new global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Security.StoredCredential(@targetName, @userName, @password);
    }
}
```

<a id="api-bf62aa39aae2"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Security.StoredCredential.GetPassword`

Reads the secret as UTF-16 text. The text stays in memory until the garbage collector frees it.

```csharp
public string CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Security.StoredCredential.GetPassword()
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Security/StoredCredential.cs:82`.

```csharp
internal static class ApiExample
{
    internal static global::System.IDisposable Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Security.StoredCredential receiver, global::System.IObserver<global::System.String> operationObserver)
    {
        return global::CP.ReactiveUI.Primitives.Windows.Operations.WindowsOperation.From(() => receiver.@GetPassword()).Select(value => value).Observe().Subscribe(operationObserver);
    }
}
```

<a id="api-c125f5b2fe2a"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Security.StoredCredential.GetSecret`

Copies the secret. Clear the array after use, for example with M:System.Array.Clear(System.Array,System.Int32,System.Int32).

```csharp
public byte[] CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Security.StoredCredential.GetSecret()
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Security/StoredCredential.cs:77`.

```csharp
internal static class ApiExample
{
    internal static global::System.IDisposable Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Security.StoredCredential receiver, global::System.IObserver<global::System.Byte[]> operationObserver)
    {
        return global::CP.ReactiveUI.Primitives.Windows.Operations.WindowsOperation.From(() => receiver.@GetSecret()).Select(value => value).Observe().Subscribe(operationObserver);
    }
}
```

<a id="api-96dee1fea420"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Security.StoredCredential.ToString`

Returns a string that represents the current object.

```csharp
public override string CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Security.StoredCredential.ToString()
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Security/StoredCredential.cs:85`.

```csharp
internal static class ApiExample
{
    internal static global::System.IDisposable Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Security.StoredCredential receiver, global::System.IObserver<global::System.String> operationObserver)
    {
        return global::CP.ReactiveUI.Primitives.Windows.Operations.WindowsOperation.From(() => receiver.@ToString()).Select(value => value).Observe().Subscribe(operationObserver);
    }
}
```

<a id="api-40abd0aed37c"></a>

## `P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Security.StoredCredential.Comment`

Gets the comment, up to 256 characters, or null.

```csharp
public string? CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Security.StoredCredential.Comment { get; init; }
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Security/StoredCredential.cs:69`.


Configuration: supply this init-only property in an object initializer when creating the containing instance.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Security.StoredCredential receiver)
    {
        _ = receiver.@Comment;
    }
}
```

<a id="api-bbff967b6e32"></a>

## `P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Security.StoredCredential.Kind`

Gets the kind of credential. Windows can return kinds that this enumeration does not name, for example certificates.

```csharp
public CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Security.CredentialKind CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Security.StoredCredential.Kind { get; init; }
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Security/StoredCredential.cs:63`.


Configuration: supply this init-only property in an object initializer when creating the containing instance.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Security.StoredCredential receiver)
    {
        _ = receiver.@Kind;
    }
}
```

<a id="api-f6ba055cf22e"></a>

## `P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Security.StoredCredential.LastWritten`

Gets when the credential was last written, or null before it is stored.

```csharp
public System.DateTimeOffset? CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Security.StoredCredential.LastWritten { get; internal init; }
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Security/StoredCredential.cs:72`.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Security.StoredCredential receiver)
    {
        _ = receiver.@LastWritten;
    }
}
```

<a id="api-f1d06bf2e16b"></a>

## `P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Security.StoredCredential.Persistence`

Gets how long Windows keeps the credential.

```csharp
public CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Security.CredentialPersistence CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Security.StoredCredential.Persistence { get; init; }
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Security/StoredCredential.cs:66`.


Configuration: supply this init-only property in an object initializer when creating the containing instance.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Security.StoredCredential receiver)
    {
        _ = receiver.@Persistence;
    }
}
```

<a id="api-f808b88043b5"></a>

## `P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Security.StoredCredential.TargetName`

Gets the unique name. Windows ignores its case.

```csharp
public string CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Security.StoredCredential.TargetName { get; }
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Security/StoredCredential.cs:57`.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Security.StoredCredential receiver)
    {
        _ = receiver.@TargetName;
    }
}
```

<a id="api-c2e5b9e49695"></a>

## `P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Security.StoredCredential.UserName`

Gets the user name, or null.

```csharp
public string? CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Security.StoredCredential.UserName { get; }
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/Security/StoredCredential.cs:60`.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Security.StoredCredential receiver)
    {
        _ = receiver.@UserName;
    }
}
```
