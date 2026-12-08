// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Input;
#endif
/// <summary>Windows-backed raw-input native API.</summary>
internal sealed class WindowsRawInputNativeApi : IRawInputNativeApi
{
    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public uint GetRawInputDeviceList(RawInputDeviceList[] rawInputDeviceList, ref uint numDevices, uint size) =>
        RawInputNativeMethods.GetRawInputDeviceList(rawInputDeviceList, ref numDevices, size);

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public uint GetRawInputDeviceInfo(
        IntPtr deviceHandle,
        RawInputDeviceInfoCommands command,
        IntPtr deviceName,
        ref uint dataSize) =>
        RawInputNativeMethods.GetRawInputDeviceInfo(deviceHandle, command, deviceName, ref dataSize);

    /// <inheritdoc />
    public bool RegisterRawInputDevices(RawInputDevice[] rawInputDevices, int numberOfDevices, int size)
    {
        _ = size;
        var nativeDevices = new NativeRawInputDevice[numberOfDevices];
        for (var index = 0; index < nativeDevices.Length; index++)
        {
            nativeDevices[index] = new(rawInputDevices[index]);
        }

        return RawInputNativeMethods.RegisterRawInputDevices(nativeDevices, numberOfDevices, Marshal.SizeOf<NativeRawInputDevice>());
    }

    /// <inheritdoc />
    public unsafe int GetRawInputData(IntPtr rawInputHandle, RawInputDataCommands command, ref RawInput data, ref int size, int headerSize)
    {
        fixed (RawInput* dataPointer = &data)
        {
            fixed (int* sizePointer = &size)
            {
                return RawInputNativeMethods.GetRawInputData(rawInputHandle, command, dataPointer, sizePointer, headerSize);
            }
        }
    }
}
