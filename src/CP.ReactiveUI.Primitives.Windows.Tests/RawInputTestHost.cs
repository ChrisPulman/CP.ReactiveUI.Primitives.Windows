// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Simulates the raw input devices, registrations, records and messages of Windows.</summary>
internal sealed class RawInputTestHost : IRawInputNativeApi, IRawInputMessageSource, IDisposable
{
    /// <summary>The native result of a failed raw input query.</summary>
    private const uint QueryFailed = uint.MaxValue;

    /// <summary>The size of the native RAWINPUTHEADER structure.</summary>
    private static readonly int HeaderSize = 8 + (2 * IntPtr.Size);

    /// <summary>The observers of the window messages.</summary>
    private readonly TestStream<WindowMessage> _messages = new();

    /// <summary>The observers of the window handle.</summary>
    private readonly TestStream<long> _handles = new();

    /// <summary>The simulated devices in enumeration order.</summary>
    private readonly List<TestDevice> _devices = [];

    /// <summary>The native API that was active before this host.</summary>
    private readonly IRawInputNativeApi _previousApi;

    /// <summary>Restores the previous message source.</summary>
    private readonly IDisposable _messageSource;

    /// <summary>The native record returned for an input message.</summary>
    private byte[] _record = [];

    /// <summary>Initializes a new instance of the <see cref="RawInputTestHost"/> class and makes it active.</summary>
    internal RawInputTestHost()
    {
        _previousApi = RawInputApi.SetNativeApiForTesting(this);
        _messageSource = RawInputMonitor.Infrastructure.OverrideMessageSourceForTesting(this);
    }

    /// <inheritdoc />
    IObservable<WindowMessage> IRawInputMessageSource.Messages => _messages;

    /// <summary>Gets the flags and target of each registered top-level collection.</summary>
    internal Dictionary<(HidUsagePages Page, ushort Usage), RawInputDevice> Registered { get; } = [];

    /// <summary>Gets the number of registration calls.</summary>
    internal int RegistrationCalls { get; private set; }

    /// <summary>Gets the number of message subscribers.</summary>
    internal int MessageSubscribers => _messages.ObserverCount;

    /// <summary>Gets the size of the native record returned for an input message.</summary>
    internal int RecordSize => _record.Length;

    /// <summary>Gets or sets a value indicating whether registrations fail.</summary>
    internal bool FailRegistration { get; set; }

    /// <summary>Gets or sets a value indicating whether the size query of a record fails.</summary>
    internal bool FailRecordSize { get; set; }

    /// <summary>Gets or sets a value indicating whether the data query of a record fails.</summary>
    internal bool FailRecordData { get; set; }

    /// <summary>Gets or sets a value indicating whether the device count query fails.</summary>
    internal bool FailDeviceCount { get; set; }

    /// <summary>Gets or sets a value indicating whether the device list query fails for another reason than its size.</summary>
    internal bool FailDeviceList { get; set; }

    /// <summary>Gets or sets a one-time change of the devices between the count query and the list query.</summary>
    internal Action BeforeDeviceList { get; set; }

    /// <inheritdoc />
    public void Dispose()
    {
        _messageSource.Dispose();
        _ = RawInputApi.SetNativeApiForTesting(_previousApi);
    }

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public IObservable<long> ObserveHandleChanges() => _handles;

    /// <inheritdoc />
    public uint GetRawInputDeviceList(RawInputDeviceList[] rawInputDeviceList, ref uint numDevices, uint size)
    {
        if (rawInputDeviceList is null)
        {
            numDevices = (uint)_devices.Count;
            return FailDeviceCount ? QueryFailed : 0U;
        }

        BeforeDeviceList?.Invoke();
        BeforeDeviceList = null;
        if (FailDeviceList)
        {
            return QueryFailed;
        }

        if (_devices.Count > rawInputDeviceList.Length)
        {
            numDevices = (uint)_devices.Count;
            return QueryFailed;
        }

        for (var index = 0; index < _devices.Count; index++)
        {
            rawInputDeviceList[index] = new((IntPtr)_devices[index].Handle, _devices[index].Type);
        }

        return (uint)_devices.Count;
    }

    /// <inheritdoc />
    public uint GetRawInputDeviceInfo(IntPtr deviceHandle, RawInputDeviceInfoCommands command, IntPtr deviceName, ref uint dataSize)
    {
        var index = _devices.FindIndex(device => device.Handle == deviceHandle.ToInt64());
        if (index < 0)
        {
            return QueryFailed;
        }

        if (command == RawInputDeviceInfoCommands.DeviceName)
        {
            dataSize = 0;
            return 0;
        }

        var requiredSize = (uint)Marshal.SizeOf<RawInputDeviceInfo>();
        if (deviceName == IntPtr.Zero)
        {
            dataSize = requiredSize;
            return 0;
        }

        if (dataSize != requiredSize || Marshal.ReadInt32(deviceName) != requiredSize)
        {
            return QueryFailed;
        }

        _devices[index].WriteTo(deviceName);
        return requiredSize;
    }

    /// <inheritdoc />
    public bool RegisterRawInputDevices(RawInputDevice[] rawInputDevices, int numberOfDevices, int size)
    {
        RegistrationCalls++;
        if (FailRegistration)
        {
            return false;
        }

        foreach (var device in rawInputDevices)
        {
            if (device.Flags != RawInputDeviceFlags.Remove)
            {
                Registered[(device.UsagePage, device.Usage)] = device;
            }
            else if (device.ToIntPtr() != IntPtr.Zero || !Registered.Remove((device.UsagePage, device.Usage)))
            {
                return false;
            }
        }

        return true;
    }

    /// <inheritdoc />
    public int GetRawInputData(IntPtr rawInputHandle, RawInputDataCommands command, IntPtr data, ref int size, int headerSize)
    {
        if (headerSize != HeaderSize)
        {
            return -1;
        }

        if (data == IntPtr.Zero)
        {
            size = _record.Length;
            return FailRecordSize ? -1 : 0;
        }

        if (FailRecordData || size < _record.Length)
        {
            return -1;
        }

        Marshal.Copy(_record, 0, data, _record.Length);
        return _record.Length;
    }

    /// <summary>Creates a native input record.</summary>
    /// <param name="type">The native device type.</param>
    /// <param name="handle">The device handle.</param>
    /// <param name="payload">The bytes after the header.</param>
    /// <returns>The native record.</returns>
    internal static byte[] CreateRecord(RawInputDeviceTypes type, long handle, byte[] payload)
    {
        var record = new byte[HeaderSize + payload.Length];
        BitConverter.GetBytes((int)type).CopyTo(record, 0);
        BitConverter.GetBytes(record.Length).CopyTo(record, sizeof(int));
        var nativeHandle = IntPtr.Size == sizeof(long) ? BitConverter.GetBytes(handle) : BitConverter.GetBytes((int)handle);
        nativeHandle.CopyTo(record, sizeof(long));
        payload.CopyTo(record, HeaderSize);
        return record;
    }

    /// <summary>Creates the native payload of HID reports.</summary>
    /// <param name="reportSize">The size of one report.</param>
    /// <param name="reports">The bytes of all reports.</param>
    /// <returns>The native payload.</returns>
    internal static byte[] CreateHidPayload(int reportSize, byte[] reports)
    {
        var payload = new byte[sizeof(long) + reports.Length];
        BitConverter.GetBytes(reportSize).CopyTo(payload, 0);
        BitConverter.GetBytes(reports.Length / reportSize).CopyTo(payload, sizeof(int));
        reports.CopyTo(payload, sizeof(long));
        return payload;
    }

    /// <summary>Sets the native record returned for an input message.</summary>
    /// <param name="record">The native record.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal void SetRecord(byte[] record) => _record = record;

    /// <summary>Adds a device.</summary>
    /// <param name="device">The device.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal void AddDevice(TestDevice device) => _devices.Add(device);

    /// <summary>Removes a device.</summary>
    /// <param name="handle">The device handle.</param>
    internal void RemoveDevice(long handle) => _ = _devices.RemoveAll(device => device.Handle == handle);

    /// <summary>Gets the registration of a device.</summary>
    /// <param name="device">The device.</param>
    /// <returns>The registration.</returns>
    internal RawInputDevice GetRegistration(RawInputDevices device)
    {
        var collection = RawInputApi.CreateRawInputDevice(IntPtr.Zero, device);
        return Registered[(collection.UsagePage, collection.Usage)];
    }

    /// <summary>Publishes a window handle.</summary>
    /// <param name="handle">The window handle.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal void PublishHandle(long handle) => _handles.Publish(handle);

    /// <summary>Publishes a window message.</summary>
    /// <param name="message">The message.</param>
    /// <param name="wordParameter">The word parameter.</param>
    /// <param name="longParameter">The long parameter.</param>
    /// <returns>The published message.</returns>
    internal WindowMessage Publish(WindowsMessages message, nint wordParameter, nint longParameter)
    {
        var windowMessage = new WindowMessage(IntPtr.Zero, message, wordParameter, longParameter);
        _messages.Publish(windowMessage);
        return windowMessage;
    }

    /// <summary>Publishes an input message for a record.</summary>
    /// <param name="record">The native record.</param>
    /// <returns>The published message.</returns>
    internal WindowMessage PublishInput(byte[] record)
    {
        SetRecord(record);
        return Publish(WindowsMessages.WM_INPUT, 0, 1);
    }

    /// <summary>Publishes values to its current observers.</summary>
    /// <typeparam name="T">The value type.</typeparam>
    private sealed class TestStream<T> : IObservable<T>
    {
        /// <summary>The current observers.</summary>
        private readonly List<IObserver<T>> _observers = [];

        /// <summary>Gets the number of observers.</summary>
        internal int ObserverCount => _observers.Count;

        /// <inheritdoc />
        public IDisposable Subscribe(IObserver<T> observer)
        {
            _observers.Add(observer);
            return new ActionDisposable(() => _observers.Remove(observer));
        }

        /// <summary>Publishes a value.</summary>
        /// <param name="value">The value.</param>
        internal void Publish(T value)
        {
            foreach (var observer in _observers.ToArray())
            {
                observer.OnNext(value);
            }
        }
    }

    /// <summary>A simulated raw input device.</summary>
    /// <param name="Handle">The device handle.</param>
    /// <param name="Type">The native device type.</param>
    /// <param name="UsagePage">The top-level collection usage page of a HID device.</param>
    /// <param name="Usage">The top-level collection usage of a HID device.</param>
    internal sealed record TestDevice(long Handle, RawInputDeviceTypes Type, HidUsagePages UsagePage, ushort Usage)
    {
        /// <summary>The offset of the device type in RID_DEVICE_INFO.</summary>
        private const int TypeOffset = 4;

        /// <summary>The offset of the horizontal wheel flag of a mouse.</summary>
        private const int HorizontalWheelOffset = 20;

        /// <summary>The offset of the usage page of a HID device.</summary>
        private const int UsagePageOffset = 20;

        /// <summary>The offset of the usage of a HID device.</summary>
        private const int UsageOffset = 22;

        /// <summary>Gets the native value that tells whether a mouse has a horizontal wheel.</summary>
        internal int HorizontalWheel { get; init; }

        /// <summary>Writes the native device information.</summary>
        /// <param name="destination">The destination, which holds the structure size.</param>
        internal void WriteTo(IntPtr destination)
        {
            Marshal.WriteInt32(destination, TypeOffset, (int)Type);
            if (Type == RawInputDeviceTypes.Mouse)
            {
                Marshal.WriteInt32(destination, HorizontalWheelOffset, HorizontalWheel);
            }

            if (Type != RawInputDeviceTypes.HID)
            {
                return;
            }

            Marshal.WriteInt16(destination, UsagePageOffset, (short)UsagePage);
            Marshal.WriteInt16(destination, UsageOffset, (short)Usage);
        }
    }
}
