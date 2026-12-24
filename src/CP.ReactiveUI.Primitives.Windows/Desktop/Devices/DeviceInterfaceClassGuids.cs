// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Devices;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Devices;
#endif
/// <summary>Maps device interface classes to the GUIDs that Windows uses for them.</summary>
internal static class DeviceInterfaceClassGuids
{
    /// <summary>The known device interface classes and their GUIDs.</summary>
    private static readonly (DeviceInterfaceClass DeviceClass, Guid ClassGuid)[] Entries =
    [
        (DeviceInterfaceClass.Bus1394, new("6BDD1FC1-810F-11d0-BEC7-08002BE2092F")),
        (DeviceInterfaceClass.Iec61883, new("7EBEFBC0-3200-11d2-B4C2-00A0C9697D07")),
        (DeviceInterfaceClass.ApplicationLaunchButton, new("629758EE-986E-4D9E-8E47-DE27F8AB054D")),
        (DeviceInterfaceClass.Battery, new("72631E54-78A4-11D0-BCF7-00AA00B7B32A")),
        (DeviceInterfaceClass.Lid, new("4AFA3D52-74A7-11d0-be5e-00A0C9062857")),
        (DeviceInterfaceClass.Memory, new("3FD0F03D-92E0-45FB-B75C-5ED8FFB01021")),
        (DeviceInterfaceClass.MessageIndicator, new("CD48A365-FA94-4CE2-A232-A1B764E5D8B4")),
        (DeviceInterfaceClass.Processor, new("97FADB10-4E33-40AE-359C-8BEF029DBDD0")),
        (DeviceInterfaceClass.SysButton, new("4AFA3D53-74A7-11d0-be5e-00A0C9062857")),
        (DeviceInterfaceClass.ThermalZone, new("4AFA3D51-74A7-11d0-be5e-00A0C9062857")),
        (DeviceInterfaceClass.BluetoothRadio, new("0850302A-B344-4fda-9BE9-90576B8D46F0")),
        (DeviceInterfaceClass.BluetoothDevice, new("00F40965-E89D-4487-9890-87C3ABB211F4")),
        (DeviceInterfaceClass.BluetoothLeDevice, new("781AEE18-7733-4CE4-ADD0-91F41C67B592")),
        (DeviceInterfaceClass.Brightness, new("FDE5BBA4-B3F9-46FB-BDAA-0728CE3100B4")),
        (DeviceInterfaceClass.DisplayAdapter, new("5B45201D-F2F2-4F3B-85BB-30FF1F953599")),
        (DeviceInterfaceClass.I2C, new("2564AA4F-DDDB-4495-B497-6AD4A84163D7")),
        (DeviceInterfaceClass.StillImage, new("6BDD1FC6-810F-11D0-BEC7-08002BE2092F")),
        (DeviceInterfaceClass.Monitor, new("E6F07B5F-EE97-4a90-B076-33F57BF4EAA7")),
        (DeviceInterfaceClass.OutputProtectionManagement, new("BF4672DE-6B4E-4BE4-A325-68A91EA49C09")),
        (DeviceInterfaceClass.VideoOutputArrival, new("1AD9E4F0-F88D-4360-BAB9-4C2D55E564CD")),
        (DeviceInterfaceClass.DisplayDeviceArrival, new("1CA05180-A699-450A-9A0C-DE4FBE3DDD89")),
        (DeviceInterfaceClass.Hid, new("4D1E55B2-F16F-11CF-88CB-001111000030")),
        (DeviceInterfaceClass.Keyboard, new("884B96C3-56EF-11D1-BC8C-00A0C91405DD")),
        (DeviceInterfaceClass.Mouse, new("378DE44C-56EF-11D1-BC8C-00A0C91405DD")),
        (DeviceInterfaceClass.Modem, new("2C7089AA-2E0E-11D1-B114-00C04FC2AAE4")),
        (DeviceInterfaceClass.Network, new("CAC88484-7515-4C03-82E6-71A87ABAC361")),
        (DeviceInterfaceClass.ComPort, new("86E0D1E0-8089-11D0-9CE4-08003E301F73")),
        (DeviceInterfaceClass.Parallel, new("97F76EF0-F883-11D0-AF1F-0000F800845C")),
        (DeviceInterfaceClass.ParallelClass, new("811FC6A5-F728-11D0-A537-0000F8753ED1")),
        (DeviceInterfaceClass.SerialEnumBusEnumerator, new("4D36E978-E325-11CE-BFC1-08002BE10318")),
        (DeviceInterfaceClass.CdromChanger, new("53F56312-B6BF-11D0-94F2-00A0C91EFB8B")),
        (DeviceInterfaceClass.Cdrom, new("53F56308-B6BF-11D0-94F2-00A0C91EFB8B")),
        (DeviceInterfaceClass.Disk, new("53F56307-B6BF-11D0-94F2-00A0C91EFB8B")),
        (DeviceInterfaceClass.Floppy, new("53F56311-B6BF-11D0-94F2-00A0C91EFB8B")),
        (DeviceInterfaceClass.MediumChanger, new("53F56310-B6BF-11D0-94F2-00A0C91EFB8B")),
        (DeviceInterfaceClass.Partition, new("53F5630A-B6BF-11D0-94F2-00A0C91EFB8B")),
        (DeviceInterfaceClass.StoragePort, new("2ACCFE60-C130-11D2-B082-00A0C91EFB8B")),
        (DeviceInterfaceClass.Tape, new("53F5630B-B6BF-11D0-94F2-00A0C91EFB8B")),
        (DeviceInterfaceClass.Volume, new("53F5630D-B6BF-11D0-94F2-00A0C91EFB8B")),
        (DeviceInterfaceClass.WriteOnceDisk, new("53F5630C-B6BF-11D0-94F2-00A0C91EFB8B")),
        (DeviceInterfaceClass.UsbDevice, new("A5DCBF10-6530-11D2-901F-00C04FB951ED")),
        (DeviceInterfaceClass.UsbHostController, new("3ABF6F2D-71C4-462A-8A92-1E6861E6AF27")),
        (DeviceInterfaceClass.UsbHub, new("F18A0E88-C30C-11D0-8815-00A0C906BED8")),
        (DeviceInterfaceClass.SmartCard, new("084F9363-E31A-4BDE-9CA5-6FA0D86E009F")),
        (DeviceInterfaceClass.SmartCardReader, new("50dd5230-ba8a-11d1-bf5d-0000f805f530")),
        (DeviceInterfaceClass.SmartCardFilter, new("D86354CC-A2AC-4223-95B9-2E48CE154434")),
        (DeviceInterfaceClass.WindowsPortableDevices, new("6AC27878-A6FA-4155-BA85-F98F491D4F33")),
        (DeviceInterfaceClass.PrivateWindowsPortableDevices, new("BA0C718F-4DED-49B7-BDD3-FABE28661211")),
        (DeviceInterfaceClass.VirtualAudioVideoControl, new("616EF4D0-23CE-446D-A568-C31EB01913D0")),
        (DeviceInterfaceClass.SideShow, new("152E5811-FEB9-4B00-90F4-D32947AE1681")),
    ];

    /// <summary>Gets the GUID of a device interface class.</summary>
    /// <param name="deviceClass">The device interface class.</param>
    /// <param name="classGuid">The GUID, or an empty GUID when the class is unknown.</param>
    /// <returns><see langword="true"/> when the class has a GUID.</returns>
    internal static bool TryGetGuid(DeviceInterfaceClass deviceClass, out Guid classGuid)
    {
        foreach (var entry in Entries)
        {
            if (entry.DeviceClass != deviceClass)
            {
                continue;
            }

            classGuid = entry.ClassGuid;
            return true;
        }

        classGuid = Guid.Empty;
        return false;
    }

    /// <summary>Gets the device interface class of a GUID.</summary>
    /// <param name="classGuid">The GUID to find.</param>
    /// <returns>The device interface class, or <see cref="DeviceInterfaceClass.Unknown"/> when the GUID is not known.</returns>
    internal static DeviceInterfaceClass GetDeviceClass(Guid classGuid)
    {
        foreach (var entry in Entries)
        {
            if (entry.ClassGuid == classGuid)
            {
                return entry.DeviceClass;
            }
        }

        return DeviceInterfaceClass.Unknown;
    }
}
