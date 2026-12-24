// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
#if REACTIVE_TEST_SHIM
using CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring;
#else
using CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring;
#endif

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies the hardware inventory reads the documented property of each provider class.</summary>
public sealed class HardwareSnapshotTests
{
    /// <summary>A fixture company.</summary>
    private const string Company = "Contoso";

    /// <summary>A fixture product name.</summary>
    private const string Product = "Model 7";

    /// <summary>A fixture serial number.</summary>
    private const string Serial = "SN-42";

    /// <summary>A fixture version.</summary>
    private const string FixtureVersion = "10.0.26100";

    /// <summary>A fixture device identifier.</summary>
    private const string Device = @"DEVICE\1";

    /// <summary>The first fixture number.</summary>
    private const uint First = 8U;

    /// <summary>The second fixture number.</summary>
    private const uint Second = 9U;

    /// <summary>The third fixture number, in the width that providers use for codes.</summary>
    private const ushort Code = 17;

    /// <summary>A fixture size in bytes that does not fit in 32 bits.</summary>
    private const ulong Size = 68_719_476_736UL;

    /// <summary>A fixture CIM datetime with an offset of one hour.</summary>
    private const string CimDate = "20260131120000.000000+060";

    /// <summary>The provider class for firmware.</summary>
    private const string BiosClass = "Win32_BIOS";

    /// <summary>The provider class for Plug and Play devices.</summary>
    private const string DeviceClass = "Win32_PnPEntity";

    /// <summary>The provider property that identifies a device.</summary>
    private const string DeviceIdProperty = "DeviceID";

    /// <summary>The provider property that holds a company.</summary>
    private const string CompanyProperty = nameof(HardwareMachine.Manufacturer);

    /// <summary>The provider property that holds a serial number.</summary>
    private const string SerialProperty = nameof(HardwareBios.SerialNumber);

    /// <summary>The provider property that holds a name.</summary>
    private const string NameProperty = nameof(HardwareMachine.Name);

    /// <summary>The time of the fixture CIM datetime.</summary>
    private static readonly DateTimeOffset Date = new(2026, 1, 31, 11, 0, 0, TimeSpan.Zero);

    /// <summary>Verifies the operating system and computer rows.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task Inventory_SystemRows_AreProjectedAsync()
    {
        const string directory = @"C:\WINDOWS\system32";
        var snapshot = CreateSnapshot(
            ("Win32_OperatingSystem", FakeWmiConnection.CreateRow(
                ("Caption", Product),
                ("Version", FixtureVersion),
                ("BuildNumber", Serial),
                ("OSArchitecture", Company),
                ("LastBootUpTime", CimDate),
                ("InstallDate", null),
                ("SystemDirectory", directory))),
            ("Win32_ComputerSystem", FakeWmiConnection.CreateRow(
                (NameProperty, Device),
                (CompanyProperty, Company),
                ("Model", Product),
                ("SystemType", directory),
                ("HypervisorPresent", true),
                ("NumberOfProcessors", First),
                ("NumberOfLogicalProcessors", Second),
                ("TotalPhysicalMemory", Size))));
        var system = snapshot.OperatingSystems[0];
        var machine = snapshot.Machines[0];

        await Assert.That(snapshot.Timestamp.Offset).IsEqualTo(TimeSpan.Zero);
        await Assert.That((system.Name, system.Version, system.BuildNumber, system.Architecture)).IsEqualTo((Product, FixtureVersion, Serial, Company));
        await Assert.That((system.LastBootTime, system.InstallTime, system.SystemDirectory)).IsEqualTo((Date, null, directory));
        await Assert.That((machine.Name, machine.Manufacturer, machine.Model, machine.SystemType)).IsEqualTo((Device, Company, Product, directory));
        await Assert.That((machine.HypervisorPresent, machine.ProcessorSocketCount)).IsEqualTo((true, First));
        await Assert.That((machine.LogicalProcessorCount, machine.TotalPhysicalBytes)).IsEqualTo((Second, Size));
    }

    /// <summary>Verifies the processor row.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task Inventory_ProcessorRow_IsProjectedAsync()
    {
        var snapshot = CreateSnapshot(("Win32_Processor", FakeWmiConnection.CreateRow(
            (DeviceIdProperty, Device),
            (NameProperty, Product),
            (CompanyProperty, Company),
            ("ProcessorId", Serial),
            ("SocketDesignation", FixtureVersion),
            ("NumberOfCores", First),
            ("NumberOfEnabledCore", Second),
            ("NumberOfLogicalProcessors", (uint)Code),
            ("MaxClockSpeed", First),
            ("CurrentClockSpeed", Second),
            ("Architecture", Code),
            ("L2CacheSize", First),
            ("L3CacheSize", Second),
            ("VirtualizationFirmwareEnabled", true),
            ("VMMonitorModeExtensions", false),
            ("SecondLevelAddressTranslationExtensions", null))));
        var processor = snapshot.Processors[0];

        await Assert.That((processor.DeviceId, processor.Name, processor.Manufacturer)).IsEqualTo((Device, Product, Company));
        await Assert.That((processor.ProcessorId, processor.Socket, processor.Architecture)).IsEqualTo((Serial, FixtureVersion, Code));
        await Assert.That((processor.CoreCount, processor.EnabledCoreCount, processor.LogicalProcessorCount)).IsEqualTo((First, Second, Code));
        await Assert.That((processor.MaximumClockMegahertz, processor.CurrentClockMegahertz)).IsEqualTo((First, Second));
        await Assert.That((processor.L2CacheKilobytes, processor.L3CacheKilobytes)).IsEqualTo((First, Second));
        await Assert.That((processor.VirtualizationFirmwareEnabled, processor.VmMonitorModeExtensions, processor.SecondLevelAddressTranslation))
            .IsEqualTo((true, false, null));
    }

    /// <summary>Verifies the firmware and board rows.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task Inventory_BoardRows_AreProjectedAsync()
    {
        var snapshot = CreateSnapshot(
            (BiosClass, FakeWmiConnection.CreateRow(
                (CompanyProperty, Company),
                (NameProperty, Product),
                ("SMBIOSBIOSVersion", FixtureVersion),
                (SerialProperty, Serial),
                ("ReleaseDate", CimDate))),
            ("Win32_BaseBoard", FakeWmiConnection.CreateRow(
                (CompanyProperty, Company),
                (nameof(Product), Product),
                ("Version", FixtureVersion),
                (SerialProperty, Serial))));
        var bios = snapshot.Bios[0];
        var board = snapshot.Baseboards[0];

        await Assert.That((bios.Manufacturer, bios.Name, bios.Version)).IsEqualTo((Company, Product, FixtureVersion));
        await Assert.That((bios.SerialNumber, bios.ReleaseTime)).IsEqualTo((Serial, Date));
        await Assert.That((board.Manufacturer, board.Product, board.Version, board.SerialNumber)).IsEqualTo((Company, Product, FixtureVersion, Serial));
    }

    /// <summary>Verifies the memory rows.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task Inventory_MemoryRows_AreProjectedAsync()
    {
        var snapshot = CreateSnapshot(
            ("Win32_PhysicalMemoryArray", FakeWmiConnection.CreateRow(("Tag", Device), ("MemoryDevices", Code), ("MaxCapacityEx", Size))),
            ("Win32_PhysicalMemory", FakeWmiConnection.CreateRow(
                ("DeviceLocator", Device),
                ("BankLabel", FixtureVersion),
                ("Capacity", Size),
                ("Speed", First),
                ("ConfiguredClockSpeed", Second),
                (CompanyProperty, Company),
                ("PartNumber", Product),
                (SerialProperty, Serial),
                ("FormFactor", Code),
                ("SMBIOSMemoryType", First))));
        var array = snapshot.MemoryArrays[0];
        var module = snapshot.MemoryModules[0];

        await Assert.That((array.Tag, array.SlotCount, array.MaximumCapacityKilobytes)).IsEqualTo((Device, Code, Size));
        await Assert.That((module.DeviceLocator, module.BankLabel, module.CapacityBytes)).IsEqualTo((Device, FixtureVersion, Size));
        await Assert.That((module.SpeedMegahertz, module.ConfiguredSpeedMegahertz)).IsEqualTo((First, Second));
        await Assert.That((module.Manufacturer, module.PartNumber, module.SerialNumber)).IsEqualTo((Company, Product, Serial));
        await Assert.That((module.FormFactorCode, module.MemoryTypeCode)).IsEqualTo((Code, First));
    }

    /// <summary>Verifies the logical and physical disk rows.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task Inventory_DiskRows_AreProjectedAsync()
    {
        const string interfaceType = "SCSI";
        const string mediaType = "Fixed hard disk media";
        const string status = "OK";
        var snapshot = CreateSnapshot(
            ("Win32_DiskDrive", FakeWmiConnection.CreateRow(
                (DeviceIdProperty, Device),
                ("Index", First),
                ("Model", Product),
                (CompanyProperty, Company),
                (SerialProperty, Serial),
                ("FirmwareRevision", FixtureVersion),
                ("PNPDeviceID", CimDate),
                ("InterfaceType", interfaceType),
                ("MediaType", mediaType),
                (nameof(Size), Size),
                ("BytesPerSector", Second),
                ("Status", status))),
            ("MSFT_PhysicalDisk", FakeWmiConnection.CreateRow(
                ("DeviceId", Device),
                ("FriendlyName", Product),
                (SerialProperty, Serial),
                ("UniqueId", FixtureVersion),
                (nameof(Size), Size),
                ("BusType", Code),
                ("MediaType", (ushort)First),
                ("HealthStatus", (ushort)Second),
                ("SpindleSpeed", null))));
        var disk = snapshot.Disks[0];
        var physical = snapshot.PhysicalDisks[0];

        await Assert.That((disk.DeviceId, disk.Index, disk.Model, disk.Manufacturer)).IsEqualTo((Device, First, Product, Company));
        await Assert.That((disk.SerialNumber, disk.FirmwareRevision, disk.PnpDeviceId)).IsEqualTo((Serial, FixtureVersion, CimDate));
        await Assert.That((disk.InterfaceType, disk.MediaType, disk.ProviderStatus)).IsEqualTo((interfaceType, mediaType, status));
        await Assert.That((disk.SizeBytes, disk.BytesPerSector)).IsEqualTo((Size, Second));
        await Assert.That((physical.DeviceId, physical.FriendlyName, physical.SerialNumber, physical.UniqueId)).IsEqualTo((Device, Product, Serial, FixtureVersion));
        await Assert.That((physical.SizeBytes, physical.BusTypeCode, physical.MediaTypeCode)).IsEqualTo((Size, Code, First));
        await Assert.That((physical.HealthStatusCode, physical.SpindleSpeedRpm)).IsEqualTo((Second, null));
    }

    /// <summary>Verifies the device row, and that a class without rows keeps its own status.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task Inventory_DeviceRow_IsProjectedAsync()
    {
        const string service = "netvsc";
        var snapshot = CreateSnapshot((DeviceClass, FakeWmiConnection.CreateRow(
            (DeviceIdProperty, Device),
            (NameProperty, Product),
            (CompanyProperty, Company),
            ("PNPClass", Serial),
            ("ClassGuid", FixtureVersion),
            ("Service", service),
            ("ConfigManagerErrorCode", First),
            ("Present", true))));
        var device = snapshot.PnpDevices[0];

        await Assert.That((device.DeviceId, device.Name, device.Manufacturer)).IsEqualTo((Device, Product, Company));
        await Assert.That((device.Class, device.ClassGuid, device.Service)).IsEqualTo((Serial, FixtureVersion, service));
        await Assert.That((device.ConfigurationErrorCode, device.Present)).IsEqualTo((First, true));
        await Assert.That(snapshot.Queries[DeviceClass].Status).IsEqualTo(WmiQueryStatus.Available);
        await Assert.That(snapshot.Queries[BiosClass].Status).IsEqualTo(WmiQueryStatus.Unavailable);
        await Assert.That(snapshot.Bios).IsEmpty();
    }

    /// <summary>Creates an inventory whose other provider classes are unavailable.</summary>
    /// <param name="rows">The provider classes that return one row.</param>
    /// <returns>The inventory.</returns>
    private static HardwareSnapshot CreateSnapshot(params (string ClassName, WmiRow Row)[] rows)
    {
        string[] classes =
        [
            "Win32_OperatingSystem",
            "Win32_ComputerSystem",
            "Win32_Processor",
            "Win32_PhysicalMemory",
            "Win32_PhysicalMemoryArray",
            BiosClass,
            "Win32_BaseBoard",
            "Win32_DiskDrive",
            "MSFT_PhysicalDisk",
            DeviceClass,
        ];
        var queries = new Dictionary<string, WmiQueryResult>();
        foreach (var name in classes)
        {
            queries[name] = new(WmiQueryStatus.Unavailable, []);
        }

        foreach (var (name, row) in rows)
        {
            queries[name] = new(WmiQueryStatus.Available, [row]);
        }

        return new(queries);
    }
}
