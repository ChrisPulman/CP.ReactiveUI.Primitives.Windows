// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using Microsoft.Win32;

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Input;
#endif
/// <summary>Functionality to use the RawInput API.</summary>
public static class RawInputApi
{
    /// <summary>The number of bytes in a UTF-16 code unit.</summary>
    private const int UnicodeCharacterSize = 2;

    /// <summary>The number of characters before the useful device path segments.</summary>
    private const int DeviceNamePrefixLength = 4;

    /// <summary>The native result of a failed GetRawInputData call.</summary>
    private const int GetRawInputDataFailure = -1;

    /// <summary>The size, in bytes, of the largest input record that is read without a heap buffer.</summary>
    private const int StackBufferSize = 256;

    /// <summary>The shared error message for GetRawInputDeviceInfo failures.</summary>
    private const string GetRawInputDeviceInfoFailureMessage = "GetRawInputDeviceInfo failed.";

    /// <summary>The shared error message for GetRawInputDeviceList failures.</summary>
    private const string GetRawInputDeviceListFailureMessage = "GetRawInputDeviceList failed.";

    /// <summary>The offset of the reports in the native RAWHID structure.</summary>
    private const int HidDataOffset = 8;

    /// <summary>The raw-input native API used by this process.</summary>
    private static IRawInputNativeApi _nativeApi = new WindowsRawInputNativeApi();

    /// <summary>Creates a raw input device with the default input sink flag.</summary>
    /// <param name="windowHandle">The window handle which handles the messages.</param>
    /// <param name="device">The raw input device.</param>
    /// <returns>The raw input device registration data.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static RawInputDevice CreateRawInputDevice(IntPtr windowHandle, RawInputDevices device) => CreateRawInputDevice(windowHandle, device, RawInputDeviceFlags.InputSink);

    /// <summary>Creates a generic raw input device with the default input sink flag.</summary>
    /// <param name="windowHandle">The window handle which handles the messages.</param>
    /// <param name="usage">The generic raw input usage.</param>
    /// <returns>The raw input device registration data.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static RawInputDevice CreateRawInputDevice(IntPtr windowHandle, HidUsagesGeneric usage) => CreateRawInputDevice(windowHandle, usage, RawInputDeviceFlags.InputSink);

    /// <summary>Creates a consumer raw input device with the default input sink flag.</summary>
    /// <param name="windowHandle">The window handle which handles the messages.</param>
    /// <param name="usage">The consumer raw input usage.</param>
    /// <returns>The raw input device registration data.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static RawInputDevice CreateRawInputDevice(IntPtr windowHandle, HidUsagesConsumer usage) => CreateRawInputDevice(windowHandle, usage, RawInputDeviceFlags.InputSink);

    /// <summary>Create RawInputDevice.</summary>
    /// <param name="windowHandle">IntPtr with the window handle which handles the messages.</param>
    /// <param name="device">RawInputDevices.</param>
    /// <param name="flags">RawInputDeviceFlags.</param>
    /// <returns>RawInputDevice filled.</returns>
    /// <exception cref="NotSupportedException">The raw input device type is not supported.</exception>
    public static RawInputDevice CreateRawInputDevice(IntPtr windowHandle, RawInputDevices device, RawInputDeviceFlags flags) => device switch
    {
        RawInputDevices.Pointer => CreateRawInputDevice(windowHandle, HidUsagesGeneric.Pointer, flags),
        RawInputDevices.Mouse => CreateRawInputDevice(windowHandle, HidUsagesGeneric.Mouse, flags),
        RawInputDevices.Joystick => CreateRawInputDevice(windowHandle, HidUsagesGeneric.Joystick, flags),
        RawInputDevices.GamePad => CreateRawInputDevice(windowHandle, HidUsagesGeneric.Gamepad, flags),
        RawInputDevices.Keyboard => CreateRawInputDevice(windowHandle, HidUsagesGeneric.Keyboard, flags),
        RawInputDevices.Keypad => CreateRawInputDevice(windowHandle, HidUsagesGeneric.Keypad, flags),
        RawInputDevices.SystemControl => CreateRawInputDevice(windowHandle, HidUsagesGeneric.SystemControl, flags),
        RawInputDevices.ConsumerAudioControl => CreateRawInputDevice(windowHandle, HidUsagesConsumer.ConsumerControl, flags),
        _ => throw new NotSupportedException($"Unknown RawInputDevices: {device}"),
    };

    /// <summary>Create RawInputDevice, to use with RegisterRawInput.</summary>
    /// <param name="windowHandle">IntPtr with the window handle which handles the messages.</param>
    /// <param name="usage">Generic Usage for the raw input device.</param>
    /// <param name="flags">RawInputDeviceFlags.</param>
    /// <returns>RawInputDevice filled.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static RawInputDevice CreateRawInputDevice(IntPtr windowHandle, HidUsagesGeneric usage, RawInputDeviceFlags flags) => new RawInputDevice
    {
        TargetHwnd = windowHandle,
        Flags = flags,
        UsagePage = HidUsagePages.Generic,
        Usage = checked((ushort)usage),
    };

    /// <summary>Create RawInputDevice, to use with RegisterRawInput.</summary>
    /// <param name="windowHandle">IntPtr with the window handle which handles the messages.</param>
    /// <param name="usage">Consumer Usage for the raw input device.</param>
    /// <param name="flags">RawInputDeviceFlags.</param>
    /// <returns>RawInputDevice filled.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static RawInputDevice CreateRawInputDevice(IntPtr windowHandle, HidUsagesConsumer usage, RawInputDeviceFlags flags) => new RawInputDevice
    {
        TargetHwnd = windowHandle,
        Flags = flags,
        UsagePage = HidUsagePages.Consumer,
        Usage = checked((ushort)usage),
    };

    /// <summary>Register the specified window to receive raw input, coming from the specified device.</summary>
    /// <param name="windowHandle">IntPtr for the window to receive the events.</param>
    /// <param name="flags">RawInputDeviceFlags.</param>
    /// <param name="devices">one or more RawInputDevices.</param>
    /// <exception cref="ArgumentNullException"><paramref name="devices"/> is <see langword="null"/>.</exception>
    public static void RegisterRawInput(IntPtr windowHandle, RawInputDeviceFlags flags, params RawInputDevices[] devices)
    {
        Throw.IfNull(devices, nameof(devices));
        var rawInputDevices = new RawInputDevice[devices.Length];
        for (var index = 0; index < devices.Length; index = checked(index + 1))
        {
            var targetWindowHandle = (((flags & RawInputDeviceFlags.Remove) == RawInputDeviceFlags.Remove) ? IntPtr.Zero : windowHandle);
            rawInputDevices[index] = CreateRawInputDevice(targetWindowHandle, devices[index], flags);
        }

        RegisterRawInput(rawInputDevices);
    }

    /// <summary>
    /// Register to handle RawInput events. To receive WM_INPUT messages, an application must first register the raw input
    /// devices using RegisterRawInputDevices. WM_INPUT_DEVICE_CHANGE messages require the RIDEV_DEVNOTIFY flag for each
    /// registered device class. If RIDEV_REMOVE is set and the target window member is not NULL, parameter validation fails.
    /// </summary>
    /// <param name="rawInputDevices">RawInputDevice(s) specifying what to register.</param>
    /// <exception cref="ArgumentNullException"><paramref name="rawInputDevices"/> is <see langword="null"/>.</exception>
    /// <exception cref="Win32Exception">The registration failed.</exception>
    public static void RegisterRawInput(params RawInputDevice[] rawInputDevices)
    {
        Throw.IfNull(rawInputDevices, nameof(rawInputDevices));
        if (!_nativeApi.RegisterRawInputDevices(rawInputDevices, rawInputDevices.Length, Marshal.SizeOf<RawInputDevice>()))
        {
            throw new Win32Exception();
        }
    }

    /// <summary>
    /// Retrieve RawInputDeviceInformation on the by the handle specified RawInput device
    /// This is used when calling GetAllDevices, but can also be called when getting a WM_INPUT_DEVICE_CHANGE message.
    /// </summary>
    /// <param name="handle">IntPtr handle to the raw input device.</param>
    /// <returns>RawInputDeviceInformation.</returns>
    /// <exception cref="Win32Exception">The device information cannot be read, for example because the device was removed.</exception>
    public static RawInputDeviceInformation GetDeviceInformation(IntPtr handle)
    {
        var result = new RawInputDeviceInformation { Handle = handle };
        var pcbSize = 0U;
        if (_nativeApi.GetRawInputDeviceInfo(handle, RawInputDeviceInfoCommands.DeviceName, IntPtr.Zero, ref pcbSize) == uint.MaxValue)
        {
            throw new Win32Exception(GetRawInputDeviceInfoFailureMessage);
        }

        checked
        {
            if (pcbSize != 0)
            {
                var deviceNamePtr = Marshal.AllocHGlobal((int)pcbSize * UnicodeCharacterSize);
                try
                {
                    if (_nativeApi.GetRawInputDeviceInfo(handle, RawInputDeviceInfoCommands.DeviceName, deviceNamePtr, ref pcbSize) == uint.MaxValue)
                    {
                        throw new Win32Exception(GetRawInputDeviceInfoFailureMessage);
                    }

                    result.DeviceName = Marshal.PtrToStringUni(deviceNamePtr);
                    result.DisplayName = GetDisplayName(result.DeviceName);
                }
                finally
                {
                    Marshal.FreeHGlobal(deviceNamePtr);
                }
            }
        }

        result.DeviceInfo = GetDeviceInfo(handle);
        return result;
    }

    /// <summary>
    /// A convenient function for getting all raw input devices.
    /// This method will get all devices, including virtual devices-
    /// For remote desktop and any other device driver that's registered as such a device.
    /// Devices that are removed while they are being read are left out.
    /// </summary>
    /// <returns>The currently registered raw input devices.</returns>
    /// <exception cref="Win32Exception">The list of devices cannot be read.</exception>
    public static IEnumerable<RawInputDeviceInformation> GetAllDevices()
    {
        foreach (var device in GetDeviceList())
        {
            if (TryGetDeviceInformation(device.Handle, out var deviceInformation))
            {
                yield return deviceInformation;
            }
        }
    }

    /// <summary>
    /// GetRawInputData function
    /// Retrieves the raw input from the specified device.
    /// Input that is larger than <see cref="RawInput" /> cannot be retrieved with this method.
    /// See <a href="https://msdn.microsoft.com/en-us/library/windows/desktop/ms645596.aspx">GetRawInputData function</a>
    /// </summary>
    /// <param name="rawInputHandle">IntPtr to a RawInput struct.</param>
    /// <param name="command">RawInputDataCommands.</param>
    /// <param name="data">The retrieved raw input data.</param>
    /// <param name="dataSize">The size of the data, which is limited to the size of <see cref="RawInput" />.</param>
    /// <param name="headerSize">The header size.</param>
    /// <returns>The number of bytes copied, or -1 when the call fails.</returns>
    public static unsafe int GetRawInputData(IntPtr rawInputHandle, RawInputDataCommands command, out RawInput data, ref int dataSize, int headerSize)
    {
        var rawInput = default(RawInput);
        dataSize = Math.Min(dataSize, sizeof(RawInput));
        var result = _nativeApi.GetRawInputData(rawInputHandle, command, (IntPtr)(&rawInput), ref dataSize, headerSize);
        data = rawInput;
        return result;
    }

    /// <summary>Reads the input record of a WM_INPUT message, including all HID reports.</summary>
    /// <param name="rawInputHandle">The raw input handle of the message.</param>
    /// <param name="hidData">The bytes of all HID reports, which is empty for a mouse or keyboard.</param>
    /// <returns>The input record.</returns>
    /// <exception cref="Win32Exception">The record cannot be read.</exception>
    internal static unsafe RawInput ReadRawInput(IntPtr rawInputHandle, out byte[] hidData)
    {
        var size = 0;
        ReadRawInput(rawInputHandle, IntPtr.Zero, ref size);
        size = Math.Max(size, sizeof(RawInput));
        var buffer = size <= StackBufferSize ? stackalloc byte[StackBufferSize] : new byte[size];
        buffer.Clear();
        fixed (byte* data = buffer)
        {
            size = buffer.Length;
            ReadRawInput(rawInputHandle, (IntPtr)data, ref size);
            var rawInput = Unsafe.ReadUnaligned<RawInput>(data);
            hidData = rawInput.Header.Type == RawInputDeviceTypes.HID ? ReadHidData(buffer, rawInput.Device.HID) : [];
            return rawInput;
        }
    }

    /// <summary>Tries to read the information of a device that can be removed at any time.</summary>
    /// <param name="handle">The raw input device handle.</param>
    /// <param name="deviceInformation">The device information, which holds only the handle when it cannot be read.</param>
    /// <returns><see langword="true" /> when the information is read.</returns>
    internal static bool TryGetDeviceInformation(IntPtr handle, out RawInputDeviceInformation deviceInformation)
    {
        try
        {
            deviceInformation = GetDeviceInformation(handle);
            return true;
        }
        catch (Win32Exception)
        {
            deviceInformation = new RawInputDeviceInformation { Handle = handle };
            return false;
        }
    }

    /// <summary>Tries to read the native information of a device that can be removed at any time.</summary>
    /// <param name="handle">The raw input device handle.</param>
    /// <param name="deviceInfo">The native device information.</param>
    /// <returns><see langword="true" /> when the information is read.</returns>
    internal static bool TryGetDeviceInfo(IntPtr handle, out RawInputDeviceInfo deviceInfo)
    {
        try
        {
            deviceInfo = GetDeviceInfo(handle);
            return true;
        }
        catch (Win32Exception)
        {
            deviceInfo = default;
            return false;
        }
    }

    /// <summary>Overrides the native raw-input API for deterministic tests.</summary>
    /// <param name="api">The replacement raw-input API.</param>
    /// <returns>The previous raw-input API.</returns>
    internal static IRawInputNativeApi SetNativeApiForTesting(IRawInputNativeApi api)
    {
        Throw.IfNull(api);
        var nativeApi = _nativeApi;
        _nativeApi = api;
        return nativeApi;
    }

    /// <summary>Gets a display name for a raw input device path.</summary>
    /// <param name="deviceName">The raw input device path.</param>
    /// <returns>The display name, or <see langword="null" /> when one cannot be found.</returns>
    internal static string GetDisplayName(string deviceName)
    {
        if (string.IsNullOrEmpty(deviceName) || deviceName.Length <= 4)
        {
            return null;
        }

        var split = deviceName.Substring(DeviceNamePrefixLength).Split('#');
        if (split.Length <= 2)
        {
            return deviceName;
        }

        using var registryKey = Registry.LocalMachine.OpenSubKey($"System\\CurrentControlSet\\Enum\\{split[0]}\\{split[1]}\\{split[2]}");
        var deviceDescription = (string)registryKey?.GetValue("DeviceDesc");
        var startOfDisplayName = deviceDescription?.LastIndexOf(";", StringComparison.Ordinal);
        return (startOfDisplayName >= 0) ? deviceDescription.Substring(checked(startOfDisplayName.Value + 1)) : null;
    }

    /// <summary>Reads the native information of a device.</summary>
    /// <param name="handle">The raw input device handle.</param>
    /// <returns>The native device information.</returns>
    /// <exception cref="Win32Exception">The information cannot be read.</exception>
    private static RawInputDeviceInfo GetDeviceInfo(IntPtr handle)
    {
        var size = 0U;
        if (_nativeApi.GetRawInputDeviceInfo(handle, RawInputDeviceInfoCommands.DeviceInfo, IntPtr.Zero, ref size) == uint.MaxValue)
        {
            throw new Win32Exception(GetRawInputDeviceInfoFailureMessage);
        }

        var nativeSize = checked((int)size);
        var deviceInfo = Marshal.AllocHGlobal(nativeSize);
        try
        {
            Marshal.WriteInt32(deviceInfo, nativeSize);
            return _nativeApi.GetRawInputDeviceInfo(handle, RawInputDeviceInfoCommands.DeviceInfo, deviceInfo, ref size) != uint.MaxValue
                ? Marshal.PtrToStructure<RawInputDeviceInfo>(deviceInfo)
                : throw new Win32Exception(GetRawInputDeviceInfoFailureMessage);
        }
        finally
        {
            Marshal.FreeHGlobal(deviceInfo);
        }
    }

    /// <summary>Reads the native list of devices, and reads it again when devices are added in the meantime.</summary>
    /// <returns>The native list of devices.</returns>
    /// <exception cref="Win32Exception">The list cannot be read.</exception>
    private static RawInputDeviceList[] GetDeviceList()
    {
        var deviceCount = 0U;
        var itemSize = checked((uint)Marshal.SizeOf<RawInputDeviceList>());
        if (_nativeApi.GetRawInputDeviceList(null, ref deviceCount, itemSize) == uint.MaxValue)
        {
            throw new Win32Exception(GetRawInputDeviceListFailureMessage);
        }

        while (deviceCount != 0)
        {
            var devices = new RawInputDeviceList[deviceCount];
            var copied = _nativeApi.GetRawInputDeviceList(devices, ref deviceCount, itemSize);
            if (copied != uint.MaxValue)
            {
                Array.Resize(ref devices, checked((int)copied));
                return devices;
            }

            if (deviceCount <= devices.Length)
            {
                throw new Win32Exception(GetRawInputDeviceListFailureMessage);
            }
        }

        return [];
    }

    /// <summary>Reads an input record, or its size when no destination is supplied.</summary>
    /// <param name="rawInputHandle">The raw input handle of the message.</param>
    /// <param name="data">The destination, or zero to read the size.</param>
    /// <param name="size">The size of the destination.</param>
    /// <exception cref="Win32Exception">The native call fails.</exception>
    private static void ReadRawInput(IntPtr rawInputHandle, IntPtr data, ref int size)
    {
        if (_nativeApi.GetRawInputData(rawInputHandle, RawInputDataCommands.Input, data, ref size, Marshal.SizeOf<RawInputHeader>()) == GetRawInputDataFailure)
        {
            throw new Win32Exception(Marshal.GetLastWin32Error());
        }
    }

    /// <summary>Copies the bytes of all HID reports from an input record.</summary>
    /// <param name="record">The native input record.</param>
    /// <param name="hid">The description of the reports.</param>
    /// <returns>The bytes of all reports.</returns>
    private static byte[] ReadHidData(ReadOnlySpan<byte> record, RawHID hid)
    {
        var reports = record.Slice(checked(Marshal.SizeOf<RawInputHeader>() + HidDataOffset));
        return reports.Slice(0, (int)Math.Min((ulong)hid.ReportSize * hid.ReportCount, (ulong)reports.Length)).ToArray();
    }
}
