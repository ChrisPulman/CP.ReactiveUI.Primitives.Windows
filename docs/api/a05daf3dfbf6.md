<!-- GENERATED PUBLIC API REFERENCE: tools/generate-api-reference.cs -->

<a href="../../README.md">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="../../assets/branding/logo-dark.svg">
    <source media="(prefers-color-scheme: light)" srcset="../../assets/branding/logo-light.svg">
    <img alt="CP.ReactiveUI.Primitives.Windows" src="../../assets/branding/logo-light.svg" height="64">
  </picture>
</a>

# CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.WirelessConnection

Package: `CP.ReactiveUI.Primitives.Windows.Reactive`. [API index](../api-reference-generated.md).

## Callable members

- [M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.WirelessConnection.#ctor(System.String,System.String,System.Net.NetworkInformation.PhysicalAddress,System.Int32,System.Int64,System.Int64,CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.WirelessSecurity)](#api-c895a0cb8958)
- [M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.WirelessConnection.Deconstruct(System.String@,System.String@,System.Net.NetworkInformation.PhysicalAddress@,System.Int32@,System.Int64@,System.Int64@,CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.WirelessSecurity@)](#api-011abb483c7c)
- [M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.WirelessConnection.Equals(CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.WirelessConnection)](#api-adc166c2e075)
- [M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.WirelessConnection.Equals(System.Object)](#api-75880115843e)
- [M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.WirelessConnection.GetHashCode](#api-44bfaf35fb21)
- [M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.WirelessConnection.ToString](#api-59f6775e07ca)
- [M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.WirelessConnection.op_Equality(CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.WirelessConnection,CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.WirelessConnection)](#api-095badc64d68)
- [M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.WirelessConnection.op_Inequality(CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.WirelessConnection,CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.WirelessConnection)](#api-387c6153f35b)
- [P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.WirelessConnection.AccessPoint](#api-1131e9d447f7)
- [P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.WirelessConnection.ProfileName](#api-38c87b31f5d4)
- [P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.WirelessConnection.ReceiveKilobitsPerSecond](#api-85b9e789acca)
- [P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.WirelessConnection.Security](#api-47d38a61ab23)
- [P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.WirelessConnection.SignalQuality](#api-d3cdbd36b760)
- [P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.WirelessConnection.Ssid](#api-16e0005c7b9f)
- [P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.WirelessConnection.TransmitKilobitsPerSecond](#api-bd229e37b0fb)

<a id="api-c895a0cb8958"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.WirelessConnection.#ctor(System.String,System.String,System.Net.NetworkInformation.PhysicalAddress,System.Int32,System.Int64,System.Int64,CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.WirelessSecurity)`

Describes the current connection of a Wi-Fi adapter.

```csharp
public CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.WirelessConnection.WirelessConnection(string Ssid, string ProfileName, System.Net.NetworkInformation.PhysicalAddress AccessPoint, int SignalQuality, long ReceiveKilobitsPerSecond, long TransmitKilobitsPerSecond, CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.WirelessSecurity Security)
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/SystemMonitoring/WirelessConnection.cs:23`.

- `Ssid` (`string`): The name of the network.
- `ProfileName` (`string`): The saved profile of the connection, or an empty string.
- `AccessPoint` (`System.Net.NetworkInformation.PhysicalAddress`): The hardware address of the access point.
- `SignalQuality` (`int`): The signal quality from 0 to 100.
- `ReceiveKilobitsPerSecond` (`long`): The receiving rate.
- `TransmitKilobitsPerSecond` (`long`): The transmission rate.
- `Security` (`CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.WirelessSecurity`): How the network checks its users.

```csharp
internal static class ApiExample
{
    internal static void Call(global::System.String @Ssid, global::System.String @ProfileName, global::System.Net.NetworkInformation.PhysicalAddress @AccessPoint, global::System.Int32 @SignalQuality, global::System.Int64 @ReceiveKilobitsPerSecond, global::System.Int64 @TransmitKilobitsPerSecond, global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.WirelessSecurity @Security)
    {
        new global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.WirelessConnection(@Ssid, @ProfileName, @AccessPoint, @SignalQuality, @ReceiveKilobitsPerSecond, @TransmitKilobitsPerSecond, @Security);
    }
}
```

<a id="api-011abb483c7c"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.WirelessConnection.Deconstruct(System.String@,System.String@,System.Net.NetworkInformation.PhysicalAddress@,System.Int32@,System.Int64@,System.Int64@,CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.WirelessSecurity@)`

Copies the value's components into the corresponding output parameters.

```csharp
public void CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.WirelessConnection.Deconstruct(out string Ssid, out string ProfileName, out System.Net.NetworkInformation.PhysicalAddress AccessPoint, out int SignalQuality, out long ReceiveKilobitsPerSecond, out long TransmitKilobitsPerSecond, out CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.WirelessSecurity Security)
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/SystemMonitoring/WirelessConnection.cs:23`.

- `Ssid` (`string`): The name of the network.
- `ProfileName` (`string`): The saved profile of the connection, or an empty string.
- `AccessPoint` (`System.Net.NetworkInformation.PhysicalAddress`): The hardware address of the access point.
- `SignalQuality` (`int`): The signal quality from 0 to 100.
- `ReceiveKilobitsPerSecond` (`long`): The receiving rate.
- `TransmitKilobitsPerSecond` (`long`): The transmission rate.
- `Security` (`CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.WirelessSecurity`): How the network checks its users.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.WirelessConnection receiver, out global::System.String @Ssid, out global::System.String @ProfileName, out global::System.Net.NetworkInformation.PhysicalAddress @AccessPoint, out global::System.Int32 @SignalQuality, out global::System.Int64 @ReceiveKilobitsPerSecond, out global::System.Int64 @TransmitKilobitsPerSecond, out global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.WirelessSecurity @Security)
    {
        receiver.@Deconstruct(out @Ssid, out @ProfileName, out @AccessPoint, out @SignalQuality, out @ReceiveKilobitsPerSecond, out @TransmitKilobitsPerSecond, out @Security);
    }
}
```

<a id="api-adc166c2e075"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.WirelessConnection.Equals(CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.WirelessConnection)`

Tests equality using the generated value-equality contract for WirelessConnection.

```csharp
public bool CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.WirelessConnection.Equals(CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.WirelessConnection? other)
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/SystemMonitoring/WirelessConnection.cs:23`.

- `other` (`CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.WirelessConnection?`): The other supplied to this call.

```csharp
internal static class ApiExample
{
    internal static global::System.IDisposable Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.WirelessConnection receiver, global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.WirelessConnection? @other, global::System.IObserver<global::System.Boolean> operationObserver)
    {
        return global::CP.ReactiveUI.Primitives.Windows.Operations.WindowsOperation.From(() => receiver.@Equals(@other)).Select(value => value).Observe().Subscribe(operationObserver);
    }
}
```

<a id="api-75880115843e"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.WirelessConnection.Equals(System.Object)`

Tests equality using the generated value-equality contract for WirelessConnection.

```csharp
public override bool CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.WirelessConnection.Equals(object? obj)
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/SystemMonitoring/WirelessConnection.cs:23`.

- `obj` (`object?`): The obj supplied to this call.

```csharp
internal static class ApiExample
{
    internal static global::System.IDisposable Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.WirelessConnection receiver, global::System.Object? @obj, global::System.IObserver<global::System.Boolean> operationObserver)
    {
        return global::CP.ReactiveUI.Primitives.Windows.Operations.WindowsOperation.From(() => receiver.@Equals(@obj)).Select(value => value).Observe().Subscribe(operationObserver);
    }
}
```

<a id="api-44bfaf35fb21"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.WirelessConnection.GetHashCode`

Computes a hash code consistent with the generated value-equality contract for WirelessConnection.

```csharp
public override int CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.WirelessConnection.GetHashCode()
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/SystemMonitoring/WirelessConnection.cs:23`.

```csharp
internal static class ApiExample
{
    internal static global::System.IDisposable Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.WirelessConnection receiver, global::System.IObserver<global::System.Int32> operationObserver)
    {
        return global::CP.ReactiveUI.Primitives.Windows.Operations.WindowsOperation.From(() => receiver.@GetHashCode()).Select(value => value).Observe().Subscribe(operationObserver);
    }
}
```

<a id="api-59f6775e07ca"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.WirelessConnection.ToString`

Formats the value using the generated WirelessConnection representation.

```csharp
public override string CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.WirelessConnection.ToString()
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/SystemMonitoring/WirelessConnection.cs:23`.

```csharp
internal static class ApiExample
{
    internal static global::System.IDisposable Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.WirelessConnection receiver, global::System.IObserver<global::System.String> operationObserver)
    {
        return global::CP.ReactiveUI.Primitives.Windows.Operations.WindowsOperation.From(() => receiver.@ToString()).Select(value => value).Observe().Subscribe(operationObserver);
    }
}
```

<a id="api-095badc64d68"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.WirelessConnection.op_Equality(CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.WirelessConnection,CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.WirelessConnection)`

Tests whether both operands have equal component values.

```csharp
public static bool CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.WirelessConnection.operator ==(CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.WirelessConnection? left, CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.WirelessConnection? right)
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/SystemMonitoring/WirelessConnection.cs:23`.

- `left` (`CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.WirelessConnection?`): The left supplied to this call.
- `right` (`CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.WirelessConnection?`): The right supplied to this call.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.WirelessConnection? @left, global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.WirelessConnection? @right)
    {
        _ = @left == @right;
    }
}
```

<a id="api-387c6153f35b"></a>

## `M:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.WirelessConnection.op_Inequality(CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.WirelessConnection,CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.WirelessConnection)`

Tests whether the operands have different component values.

```csharp
public static bool CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.WirelessConnection.operator !=(CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.WirelessConnection? left, CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.WirelessConnection? right)
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/SystemMonitoring/WirelessConnection.cs:23`.

- `left` (`CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.WirelessConnection?`): The left supplied to this call.
- `right` (`CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.WirelessConnection?`): The right supplied to this call.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.WirelessConnection? @left, global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.WirelessConnection? @right)
    {
        _ = @left != @right;
    }
}
```

<a id="api-1131e9d447f7"></a>

## `P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.WirelessConnection.AccessPoint`

Gets or initializes the hardware address of the access point.

```csharp
public System.Net.NetworkInformation.PhysicalAddress CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.WirelessConnection.AccessPoint { get; init; }
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/SystemMonitoring/WirelessConnection.cs:26`.


Configuration: supply this init-only property in an object initializer when creating the containing instance.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.WirelessConnection receiver)
    {
        _ = receiver.@AccessPoint;
    }
}
```

<a id="api-38c87b31f5d4"></a>

## `P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.WirelessConnection.ProfileName`

Gets or initializes the saved profile of the connection, or an empty string.

```csharp
public string CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.WirelessConnection.ProfileName { get; init; }
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/SystemMonitoring/WirelessConnection.cs:25`.


Configuration: supply this init-only property in an object initializer when creating the containing instance.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.WirelessConnection receiver)
    {
        _ = receiver.@ProfileName;
    }
}
```

<a id="api-85b9e789acca"></a>

## `P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.WirelessConnection.ReceiveKilobitsPerSecond`

Gets or initializes the receiving rate.

```csharp
public long CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.WirelessConnection.ReceiveKilobitsPerSecond { get; init; }
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/SystemMonitoring/WirelessConnection.cs:28`.


Configuration: supply this init-only property in an object initializer when creating the containing instance.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.WirelessConnection receiver)
    {
        _ = receiver.@ReceiveKilobitsPerSecond;
    }
}
```

<a id="api-47d38a61ab23"></a>

## `P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.WirelessConnection.Security`

Gets or initializes how the network checks its users.

```csharp
public CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.WirelessSecurity CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.WirelessConnection.Security { get; init; }
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/SystemMonitoring/WirelessConnection.cs:30`.


Configuration: supply this init-only property in an object initializer when creating the containing instance.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.WirelessConnection receiver)
    {
        _ = receiver.@Security;
    }
}
```

<a id="api-d3cdbd36b760"></a>

## `P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.WirelessConnection.SignalQuality`

Gets or initializes the signal quality from 0 to 100.

```csharp
public int CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.WirelessConnection.SignalQuality { get; init; }
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/SystemMonitoring/WirelessConnection.cs:27`.


Configuration: supply this init-only property in an object initializer when creating the containing instance.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.WirelessConnection receiver)
    {
        _ = receiver.@SignalQuality;
    }
}
```

<a id="api-16e0005c7b9f"></a>

## `P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.WirelessConnection.Ssid`

Gets or initializes the name of the network.

```csharp
public string CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.WirelessConnection.Ssid { get; init; }
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/SystemMonitoring/WirelessConnection.cs:24`.


Configuration: supply this init-only property in an object initializer when creating the containing instance.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.WirelessConnection receiver)
    {
        _ = receiver.@Ssid;
    }
}
```

<a id="api-bd229e37b0fb"></a>

## `P:CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.WirelessConnection.TransmitKilobitsPerSecond`

Gets or initializes the transmission rate.

```csharp
public long CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.WirelessConnection.TransmitKilobitsPerSecond { get; init; }
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/SystemMonitoring/WirelessConnection.cs:29`.


Configuration: supply this init-only property in an object initializer when creating the containing instance.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring.WirelessConnection receiver)
    {
        _ = receiver.@TransmitKilobitsPerSecond;
    }
}
```
