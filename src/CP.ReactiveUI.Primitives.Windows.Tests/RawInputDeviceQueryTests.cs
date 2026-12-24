// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies how the raw input devices of the system are enumerated and described.</summary>
[NotInParallel]
public sealed class RawInputDeviceQueryTests
{
    /// <summary>The handle of the first device.</summary>
    private const long FirstHandle = 1;

    /// <summary>The handle of the second device.</summary>
    private const long SecondHandle = 2;

    /// <summary>The handle of the third device.</summary>
    private const long ThirdHandle = 3;

    /// <summary>A true native value whose first byte is zero.</summary>
    private const int TrueWithZeroLowByte = 0x100;

    /// <summary>Checks that the native call receives the structure size and that the wheel flag is read as a native Boolean.</summary>
    /// <param name="nativeValue">The native horizontal wheel flag.</param>
    /// <param name="expected">The expected managed value.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(0, false)]
    [Arguments(One, true)]
    [Arguments(TrueWithZeroLowByte, true)]
    public async Task GetDeviceInformation_ReadsTheNativeStructureAsync(int nativeValue, bool expected)
    {
        using var host = new RawInputTestHost();
        host.AddDevice(CreateMouse(FirstHandle) with { HorizontalWheel = nativeValue });

        var information = RawInputApi.GetDeviceInformation(new(FirstHandle));

        await Assert.That(information.DeviceInfo.Type).IsEqualTo(RawInputDeviceTypes.Mouse);
        await Assert.That(information.DeviceInfo.Mouse.HasHorizontalWheel).IsEqualTo(expected);
    }

    /// <summary>Checks that a device added between the two native calls is part of the result.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task GetAllDevices_RetriesWhenTheListGrowsAsync()
    {
        using var host = new RawInputTestHost();
        host.AddDevice(CreateMouse(FirstHandle));
        host.BeforeDeviceList = () => host.AddDevice(CreateMouse(SecondHandle));

        var handles = GetHandles();

        await Assert.That(handles).IsEquivalentTo([FirstHandle, SecondHandle]);
    }

    /// <summary>Checks that a list that shrinks between the two native calls has no empty devices.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task GetAllDevices_UsesTheReturnedCountAsync()
    {
        using var host = new RawInputTestHost();
        host.AddDevice(CreateMouse(FirstHandle));
        host.AddDevice(CreateMouse(SecondHandle));
        host.BeforeDeviceList = () => host.RemoveDevice(FirstHandle);

        var handles = GetHandles();

        await Assert.That(handles).IsEquivalentTo([SecondHandle]);
    }

    /// <summary>Checks that a device that is removed during the enumeration is left out.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task GetAllDevices_SkipsRemovedDevicesAsync()
    {
        using var host = new RawInputTestHost();
        host.AddDevice(CreateMouse(FirstHandle));
        host.AddDevice(CreateMouse(SecondHandle));
        host.AddDevice(CreateMouse(ThirdHandle));
        List<long> handles = [];

        foreach (var device in RawInputApi.GetAllDevices())
        {
            handles.Add(device.ToIntPtr().ToInt64());
            host.RemoveDevice(SecondHandle);
        }

        await Assert.That(handles).IsEquivalentTo([FirstHandle, ThirdHandle]);
    }

    /// <summary>Checks the results for a system without devices and for failed native calls.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task GetAllDevices_ReportsNativeFailuresAsync()
    {
        using var host = new RawInputTestHost();
        await Assert.That(GetHandles().Count).IsEqualTo(0);

        host.FailDeviceCount = true;
        await Assert.That(GetHandles).Throws<Win32Exception>();

        host.FailDeviceCount = false;
        host.FailDeviceList = true;
        host.AddDevice(CreateMouse(FirstHandle));
        await Assert.That(GetHandles).Throws<Win32Exception>();
    }

    /// <summary>Checks that registrations without devices are rejected before the native call.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task RegisterRawInput_RejectsNullAsync()
    {
        using var host = new RawInputTestHost();

        await Assert.That(static () => RawInputApi.RegisterRawInput(null)).Throws<ArgumentNullException>();
        await Assert.That(static () => RawInputApi.RegisterRawInput(IntPtr.Zero, RawInputDeviceFlags.None, null)).Throws<ArgumentNullException>();
        await Assert.That(host.RegistrationCalls).IsEqualTo(0);
    }

    /// <summary>Creates a mouse device.</summary>
    /// <param name="handle">The device handle.</param>
    /// <returns>The mouse device.</returns>
    private static RawInputTestHost.TestDevice CreateMouse(long handle) => new(handle, RawInputDeviceTypes.Mouse, HidUsagePages.Generic, 0);

    /// <summary>Gets the handles of all devices.</summary>
    /// <returns>The device handles.</returns>
    private static List<long> GetHandles()
    {
        List<long> handles = [];
        foreach (var device in RawInputApi.GetAllDevices())
        {
            handles.Add(device.ToIntPtr().ToInt64());
        }

        return handles;
    }
}
