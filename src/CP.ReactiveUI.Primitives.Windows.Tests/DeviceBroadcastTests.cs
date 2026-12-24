// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies the native layout, the class GUIDs and the lifetime of device broadcast data.</summary>
public sealed class DeviceBroadcastTests
{
    /// <summary>The offset of the device type in every device broadcast structure.</summary>
    private const int DeviceTypeOffset = 4;

    /// <summary>The offset of the reserved member in every device broadcast structure.</summary>
    private const int ReservedOffset = 8;

    /// <summary>The size of the test payload.</summary>
    private const int PayloadSize = 64;

    /// <summary>The offset of the first member after DEV_BROADCAST_HDR.</summary>
    private const int HeaderSize = 12;

    /// <summary>The offset of the name in DEV_BROADCAST_DEVICEINTERFACE_W.</summary>
    private const int InterfaceNameOffset = 28;

    /// <summary>The name offset stored in the handle event.</summary>
    private const int EventNameOffset = -1;

    /// <summary>The fake message-window handle.</summary>
    private const long WindowHandle = 0x1234;

    /// <summary>A USB device path longer than the marshalled name of a registration filter.</summary>
    private static readonly string LongDeviceName = $@"\\?\USB#VID_1234&PID_5678#{new string('A', ThreeHundred)}#{{a5dcbf10-6530-11d2-901f-00c04fb951ed}}";

    /// <summary>Verifies that every device class has its own GUID, which matches its description.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DeviceInterfaceClassGuids_AreUniqueAndMatchTheDescriptionsAsync()
    {
        var classGuids = new HashSet<Guid>();
        foreach (var field in typeof(DeviceInterfaceClass).GetFields(BindingFlags.Public | BindingFlags.Static))
        {
            var value = (DeviceInterfaceClass)field.GetValue(null);
            if (value == DeviceInterfaceClass.Unknown)
            {
                continue;
            }

            var device = DevBroadcastDeviceInterface.Create();
            device.DeviceClass = value;

            await Assert.That(device.DeviceClassGuid).IsEqualTo(Guid.Parse(field.GetCustomAttribute<DescriptionAttribute>().Description));
            await Assert.That(device.DeviceClass).IsEqualTo(value);
            await Assert.That(classGuids.Add(device.DeviceClassGuid)).IsTrue();
        }
    }

    /// <summary>Verifies the documented GUIDs of the keyboard and Bluetooth LE classes.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task KeyboardAndBluetoothLeClasses_UseTheirDocumentedGuidsAsync()
    {
        await Assert.That(DevBroadcastDeviceInterface.Test(string.Empty, DeviceInterfaceClass.Keyboard).DeviceClassGuid)
            .IsEqualTo(new("884B96C3-56EF-11D1-BC8C-00A0C91405DD"));
        await Assert.That(DevBroadcastDeviceInterface.Test(string.Empty, DeviceInterfaceClass.BluetoothLeDevice).DeviceClassGuid)
            .IsEqualTo(new("781AEE18-7733-4CE4-ADD0-91F41C67B592"));
    }

    /// <summary>Verifies that a class without a GUID keeps the current GUID.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DeviceClass_KeepsTheGuidForAClassWithoutOneAsync()
    {
        var device = DevBroadcastDeviceInterface.Test(string.Empty, DeviceInterfaceClass.Mouse);
        device.DeviceClass = DeviceInterfaceClass.Unknown;

        await Assert.That(device.DeviceClass).IsEqualTo(DeviceInterfaceClass.Mouse);
    }

    /// <summary>Verifies the marshalled layouts against the native structures.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task MarshalledLayouts_MatchTheNativeStructuresAsync()
    {
        var pointerOffset = Align(HeaderSize);
        var eventGuidOffset = pointerOffset + (IntPtr.Size * Two);

        await Assert.That(OffsetOf<DevBroadcastDeviceInterface>("_classGuid")).IsEqualTo(HeaderSize);
        await Assert.That(OffsetOf<DevBroadcastDeviceInterface>("_name")).IsEqualTo(InterfaceNameOffset);
        await Assert.That(OffsetOf<DevBroadcastPort>("_name")).IsEqualTo(HeaderSize);
        await Assert.That(OffsetOf<DevBroadcastHandle>("_handle")).IsEqualTo(pointerOffset);
        await Assert.That(OffsetOf<DevBroadcastHandle>("_hdevnotify")).IsEqualTo(pointerOffset + IntPtr.Size);
        await Assert.That(OffsetOf<DevBroadcastHandle>("_eventguid")).IsEqualTo(eventGuidOffset);
        await Assert.That(OffsetOf<DevBroadcastHandle>("_nameoffset")).IsEqualTo(eventGuidOffset + Sixteen);
        await Assert.That(OffsetOf<DevBroadcastHandle>("_data")).IsEqualTo(eventGuidOffset + Twenty);
        await Assert.That(Marshal.SizeOf<DevBroadcastHandle>()).IsEqualTo(Align(eventGuidOffset + TwentyOne));
    }

    /// <summary>Verifies the bytes of the filter that is passed to RegisterDeviceNotification.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task RegistrationFilter_HasTheNativeLayoutAsync()
    {
        var size = Marshal.SizeOf<DevBroadcastDeviceInterface>();
        var bytes = new byte[size];
        var marshalled = default(DevBroadcastDeviceInterface);

        _ = DeviceNotification.RegisterDeviceNotificationCore(
            IntPtr.Zero,
            DevBroadcastDeviceInterface.Test(LongDeviceName, DeviceInterfaceClass.UsbDevice),
            DeviceNotifyFlags.None,
            (_, filter, _) =>
            {
                Marshal.Copy(filter, bytes, 0, size);
                marshalled = Marshal.PtrToStructure<DevBroadcastDeviceInterface>(filter);
                return IntPtr.Zero;
            });

        await Assert.That(BitConverter.ToInt32(bytes, 0)).IsEqualTo(size);
        await Assert.That(BitConverter.ToInt32(bytes, DeviceTypeOffset)).IsEqualTo((int)DeviceBroadcastDeviceType.DeviceInterface);
        await Assert.That(MemoryMarshal.Read<Guid>(bytes.AsSpan(HeaderSize))).IsEqualTo(new("A5DCBF10-6530-11D2-901F-00C04FB951ED"));
        await Assert.That(marshalled.Name).IsEqualTo(LongDeviceName.Remove(TwoHundredFiftyFive - One));
    }

    /// <summary>Verifies that a registration filter without a name ends with an empty name.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task RegistrationFilter_AcceptsAMissingNameAsync()
    {
        var marshalled = default(DevBroadcastDeviceInterface);

        _ = DeviceNotification.RegisterDeviceNotificationCore(
            IntPtr.Zero,
            DevBroadcastDeviceInterface.Create(),
            DeviceNotifyFlags.None,
            (_, filter, _) =>
            {
                marshalled = Marshal.PtrToStructure<DevBroadcastDeviceInterface>(filter);
                return IntPtr.Zero;
            });

        await Assert.That(marshalled.Name).IsEqualTo(string.Empty);
        await Assert.That(DevBroadcastDeviceInterface.Create().Name).IsNull();
        await Assert.That(DevBroadcastDeviceInterface.Create().DisplayName).IsNull();
    }

    /// <summary>Verifies that two device interfaces are equal only when all of their members are equal.</summary>
    /// <param name="changedOffset">The offset of the member that differs.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(0)]
    [Arguments(DeviceTypeOffset)]
    [Arguments(ReservedOffset)]
    [Arguments(HeaderSize)]
    [Arguments(InterfaceNameOffset)]
    public async Task DeviceInterfaceEquality_ComparesEveryMemberAsync(int changedOffset)
    {
        var payload = new byte[PayloadSize];
        var value = DevBroadcastDeviceInterface.FromPayload(payload);
        var same = DevBroadcastDeviceInterface.FromPayload(payload);
        payload[changedOffset] = (byte)'A';
        var different = DevBroadcastDeviceInterface.FromPayload(payload);

        await Assert.That(value == same).IsTrue();
        await Assert.That(value.Equals((object)same)).IsTrue();
        await Assert.That(value != different).IsTrue();
        await Assert.That(value.Equals((object)changedOffset)).IsFalse();
        await Assert.That(value.GetHashCode()).IsEqualTo(same.GetHashCode());
    }

    /// <summary>Verifies that the display name removes the complete device path prefix only when it is present.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DisplayName_RemovesTheCompletePrefixAsync()
    {
        await Assert.That(DevBroadcastDeviceInterface.Test(@"\\?\USB#VID_1234#1#{class}").DisplayName).IsEqualTo(@"USB\VID_1234\1");
        await Assert.That(DevBroadcastDeviceInterface.Test("USB#VID_1234#1").DisplayName).IsEqualTo(@"USB\VID_1234\1");
    }

    /// <summary>Verifies that an event keeps the complete device interface after the native memory was overwritten.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DeviceInterfaceEvent_KeepsItsDataAfterTheMessageAsync()
    {
        var classGuid = new Guid("A5DCBF10-6530-11D2-901F-00C04FB951ED");
        var deviceEvent = CreateEvent(
            DeviceChangeEvent.DeviceArrival,
            DeviceBroadcastDeviceType.DeviceInterface,
            [.. classGuid.ToByteArray(), .. Encoding.Unicode.GetBytes(LongDeviceName), 0, 0]);

        await Assert.That(deviceEvent.TryGetDevBroadcastDeviceInterface(out var device)).IsTrue();
        await Assert.That(device.DeviceClassGuid).IsEqualTo(classGuid);
        await Assert.That(device.DeviceClass).IsEqualTo(DeviceInterfaceClass.UsbDevice);
        await Assert.That(device.Name).IsEqualTo(LongDeviceName);
        await Assert.That(deviceEvent.TryGetDevBroadcastPort(out _)).IsFalse();
        await Assert.That(deviceEvent.TryGetDevBroadcastHandle(out _)).IsFalse();
    }

    /// <summary>Verifies that a name without a terminating null character ends at the end of the structure.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DeviceInterfaceEvent_BoundsAnUnterminatedNameAsync()
    {
        var deviceEvent = CreateEvent(
            DeviceChangeEvent.DeviceArrival,
            DeviceBroadcastDeviceType.DeviceInterface,
            [.. Guid.Empty.ToByteArray(), .. Encoding.Unicode.GetBytes(LongDeviceName)]);

        await Assert.That(deviceEvent.TryGetDevBroadcastDeviceInterface(out var device)).IsTrue();
        await Assert.That(device.Name).IsEqualTo(LongDeviceName);
    }

    /// <summary>Verifies that a port event exposes its port name.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task PortEvent_ExposesThePortNameAsync()
    {
        var portEvent = CreateEvent(DeviceChangeEvent.DeviceArrival, DeviceBroadcastDeviceType.Port, Encoding.Unicode.GetBytes("COM3\0"));

        await Assert.That(portEvent.Is(DeviceBroadcastDeviceType.Port)).IsTrue();
        await Assert.That(portEvent.TryGetDevBroadcastPort(out var port)).IsTrue();
        await Assert.That(port.Name).IsEqualTo("COM3");
        await Assert.That(port.Equals((object)port)).IsTrue();
        await Assert.That(port.Equals((object)port.Name)).IsFalse();
        await Assert.That(portEvent.TryGetDevBroadcastVolume(out _)).IsFalse();
        await Assert.That(portEvent.TryGetDevBroadcastDeviceInterface(out _)).IsFalse();
    }

    /// <summary>Verifies that a custom event exposes the handles, GUID, name offset and data of the native structure.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task HandleEvent_ExposesTheCustomEventAsync()
    {
        var eventGuid = new Guid("11111111-2222-3333-4444-555555555555");
        byte[] data = [One, Two, Three];
        var handleEvent = CreateEvent(DeviceChangeEvent.CustomEvent, DeviceBroadcastDeviceType.Handle, CreateHandleBody(eventGuid, data));
        var sameEvent = CreateEvent(DeviceChangeEvent.CustomEvent, DeviceBroadcastDeviceType.Handle, CreateHandleBody(eventGuid, data));
        var otherEvent = CreateEvent(DeviceChangeEvent.CustomEvent, DeviceBroadcastDeviceType.Handle, CreateHandleBody(eventGuid, [One, Two, Four]));

        await Assert.That(handleEvent.TryGetDevBroadcastHandle(out var handle)).IsTrue();
        await Assert.That(sameEvent.TryGetDevBroadcastHandle(out var same)).IsTrue();
        await Assert.That(otherEvent.TryGetDevBroadcastHandle(out var other)).IsTrue();
        await Assert.That(handle.Handle).IsEqualTo((long)Seven);
        await Assert.That(handle.DeviceNotificationHandle).IsEqualTo((long)Eight);
        await Assert.That(handle.EventGuid).IsEqualTo(eventGuid);
        await Assert.That(handle.NameOffset).IsEqualTo(EventNameOffset);
        await Assert.That(handle.GetData()).IsEquivalentTo(data);
        await Assert.That(handle == same).IsTrue();
        await Assert.That(handle.Equals((object)same)).IsTrue();
        await Assert.That(handle.Equals((object)eventGuid)).IsFalse();
        await Assert.That(handle.GetHashCode()).IsEqualTo(same.GetHashCode());
        await Assert.That(handle != other).IsTrue();
    }

    /// <summary>Verifies that a handle event shorter than its fixed part has no data.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task HandleEvent_WithoutDataReturnsAnEmptyArrayAsync()
    {
        var handleEvent = CreateEvent(DeviceChangeEvent.DeviceQueryRemove, DeviceBroadcastDeviceType.Handle, []);

        await Assert.That(handleEvent.TryGetDevBroadcastHandle(out var handle)).IsTrue();
        await Assert.That(handle.GetData()).IsEmpty();
        await Assert.That(default(DevBroadcastHandle).GetData()).IsEmpty();
    }

    /// <summary>Verifies that an event without a structure matches no device type.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task EventWithoutStructure_MatchesNoDeviceTypeAsync()
    {
        var deviceEvent = new DeviceNotificationEvent((IntPtr)(int)DeviceChangeEvent.DevNodesChanged, IntPtr.Zero);

        await Assert.That(deviceEvent.EventType).IsEqualTo(DeviceChangeEvent.DevNodesChanged);
        await Assert.That(deviceEvent.Is(DeviceBroadcastDeviceType.Oem)).IsFalse();
        await Assert.That(deviceEvent.TryGetDevBroadcastVolume(out _)).IsFalse();
        await Assert.That(deviceEvent.TryGetDevBroadcastDeviceInterface(out _)).IsFalse();
        await Assert.That(deviceEvent.TryGetDevBroadcastPort(out _)).IsFalse();
        await Assert.That(deviceEvent.TryGetDevBroadcastHandle(out _)).IsFalse();
    }

    /// <summary>Verifies that system-wide changes without a structure reach the stream, and incomplete device events do not.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ObserveDeviceNotifications_PublishesEventsWithoutStructureAsync()
    {
        using var messages = new ManualObservable<WindowMessage>();
        var events = new List<DeviceChangeEvent>();
        using var subscription = DeviceNotification.ObserveDeviceNotifications(
            (_, _) => messages,
            static (_, _, _) => (IntPtr)One,
            static _ => true).Subscribe(deviceEvent => events.Add(deviceEvent.EventType));

        foreach (var deviceEvent in new[] { DeviceChangeEvent.DevNodesChanged, DeviceChangeEvent.ConfigChanged, DeviceChangeEvent.DeviceArrival })
        {
            messages.OnNext(new((nint)WindowHandle, WindowsMessages.WM_DEVICECHANGE, (nint)(int)deviceEvent, 0));
        }

        await Assert.That(events).IsEquivalentTo([DeviceChangeEvent.DevNodesChanged, DeviceChangeEvent.ConfigChanged]);
    }

    /// <summary>Verifies that a device class stream leaves out the interfaces of other classes, which the shared window also receives.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ObserveDeviceNotifications_LeavesOutInterfacesOfOtherClassesAsync()
    {
        using var usbMemory = DeviceBroadcastMemory.CreateInterface(DevBroadcastDeviceInterface.Test(LongDeviceName, DeviceInterfaceClass.UsbDevice));
        using var monitorMemory = DeviceBroadcastMemory.CreateInterface(DevBroadcastDeviceInterface.Test(string.Empty, DeviceInterfaceClass.Monitor));
        using var volumeMemory = DeviceBroadcastMemory.CreateVolume(One, 0);
        using var messages = new ManualObservable<WindowMessage>();
        var classEvents = new List<DeviceNotificationEvent>();
        var allEvents = new List<DeviceNotificationEvent>();
        using var classSubscription = ObserveClass(DeviceInterfaceClass.UsbDevice, messages, static () => { }).Subscribe(classEvents.Add);
        using var allSubscription = ObserveClass(DeviceInterfaceClass.Unknown, messages, static () => { }).Subscribe(allEvents.Add);

        messages.OnNext(CreateArrival(monitorMemory));
        messages.OnNext(CreateArrival(usbMemory));
        messages.OnNext(CreateArrival(volumeMemory));
        messages.OnNext(new((nint)WindowHandle, WindowsMessages.WM_DEVICECHANGE, (nint)(int)DeviceChangeEvent.DevNodesChanged, 0));

        await Assert.That(allEvents.Count).IsEqualTo(Four);
        await Assert.That(classEvents.Count).IsEqualTo(Three);
        await Assert.That(classEvents[Zero].TryGetDevBroadcastDeviceInterface(out var device)).IsTrue();
        await Assert.That(device.DeviceClass).IsEqualTo(DeviceInterfaceClass.UsbDevice);
        await Assert.That(classEvents[One].Is(DeviceBroadcastDeviceType.Volume)).IsTrue();
        await Assert.That(classEvents[Two].EventType).IsEqualTo(DeviceChangeEvent.DevNodesChanged);
    }

    /// <summary>Verifies that a later observer shares the registration and gets only the changes that follow, as Windows reports them.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ObserveDeviceNotifications_GivesLaterObserversNoEarlierArrivalsAsync()
    {
        using var usbMemory = DeviceBroadcastMemory.CreateInterface(DevBroadcastDeviceInterface.Test(LongDeviceName, DeviceInterfaceClass.UsbDevice));
        using var messages = new ManualObservable<WindowMessage>();
        var registrations = 0;
        var firstArrivals = 0;
        var laterArrivals = 0;
        var arrivals = DeviceNotification.ObserveDeviceArrivals(ObserveClass(DeviceInterfaceClass.UsbDevice, messages, () => registrations++));
        using var firstSubscription = arrivals.Subscribe(_ => firstArrivals++);
        messages.OnNext(CreateArrival(usbMemory));

        using var laterSubscription = arrivals.Subscribe(_ => laterArrivals++);

        await Assert.That(firstArrivals).IsEqualTo(One);
        await Assert.That(laterArrivals).IsEqualTo(Zero);

        messages.OnNext(CreateArrival(usbMemory));

        await Assert.That(firstArrivals).IsEqualTo(Two);
        await Assert.That(laterArrivals).IsEqualTo(One);
        await Assert.That(registrations).IsEqualTo(One);
    }

    /// <summary>Verifies that streams of all classes and of single classes share one registration, so each gets a change once.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ObserveDeviceNotifications_RegistersOnceForAllStreamsAsync()
    {
        using var usbMemory = DeviceBroadcastMemory.CreateInterface(DevBroadcastDeviceInterface.Test(LongDeviceName, DeviceInterfaceClass.UsbDevice));
        using var messages = new ManualObservable<WindowMessage>();
        var registrations = 0;
        var allEvents = 0;
        var usbEvents = 0;
        var monitorEvents = 0;
        var devices = ObserveAll(messages, () => registrations++);
        using var all = devices.Subscribe(_ => allEvents++);
        using var usb = DeviceNotification.ObserveDeviceNotifications(devices, DeviceInterfaceClass.UsbDevice).Subscribe(_ => usbEvents++);
        using var monitor = DeviceNotification.ObserveDeviceNotifications(devices, DeviceInterfaceClass.Monitor).Subscribe(_ => monitorEvents++);

        messages.OnNext(CreateArrival(usbMemory));

        await Assert.That(registrations).IsEqualTo(One);
        await Assert.That(allEvents).IsEqualTo(One);
        await Assert.That(usbEvents).IsEqualTo(One);
        await Assert.That(monitorEvents).IsEqualTo(Zero);
    }

    /// <summary>Verifies that a class that the library does not know gets only the changes that belong to no class.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ObserveDeviceNotifications_GivesUndefinedClassesNoInterfacesAsync()
    {
        using var usbMemory = DeviceBroadcastMemory.CreateInterface(DevBroadcastDeviceInterface.Test(LongDeviceName, DeviceInterfaceClass.UsbDevice));
        using var volumeMemory = DeviceBroadcastMemory.CreateVolume(One, 0);
        using var messages = new ManualObservable<WindowMessage>();
        var events = new List<DeviceNotificationEvent>();
        using var subscription = ObserveClass((DeviceInterfaceClass)(-1), messages, static () => { }).Subscribe(events.Add);

        messages.OnNext(CreateArrival(usbMemory));
        messages.OnNext(CreateArrival(volumeMemory));

        await Assert.That(events.Count).IsEqualTo(One);
        await Assert.That(events[Zero].Is(DeviceBroadcastDeviceType.Volume)).IsTrue();
    }

    /// <summary>Verifies that observers of device changes that throw end alone.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ObserveDeviceNotifications_ThrowingObserversEndAloneAsync()
    {
        using var usbMemory = DeviceBroadcastMemory.CreateInterface(DevBroadcastDeviceInterface.Test(LongDeviceName, DeviceInterfaceClass.UsbDevice));
        using var messages = new ManualObservable<WindowMessage>();

        await SharedStreamAssertions.ThrowingObserversEndAloneAsync(ObserveAll(messages, static () => { }), () => messages.OnNext(CreateArrival(usbMemory)));

        await Assert.That(messages.HasObservers).IsFalse();
    }

    /// <summary>Observes a device class on a message window that receives the supplied messages.</summary>
    /// <param name="deviceClass">The device interface class.</param>
    /// <param name="messages">The messages of the window.</param>
    /// <param name="onRegister">Runs for every registration.</param>
    /// <returns>The device notifications.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static IObservable<DeviceNotificationEvent> ObserveClass(DeviceInterfaceClass deviceClass, ManualObservable<WindowMessage> messages, Action onRegister) =>
        DeviceNotification.ObserveDeviceNotifications(ObserveAll(messages, onRegister), deviceClass);

    /// <summary>Observes all device classes on a message window that receives the supplied messages.</summary>
    /// <param name="messages">The messages of the window.</param>
    /// <param name="onRegister">Runs for every registration.</param>
    /// <returns>The device notifications.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static IObservable<DeviceNotificationEvent> ObserveAll(ManualObservable<WindowMessage> messages, Action onRegister) =>
        DeviceNotification.ObserveDeviceNotifications(
            (onSetup, _) =>
            {
                onSetup(WindowHandle);
                return messages;
            },
            (_, _, _) =>
            {
                onRegister();
                return (IntPtr)One;
            },
            static _ => true);

    /// <summary>Creates the message for the arrival of a device.</summary>
    /// <param name="memory">The broadcast structure of the device.</param>
    /// <returns>The window message.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static WindowMessage CreateArrival(DeviceBroadcastMemory memory) =>
        new((nint)WindowHandle, WindowsMessages.WM_DEVICECHANGE, (nint)(int)DeviceChangeEvent.DeviceArrival, memory.Pointer);

    /// <summary>Creates an event from native memory, then overwrites and frees the memory.</summary>
    /// <param name="eventType">The device change event.</param>
    /// <param name="deviceType">The type of the structure.</param>
    /// <param name="body">The bytes after DEV_BROADCAST_HDR.</param>
    /// <returns>The event.</returns>
    private static DeviceNotificationEvent CreateEvent(DeviceChangeEvent eventType, DeviceBroadcastDeviceType deviceType, byte[] body)
    {
        var size = HeaderSize + body.Length;
        var pointer = Marshal.AllocHGlobal(size);
        try
        {
            Marshal.WriteInt32(pointer, 0, size);
            Marshal.WriteInt32(pointer, DeviceTypeOffset, (int)deviceType);
            Marshal.WriteInt32(pointer, Eight, 0);
            Marshal.Copy(body, 0, pointer + HeaderSize, body.Length);
            var deviceEvent = new DeviceNotificationEvent((IntPtr)(int)eventType, pointer);
            Marshal.Copy(new byte[size], 0, pointer, size);
            return deviceEvent;
        }
        finally
        {
            Marshal.FreeHGlobal(pointer);
        }
    }

    /// <summary>Creates the bytes of DEV_BROADCAST_HANDLE that follow its header.</summary>
    /// <param name="eventGuid">The custom event GUID.</param>
    /// <param name="data">The event data.</param>
    /// <returns>The bytes, including the padding in front of the handle.</returns>
    private static byte[] CreateHandleBody(Guid eventGuid, byte[] data) =>
    [
        .. new byte[Align(HeaderSize) - HeaderSize],
        .. GetPointerBytes(Seven),
        .. GetPointerBytes(Eight),
        .. eventGuid.ToByteArray(),
        .. BitConverter.GetBytes(EventNameOffset),
        .. data,
    ];

    /// <summary>Gets the bytes of a pointer-sized value.</summary>
    /// <param name="value">The value.</param>
    /// <returns>The little-endian bytes.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static byte[] GetPointerBytes(int value) => BitConverter.GetBytes((long)value).AsSpan(0, IntPtr.Size).ToArray();

    /// <summary>Rounds an offset up to the size of a pointer.</summary>
    /// <param name="offset">The offset.</param>
    /// <returns>The aligned offset.</returns>
    private static int Align(int offset) => (offset + IntPtr.Size - One) / IntPtr.Size * IntPtr.Size;

    /// <summary>Gets the marshalled offset of a field.</summary>
    /// <typeparam name="T">The structure type.</typeparam>
    /// <param name="fieldName">The field name.</param>
    /// <returns>The offset in bytes.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static int OffsetOf<T>(string fieldName)
        where T : struct => Marshal.OffsetOf<T>(fieldName).ToInt32();
}
