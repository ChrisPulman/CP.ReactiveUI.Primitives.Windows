// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using Microsoft.Win32;

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Devices.Structs;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Devices.Structs;
#endif
/// <summary>
/// Contains information about a class of devices.
/// See <a href="https://www.pinvoke.net/default.aspx/Structures.DEV_BROADCAST_DEVICEINTERFACE">DEV_BROADCAST_DEVICEINTERFACE</a>
/// And <a href="https://docs.microsoft.com/en-us/windows/win32/api/dbt/ns-dbt-dev_broadcast_deviceinterface_w">DEV_BROADCAST_DEVICEINTERFACE_W structure</a>
/// </summary>
[System.Diagnostics.DebuggerDisplay("DevBroadcastDeviceInterface: {DeviceClassGuid}")]
[StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
public struct DevBroadcastDeviceInterface : IEquatable<DevBroadcastDeviceInterface>
{
    /// <summary>The size of the marshalled structure in bytes, rounded up to the alignment of its members.</summary>
    internal const int MarshalledSize = (NameOffset + (NameCapacity * sizeof(char)) + sizeof(int) - 1) / sizeof(int) * sizeof(int);

    /// <summary>The byte offset of the device interface class GUID.</summary>
    private const int ClassGuidOffset = DeviceBroadcastPayload.HeaderSize;

    /// <summary>The byte offset of the device name.</summary>
    private const int NameOffset = ClassGuidOffset + 16;

    /// <summary>The number of characters in the marshalled device name, including the terminating null character.</summary>
    private const int NameCapacity = 255;

    /// <summary>The prefix that Windows puts in front of a device path.</summary>
    private const string DevicePathPrefix = @"\\?\";

    /// <summary>The expected number of regex groups for single-value identifiers.</summary>
    private const int IdentifierGroupCount = 2;

    /// <summary>The expected number of regex groups for vendor identifiers.</summary>
    private const int VendorGroupCount = 3;

    /// <summary>The number of registry-path segments required for a device path.</summary>
    private const int MinimumRegistryPathParts = 3;

    /// <summary>The prefix length for a device registry path segment.</summary>
    private const int DeviceRegistryPrefixLength = 2;

    /// <summary>The timeout for device identifier regular expressions.</summary>
    private static readonly TimeSpan RegexTimeout = TimeSpan.FromSeconds(1.0);

    /// <summary>The vendor identifier regular expression.</summary>
    private static readonly Regex VendorExpression = new("V(ID|EN)_([0-9A-F]{4})", RegexOptions.IgnoreCase, RegexTimeout);

    /// <summary>The device identifier regular expression.</summary>
    private static readonly Regex DeviceIdExpression = new("DEV_([0-9A-F]{4})", RegexOptions.IgnoreCase, RegexTimeout);

    /// <summary>The product identifier regular expression.</summary>
    private static readonly Regex ProductExpression = new("PID_([0-9A-F]{4})", RegexOptions.IgnoreCase, RegexTimeout);

    /// <summary>The device type regular expression.</summary>
    private static readonly Regex DeviceTypeExpression = new("\\\\\\?\\\\([A-Z]+)#", RegexOptions.IgnoreCase, RegexTimeout);

    /// <summary>Reads device-registry values for the current process.</summary>
    private static Func<string, string, object> _readRegistryValue = ReadRegistryValue;

    /// <summary>The structure size.</summary>
    private int _size;

    /// <summary>The device type.</summary>
    private DeviceBroadcastDeviceType _deviceType;

    /// <summary>The reserved value.</summary>
    private int _reserved;

    /// <summary>The device class GUID.</summary>
    private Guid _classGuid;

    /// <summary>The device name.</summary>
    [MarshalAs(UnmanagedType.ByValTStr, SizeConst = NameCapacity)]
    private string _name;

    /// <summary>
    /// Gets or sets the GUID for the interface device class.
    /// The GUID for the interface device class.
    /// This is the Device Interface Class GUID that comes from the device notification message.
    /// For the Device Setup Class GUID shown in Device Manager, use <see cref="P:CP.ReactiveUI.Primitives.Windows.Desktop.Devices.Structs.DevBroadcastDeviceInterface.DeviceSetupClassGuid" /> instead.
    /// </summary>
    public Guid DeviceClassGuid
    {
        get => _classGuid;
        set => _classGuid = value;
    }

    /// <summary>Gets the name of the device.</summary>
    public readonly string Name => _name;

    /// <summary>Gets the display name of the device.</summary>
    public readonly string DisplayName
    {
        get
        {
            if (string.IsNullOrEmpty(_name))
            {
                return _name;
            }

            var displayName = _name.StartsWith(DevicePathPrefix, StringComparison.Ordinal)
                ? SpanText.Slice(_name, DevicePathPrefix.Length)
                : _name;
            var classMarkerIndex = displayName.LastIndexOf("#{", StringComparison.Ordinal);
            if (classMarkerIndex >= 0)
            {
                displayName = SpanText.Create(displayName.AsSpan(0, classMarkerIndex));
            }

            return displayName.Replace('#', '\\');
        }
    }

    /// <summary>Gets returns a more friendly name for the device.</summary>
    public readonly string FriendlyDeviceName => GetFriendlyDeviceName();

    /// <summary>
    /// Gets returns the Device Setup Class GUID from the Windows registry.
    /// This is the Class GUID shown in Device Manager (e.g., {4d36e968-e325-11ce-bfc1-08002be10318} for Display adapters).
    /// This differs from <see cref="DeviceClassGuid" />, which is the notification Device Interface Class GUID.
    /// Returns null if the registry key cannot be accessed or the ClassGUID value is not found.
    /// </summary>
    public readonly Guid? DeviceSetupClassGuid =>
        _readRegistryValue(_name, "ClassGUID") is string classGuidString
            && Guid.TryParse(classGuidString, out var classGuid)
            ? classGuid
            : null;

    /// <summary>Gets returns the device type, e.g. USB or HID.</summary>
    public readonly string DeviceType
    {
        get
        {
            var match = DeviceTypeExpression.Match(_name);
            return match.Groups.Count == IdentifierGroupCount ? match.Groups[1].Value : null;
        }
    }

    /// <summary>Gets is this a USB device?</summary>
    public readonly bool IsUsb => "USB".Equals(DeviceType, StringComparison.OrdinalIgnoreCase);

    /// <summary>Gets is this a PCI device?</summary>
    public readonly bool IsPci => "PCI".Equals(DeviceType, StringComparison.OrdinalIgnoreCase);

    /// <summary>Gets returns the Device ID of the device.</summary>
    public readonly string DeviceId
    {
        get
        {
            var match = DeviceIdExpression.Match(_name);
            return match.Groups.Count == IdentifierGroupCount ? match.Groups[1].Value : null;
        }
    }

    /// <summary>Gets returns the Vendor ID of the device.</summary>
    public readonly string VendorId
    {
        get
        {
            var match = VendorExpression.Match(_name);
            return match.Groups.Count == VendorGroupCount ? match.Groups[2].Value : null;
        }
    }

    /// <summary>Gets returns the Vendor ID of the device.</summary>
    public readonly string ProductId
    {
        get
        {
            var match = ProductExpression.Match(_name);
            return match.Groups.Count == IdentifierGroupCount ? match.Groups[1].Value : null;
        }
    }

    /// <summary>Gets try to generate a Uri which might include more information about the device.</summary>
    public readonly Uri UsbDeviceInfoUri => CreateUsbDeviceInfoUri();

    /// <summary>
    /// Gets or sets the device class as an enum value instead of a GUID.
    /// Setting a value without a GUID, such as <see cref="DeviceInterfaceClass.Unknown" />, keeps the current GUID.
    /// </summary>
    public DeviceInterfaceClass DeviceClass
    {
        readonly get => DeviceInterfaceClassGuids.GetDeviceClass(_classGuid);
        set
        {
            if (DeviceInterfaceClassGuids.TryGetGuid(value, out var classGuid))
            {
                _classGuid = classGuid;
            }
        }
    }

    /// <summary>Factory for an empty, but initialized, DevBroadcastDeviceInterface.</summary>
    /// <returns>A DevBroadcastDeviceInterface value.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static DevBroadcastDeviceInterface Create() => new DevBroadcastDeviceInterface { _deviceType = DeviceBroadcastDeviceType.DeviceInterface, _size = MarshalledSize };

    /// <summary>Used for testing.</summary>
    /// <param name="deviceName">string</param>
    /// <returns>DevBroadcastDeviceInterface.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static DevBroadcastDeviceInterface Test(string deviceName) => Test(deviceName, DeviceInterfaceClass.Unknown);

    /// <summary>Used for testing.</summary>
    /// <param name="deviceName">string</param>
    /// <param name="deviceClass">DeviceInterfaceClass</param>
    /// <returns>DevBroadcastDeviceInterface.</returns>
    public static DevBroadcastDeviceInterface Test(string deviceName, DeviceInterfaceClass deviceClass)
    {
        _ = DeviceInterfaceClassGuids.TryGetGuid(deviceClass, out var deviceClassGuid);
        return new DevBroadcastDeviceInterface { _size = MarshalledSize, _deviceType = DeviceBroadcastDeviceType.DeviceInterface, _classGuid = deviceClassGuid, _name = deviceName };
    }

    /// <summary>Determines whether two values are equal.</summary>
    /// <param name="left">The first value.</param>
    /// <param name="right">The second value.</param>
    /// <returns><see langword="true" /> when both values are equal.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool operator ==(DevBroadcastDeviceInterface left, DevBroadcastDeviceInterface right) => left.Equals(right);

    /// <summary>Determines whether two values are not equal.</summary>
    /// <param name="left">The first value.</param>
    /// <param name="right">The second value.</param>
    /// <returns><see langword="true" /> when both values are not equal.</returns>
    public static bool operator !=(DevBroadcastDeviceInterface left, DevBroadcastDeviceInterface right) => !left.Equals(right);

    /// <summary>Creates a URI that may provide more information about the device.</summary>
    /// <returns>A new URI based on the current vendor and product identifiers.</returns>
    public readonly Uri CreateUsbDeviceInfoUri() => new($"https://www.the-sz.com/products/usbid/index.php?v=0x{VendorId}&p={ProductId}");

    /// <inheritdoc />
    public override readonly bool Equals(object obj) => obj is DevBroadcastDeviceInterface other && Equals(other);

    /// <inheritdoc />
    public readonly bool Equals(DevBroadcastDeviceInterface other) =>
        _size == other._size
        && _deviceType == other._deviceType
        && _reserved == other._reserved
        && _classGuid == other._classGuid
        && string.Equals(_name, other._name, StringComparison.Ordinal);

    /// <inheritdoc />
    public override readonly int GetHashCode() => typeof(DevBroadcastDeviceInterface).GetHashCode();

    /// <summary>Creates a value from a copied DEV_BROADCAST_DEVICEINTERFACE_W structure.</summary>
    /// <param name="payload">The copied structure.</param>
    /// <returns>The device interface with its complete name.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static DevBroadcastDeviceInterface FromPayload(ReadOnlySpan<byte> payload) => new DevBroadcastDeviceInterface
    {
        _size = DeviceBroadcastPayload.Read<int>(payload, DeviceBroadcastPayload.SizeOffset),
        _deviceType = DeviceBroadcastPayload.Read<DeviceBroadcastDeviceType>(payload, DeviceBroadcastPayload.DeviceTypeOffset),
        _reserved = DeviceBroadcastPayload.Read<int>(payload, DeviceBroadcastPayload.ReservedOffset),
        _classGuid = DeviceBroadcastPayload.Read<Guid>(payload, ClassGuidOffset),
        _name = DeviceBroadcastPayload.ReadText(payload, NameOffset),
    };

    /// <summary>Overrides device-registry value reads for deterministic tests.</summary>
    /// <param name="readRegistryValue">The replacement registry-value reader.</param>
    /// <returns>A lifetime that restores the previous reader.</returns>
    internal static IDisposable OverrideRegistryValueReaderForTesting(Func<string, string, object> readRegistryValue)
    {
        Throw.IfNull(readRegistryValue);
        var previousReadRegistryValue = _readRegistryValue;
        _readRegistryValue = readRegistryValue;
        return new ActionDisposable(() => _readRegistryValue = previousReadRegistryValue);
    }

    /// <summary>Writes the marshalled form of this value.</summary>
    /// <param name="destination">The zeroed memory of <see cref="MarshalledSize" /> bytes that receives the structure.</param>
    internal readonly void WriteTo(Span<byte> destination)
    {
        DeviceBroadcastPayload.Write(destination, DeviceBroadcastPayload.SizeOffset, _size);
        DeviceBroadcastPayload.Write(destination, DeviceBroadcastPayload.DeviceTypeOffset, _deviceType);
        DeviceBroadcastPayload.Write(destination, DeviceBroadcastPayload.ReservedOffset, _reserved);
        DeviceBroadcastPayload.Write(destination, ClassGuidOffset, _classGuid);
        var name = _name.AsSpan();
        name.Slice(0, Math.Min(name.Length, NameCapacity - 1)).CopyTo(MemoryMarshal.Cast<byte, char>(destination.Slice(NameOffset)));
    }

    /// <summary>
    /// Helper method to parse the device name and open the corresponding registry key.
    /// Returns null if the device name format is invalid or the registry key cannot be opened.
    /// </summary>
    /// <param name="name">The device name to parse</param>
    /// <returns>RegistryKey or null. The caller is responsible for disposing the returned RegistryKey.</returns>
    private static RegistryKey TryOpenDeviceRegistryKey(string name)
    {
        if (string.IsNullOrEmpty(name))
        {
            return null;
        }

        var parts = name.Split('#');
        if (parts.Length < MinimumRegistryPathParts)
        {
            return null;
        }

        var startIndex = parts[0].IndexOf("?\\", StringComparison.Ordinal);
        checked
        {
            if (startIndex < 0 || startIndex + DeviceRegistryPrefixLength >= parts[0].Length)
            {
                return null;
            }

            var devType = parts[0].Substring(startIndex + DeviceRegistryPrefixLength);
            var deviceInstanceId = parts[1];
            var deviceUniqueId = parts[2];
            if (string.IsNullOrWhiteSpace(devType) || string.IsNullOrWhiteSpace(deviceInstanceId) || string.IsNullOrWhiteSpace(deviceUniqueId))
            {
                return null;
            }

            var regPath = $"SYSTEM\\CurrentControlSet\\Enum\\{devType}\\{deviceInstanceId}\\{deviceUniqueId}";
            return Registry.LocalMachine.OpenSubKey(regPath);
        }
    }

    /// <summary>Reads a value from the device registry key when it is available.</summary>
    /// <param name="name">The device interface name.</param>
    /// <param name="valueName">The registry value name.</param>
    /// <returns>The registry value, or <see langword="null"/> when it is unavailable.</returns>
    private static object ReadRegistryValue(string name, string valueName)
    {
        using var key = TryOpenDeviceRegistryKey(name);
        return RegistryValueReader.GetValue(key, valueName);
    }

    /// <summary>Gets a friendly device name from the registry when one is available.</summary>
    /// <returns>The friendly device name.</returns>
    private readonly string GetFriendlyDeviceName()
    {
        if (_readRegistryValue(_name, "FriendlyName") is string result)
        {
            return result;
        }

        if (_readRegistryValue(_name, "DeviceDesc") is string result2)
        {
            var semiColonIndex = result2.LastIndexOf(';');
            return (semiColonIndex >= 0) ? result2.Substring(checked(semiColonIndex + 1)) : result2;
        }

        return _name;
    }
}
