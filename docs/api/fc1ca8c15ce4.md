<!-- GENERATED PUBLIC API REFERENCE: tools/generate-api-reference.cs -->

<a href="../../README.md">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="../../assets/branding/logo-dark.svg">
    <source media="(prefers-color-scheme: light)" srcset="../../assets/branding/logo-light.svg">
    <img alt="CP.ReactiveUI.Primitives.Windows" src="../../assets/branding/logo-light.svg" height="64">
  </picture>
</a>

# CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.HardwarePhysicalDisk

Package: `CP.ReactiveUI.Primitives.Windows`. [API index](../api-reference-generated.md).

## Callable members

- [P:CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.HardwarePhysicalDisk.BusTypeCode](#api-b692284bd91b)
- [P:CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.HardwarePhysicalDisk.DeviceId](#api-d1bb78375185)
- [P:CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.HardwarePhysicalDisk.FriendlyName](#api-76706743223c)
- [P:CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.HardwarePhysicalDisk.HealthStatusCode](#api-fa02785446f1)
- [P:CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.HardwarePhysicalDisk.MediaTypeCode](#api-829dccfdf6bf)
- [P:CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.HardwarePhysicalDisk.SerialNumber](#api-a817c92b3385)
- [P:CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.HardwarePhysicalDisk.SizeBytes](#api-48c2ecbc2e4d)
- [P:CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.HardwarePhysicalDisk.SpindleSpeedRpm](#api-862bba03679a)
- [P:CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.HardwarePhysicalDisk.UniqueId](#api-d23de53f8717)

<a id="api-b692284bd91b"></a>

## `P:CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.HardwarePhysicalDisk.BusTypeCode`

Gets bus type code (BusType) as reported by WMI.

```csharp
public uint? CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.HardwarePhysicalDisk.BusTypeCode { get; }
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/SystemMonitoring/HardwarePhysicalDisk.cs:47`.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.HardwarePhysicalDisk receiver)
    {
        _ = receiver.@BusTypeCode;
    }
}
```

<a id="api-d1bb78375185"></a>

## `P:CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.HardwarePhysicalDisk.DeviceId`

Gets device id (DeviceId) as reported by WMI.

```csharp
public string? CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.HardwarePhysicalDisk.DeviceId { get; }
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/SystemMonitoring/HardwarePhysicalDisk.cs:32`.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.HardwarePhysicalDisk receiver)
    {
        _ = receiver.@DeviceId;
    }
}
```

<a id="api-76706743223c"></a>

## `P:CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.HardwarePhysicalDisk.FriendlyName`

Gets friendly name (FriendlyName) as reported by WMI.

```csharp
public string? CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.HardwarePhysicalDisk.FriendlyName { get; }
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/SystemMonitoring/HardwarePhysicalDisk.cs:35`.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.HardwarePhysicalDisk receiver)
    {
        _ = receiver.@FriendlyName;
    }
}
```

<a id="api-fa02785446f1"></a>

## `P:CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.HardwarePhysicalDisk.HealthStatusCode`

Gets health status code (HealthStatus) as reported by WMI.

```csharp
public uint? CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.HardwarePhysicalDisk.HealthStatusCode { get; }
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/SystemMonitoring/HardwarePhysicalDisk.cs:53`.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.HardwarePhysicalDisk receiver)
    {
        _ = receiver.@HealthStatusCode;
    }
}
```

<a id="api-829dccfdf6bf"></a>

## `P:CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.HardwarePhysicalDisk.MediaTypeCode`

Gets media type code (MediaType) as reported by WMI.

```csharp
public uint? CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.HardwarePhysicalDisk.MediaTypeCode { get; }
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/SystemMonitoring/HardwarePhysicalDisk.cs:50`.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.HardwarePhysicalDisk receiver)
    {
        _ = receiver.@MediaTypeCode;
    }
}
```

<a id="api-a817c92b3385"></a>

## `P:CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.HardwarePhysicalDisk.SerialNumber`

Gets serial number (SerialNumber) as reported by WMI.

```csharp
public string? CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.HardwarePhysicalDisk.SerialNumber { get; }
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/SystemMonitoring/HardwarePhysicalDisk.cs:38`.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.HardwarePhysicalDisk receiver)
    {
        _ = receiver.@SerialNumber;
    }
}
```

<a id="api-48c2ecbc2e4d"></a>

## `P:CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.HardwarePhysicalDisk.SizeBytes`

Gets size bytes (Size) as reported by WMI.

```csharp
public ulong? CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.HardwarePhysicalDisk.SizeBytes { get; }
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/SystemMonitoring/HardwarePhysicalDisk.cs:44`.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.HardwarePhysicalDisk receiver)
    {
        _ = receiver.@SizeBytes;
    }
}
```

<a id="api-862bba03679a"></a>

## `P:CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.HardwarePhysicalDisk.SpindleSpeedRpm`

Gets spindle speed rpm (SpindleSpeed) as reported by WMI.

```csharp
public uint? CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.HardwarePhysicalDisk.SpindleSpeedRpm { get; }
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/SystemMonitoring/HardwarePhysicalDisk.cs:56`.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.HardwarePhysicalDisk receiver)
    {
        _ = receiver.@SpindleSpeedRpm;
    }
}
```

<a id="api-d23de53f8717"></a>

## `P:CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.HardwarePhysicalDisk.UniqueId`

Gets unique id (UniqueId) as reported by WMI.

```csharp
public string? CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.HardwarePhysicalDisk.UniqueId { get; }
```

Availability: net10.0-windows, net11.0-windows, net47, net471, net472, net48, net481. Source: `src/CP.ReactiveUI.Primitives.Windows/Desktop/SystemMonitoring/HardwarePhysicalDisk.cs:41`.

```csharp
internal static class ApiExample
{
    internal static void Call(global::CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring.HardwarePhysicalDisk receiver)
    {
        _ = receiver.@UniqueId;
    }
}
```
