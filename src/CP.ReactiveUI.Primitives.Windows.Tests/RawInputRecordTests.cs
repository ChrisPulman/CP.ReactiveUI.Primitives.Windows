// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies the native layouts of raw input and the records read from them.</summary>
[NotInParallel]
public sealed class RawInputRecordTests
{
    /// <summary>The size of the native RAWMOUSE structure, which is the largest fixed payload.</summary>
    private const int NativePayloadSize = 24;

    /// <summary>The size of the native RAWINPUTHEADER structure without its two pointers.</summary>
    private const int NativeHeaderValueSize = 8;

    /// <summary>The number of report bytes that the raw input structure holds.</summary>
    private const int InlineReportSize = 16;

    /// <summary>A report size that does not fit a stack buffer.</summary>
    private const int LargeReportSize = 300;

    /// <summary>The code of a message that arrives while another application is in the foreground.</summary>
    private const int BackgroundCode = 1;

    /// <summary>A word parameter with unrelated bits next to the foreground input code.</summary>
    private const int ForegroundCodeWithOtherBits = 0x100;

    /// <summary>The native RI_MOUSE_HWHEEL button flag.</summary>
    private const ushort NativeHorizontalWheel = 0x0800;

    /// <summary>The native MOUSE_MOVE_NOCOALESCE flag.</summary>
    private const byte NativeNoCoalesce = 0x08;

    /// <summary>The offset of the unused bytes after the mouse flags in the native RAWMOUSE structure.</summary>
    private const int PaddingOffset = 2;

    /// <summary>The offset of the button flags in the native RAWMOUSE structure.</summary>
    private const int ButtonFlagsOffset = 4;

    /// <summary>The offset of the button data in the native RAWMOUSE structure.</summary>
    private const int ButtonDataOffset = 6;

    /// <summary>The window that receives the messages.</summary>
    private const long WindowHandle = 900;

    /// <summary>The device handle of the records.</summary>
    private const long DeviceHandle = 1234;

    /// <summary>Checks that the managed header has the size and field offsets of RAWINPUTHEADER.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Layouts_MatchTheNativeStructuresAsync()
    {
        var headerSize = NativeHeaderValueSize + (Two * IntPtr.Size);

        await Assert.That(Marshal.SizeOf<RawInputHeader>()).IsEqualTo(headerSize);
        await Assert.That(Marshal.SizeOf<RawMouse>()).IsEqualTo(NativePayloadSize);
        await Assert.That(Marshal.SizeOf<RawHID>()).IsEqualTo(NativePayloadSize);
        await Assert.That(Marshal.SizeOf<RawInput>()).IsEqualTo(headerSize + NativePayloadSize);
    }

    /// <summary>Checks that a native mouse record is read with its type, device, buttons and wheel distance.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ObserveRawInput_ReadsMouseRecordAsync()
    {
        using var host = new RawInputTestHost();
        List<RawInputEventArgs> events = [];
        using var subscription = RawInputMonitor.ObserveRawInput(RawInputDevices.Mouse).SubscribeOnNext(events.Add);
        var payload = new byte[NativePayloadSize];
        payload[0] = NativeNoCoalesce;
        payload[PaddingOffset] = byte.MaxValue;
        BitConverter.GetBytes(NativeHorizontalWheel).CopyTo(payload, ButtonFlagsOffset);
        BitConverter.GetBytes((short)-OneHundredTwenty).CopyTo(payload, ButtonDataOffset);

        _ = host.PublishInput(RawInputTestHost.CreateRecord(RawInputDeviceTypes.Mouse, DeviceHandle, payload));

        await Assert.That(events.Count).IsEqualTo(One);
        await Assert.That(events[0].RawInput.Header.Type).IsEqualTo(RawInputDeviceTypes.Mouse);
        await Assert.That(events[0].RawInput.Header.ToIntPtr()).IsEqualTo(new(DeviceHandle));
        await Assert.That(events[0].RawInput.Header.Size).IsEqualTo((uint)host.RecordSize);
        await Assert.That(events[0].RawInput.Header.WordParameter).IsEqualTo(IntPtr.Zero);
        await Assert.That(events[0].RawInput.Device.Mouse.State).IsEqualTo(MouseStates.NoCoalesce);
        await Assert.That(events[0].RawInput.Device.Mouse.ButtonState).IsEqualTo(MouseButtonStates.HorizontalWheel);
        await Assert.That(events[0].RawInput.Device.Mouse.WheelData).IsEqualTo((short)-OneHundredTwenty);
        await Assert.That(events[0].HidData.IsEmpty).IsTrue();
    }

    /// <summary>Checks that the event carries all bytes of HID reports, also when they do not fit the structure or a stack buffer.</summary>
    /// <param name="reportSize">The size of each of the two reports.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(Three)]
    [Arguments(InlineReportSize)]
    [Arguments(LargeReportSize)]
    public async Task ObserveRawInput_ReadsAllHidReportsAsync(int reportSize)
    {
        using var host = new RawInputTestHost();
        host.AddDevice(new(DeviceHandle, RawInputDeviceTypes.HID, HidUsagePages.Generic, (ushort)HidUsagesGeneric.Gamepad));
        List<RawInputEventArgs> events = [];
        using var subscription = RawInputMonitor.ObserveRawInput(RawInputDevices.GamePad).SubscribeOnNext(events.Add);
        var reports = CreateReports(reportSize * Two);

        _ = host.PublishInput(RawInputTestHost.CreateRecord(RawInputDeviceTypes.HID, DeviceHandle, RawInputTestHost.CreateHidPayload(reportSize, reports)));

        await Assert.That(events.Count).IsEqualTo(One);
        await Assert.That(events[0].HidData.ToArray().AsSpan().SequenceEqual(reports)).IsTrue();
        var hid = events[0].RawInput.Device.HID;
        await Assert.That(hid.ReportSize).IsEqualTo((uint)reportSize);
        await Assert.That(hid.ReportCount).IsEqualTo((uint)Two);
        var inline = hid.GetData();
        await Assert.That(inline.Length).IsEqualTo(Math.Min(reports.Length, InlineReportSize));
        await Assert.That(reports.AsSpan(0, inline.Length).SequenceEqual(inline)).IsTrue();
    }

    /// <summary>Checks that a failed native read is logged and skips only its own event.</summary>
    /// <param name="failSize">Whether the size query fails instead of the data query.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task ObserveRawInput_SkipsFailedReadAsync(bool failSize)
    {
        using var host = new RawInputTestHost { FailRecordSize = failSize, FailRecordData = !failSize };
        List<LoggedEntry> entries = [];
        using var factory = new RecordingLoggerFactory(entries.Add);
        List<RawInputEventArgs> events = [];
        using var subscription = RawInputMonitor.ObserveRawInput(RawInputDevices.Mouse).SubscribeOnNext(events.Add);
        var record = RawInputTestHost.CreateRecord(RawInputDeviceTypes.Mouse, DeviceHandle, new byte[NativePayloadSize]);
        try
        {
            WindowsLogging.LoggerFactory = factory;
            _ = host.PublishInput(record);
        }
        finally
        {
            TestLogging.UseConsoleLogger();
        }

        await Assert.That(events.Count).IsEqualTo(0);
        await Assert.That(entries.Count).IsEqualTo(One);
        await Assert.That(entries[0].Level).IsEqualTo(LogLevel.Warning);
        await Assert.That(entries[0].Exception).IsTypeOf<Win32Exception>();

        host.FailRecordSize = false;
        host.FailRecordData = false;
        _ = host.PublishInput(record);
        await Assert.That(events.Count).IsEqualTo(One);
    }

    /// <summary>Checks that input messages stay unhandled, so that Windows releases the input, and report the foreground state.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ObserveRawInput_LeavesMessagesToTheDefaultProcedureAsync()
    {
        using var host = new RawInputTestHost();
        List<RawInputEventArgs> events = [];
        using var subscription = RawInputMonitor.ObserveRawInput(RawInputDevices.Mouse).SubscribeOnNext(events.Add);
        host.PublishHandle(WindowHandle);
        host.SetRecord(RawInputTestHost.CreateRecord(RawInputDeviceTypes.Mouse, DeviceHandle, new byte[NativePayloadSize]));

        var foreground = host.Publish(WindowsMessages.WM_INPUT, ForegroundCodeWithOtherBits, One);
        var background = host.Publish(WindowsMessages.WM_INPUT, BackgroundCode, One);

        await Assert.That(foreground.Handled).IsFalse();
        await Assert.That(background.Handled).IsFalse();
        await Assert.That(events[0].IsForeground).IsTrue();
        await Assert.That(events[1].IsForeground).IsFalse();
    }

    /// <summary>Checks that a caller cannot make Windows write past the raw input structure.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task GetRawInputData_LimitsTheSizeAsync()
    {
        using var host = new RawInputTestHost();
        host.SetRecord(RawInputTestHost.CreateRecord(RawInputDeviceTypes.HID, DeviceHandle, RawInputTestHost.CreateHidPayload(LargeReportSize, new byte[LargeReportSize])));
        var size = host.RecordSize;

        var copied = RawInputApi.GetRawInputData(IntPtr.Zero, RawInputDataCommands.Input, out var data, ref size, Marshal.SizeOf<RawInputHeader>());

        await Assert.That(copied).IsEqualTo(-1);
        await Assert.That(size).IsEqualTo(Marshal.SizeOf<RawInput>());
        await Assert.That(data).IsEqualTo(default(RawInput));
    }

    /// <summary>Creates report bytes with different values.</summary>
    /// <param name="length">The number of bytes.</param>
    /// <returns>The report bytes.</returns>
    private static byte[] CreateReports(int length)
    {
        var reports = new byte[length];
        for (var index = 0; index < length; index++)
        {
            reports[index] = unchecked((byte)(index + 1));
        }

        return reports;
    }
}
