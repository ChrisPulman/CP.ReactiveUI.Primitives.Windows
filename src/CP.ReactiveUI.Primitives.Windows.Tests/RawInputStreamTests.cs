// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies which devices the raw input streams select and how they share the native registration.</summary>
[NotInParallel]
public sealed class RawInputStreamTests
{
    /// <summary>The size of the native RAWMOUSE and RAWKEYBOARD payloads that the tests use.</summary>
    private const int PayloadSize = 24;

    /// <summary>The window that receives the messages.</summary>
    private const long WindowHandle = 900;

    /// <summary>The handle of a device.</summary>
    private const long FirstHandle = 1234;

    /// <summary>The handle of another device.</summary>
    private const long SecondHandle = 4321;

    /// <summary>The handle of a device that Windows does not know.</summary>
    private const long UnknownHandle = 768;

    /// <summary>The word parameter of a device arrival message.</summary>
    private const int Arrival = 1;

    /// <summary>The word parameter of a device removal message.</summary>
    private const int Removal = 2;

    /// <summary>A device number after the last known one.</summary>
    private const RawInputDevices UnknownDevice = RawInputDevices.ConsumerAudioControl + 1;

    /// <summary>The flags that a raw input stream needs.</summary>
    private const RawInputDeviceFlags InputFlags = RawInputDeviceFlags.InputSink | RawInputDeviceFlags.DeviceNotify;

    /// <summary>Checks that a stream only gets the input of its own devices.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ObserveRawInput_DeliversOnlyTheRequestedDevicesAsync()
    {
        using var host = new RawInputTestHost();
        List<RawInputEventArgs> mouse = [];
        List<RawInputEventArgs> keyboard = [];
        using var mouseSubscription = RawInputMonitor.ObserveRawInput(RawInputDevices.Mouse).SubscribeOnNext(mouse.Add);
        using var keyboardSubscription = RawInputMonitor.ObserveRawInput(RawInputDevices.Keyboard).SubscribeOnNext(keyboard.Add);

        _ = host.PublishInput(RawInputTestHost.CreateRecord(RawInputDeviceTypes.Mouse, FirstHandle, new byte[PayloadSize]));
        _ = host.PublishInput(RawInputTestHost.CreateRecord(RawInputDeviceTypes.Keyboard, SecondHandle, new byte[PayloadSize]));
        _ = host.PublishInput(RawInputTestHost.CreateRecord(RawInputDeviceTypes.Keyboard, SecondHandle, new byte[PayloadSize]));

        await Assert.That(mouse.Count).IsEqualTo(One);
        await Assert.That(mouse[0].RawInput.Header.Type).IsEqualTo(RawInputDeviceTypes.Mouse);
        await Assert.That(keyboard.Count).IsEqualTo(Two);
        await Assert.That(keyboard[0].RawInput.Header.Type).IsEqualTo(RawInputDeviceTypes.Keyboard);
    }

    /// <summary>Checks that HID input is selected by the usage page and usage of the device.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ObserveRawInput_SelectsHidDevicesByUsageAsync()
    {
        using var host = new RawInputTestHost();
        host.AddDevice(new(FirstHandle, RawInputDeviceTypes.HID, HidUsagePages.Generic, (ushort)HidUsagesGeneric.Gamepad));
        host.AddDevice(new(SecondHandle, RawInputDeviceTypes.HID, HidUsagePages.Consumer, (ushort)HidUsagesConsumer.ConsumerControl));
        List<IntPtr> gamePads = [];
        List<IntPtr> controls = [];
        using var gamePadSubscription = RawInputMonitor.ObserveRawInput(RawInputDevices.GamePad, RawInputDevices.Mouse)
            .SubscribeOnNext(e => gamePads.Add(e.RawInput.Header.ToIntPtr()));
        using var controlSubscription = RawInputMonitor.ObserveRawInput(RawInputDevices.Pointer, RawInputDevices.ConsumerAudioControl)
            .SubscribeOnNext(e => controls.Add(e.RawInput.Header.ToIntPtr()));

        var report = RawInputTestHost.CreateHidPayload(One, [(byte)One]);
        foreach (var handle in new[] { FirstHandle, SecondHandle, UnknownHandle })
        {
            _ = host.PublishInput(RawInputTestHost.CreateRecord(RawInputDeviceTypes.HID, handle, report));
        }

        await Assert.That(gamePads.Count).IsEqualTo(One);
        await Assert.That(gamePads[0]).IsEqualTo(new(FirstHandle));
        await Assert.That(controls.Count).IsEqualTo(One);
        await Assert.That(controls[0]).IsEqualTo(new(SecondHandle));
    }

    /// <summary>Checks which mouse and keyboard input a device request selects.</summary>
    /// <param name="device">The requested device.</param>
    /// <param name="selectsMouse">Whether mouse input is selected.</param>
    /// <param name="selectsKeyboard">Whether keyboard input is selected.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(RawInputDevices.Mouse, true, false)]
    [Arguments(RawInputDevices.Pointer, true, false)]
    [Arguments(RawInputDevices.Keyboard, false, true)]
    [Arguments(RawInputDevices.Keypad, false, true)]
    [Arguments(RawInputDevices.SystemControl, false, false)]
    public async Task DeviceSet_SelectsMouseAndKeyboardInputAsync(RawInputDevices device, bool selectsMouse, bool selectsKeyboard)
    {
        var devices = new RawInputDeviceSet([device]);

        await Assert.That(devices.Selects(new RawInputHeader { Type = RawInputDeviceTypes.Mouse })).IsEqualTo(selectsMouse);
        await Assert.That(devices.Selects(new RawInputHeader { Type = RawInputDeviceTypes.Keyboard })).IsEqualTo(selectsKeyboard);
    }

    /// <summary>Checks that both monitors reject device lists that cannot be observed.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Monitors_RejectInvalidDevicesAsync()
    {
        await Assert.That(static () => RawInputMonitor.ObserveRawInput(null)).Throws<ArgumentNullException>();
        await Assert.That(static () => RawInputMonitor.ObserveRawInput()).Throws<ArgumentException>();
        await Assert.That(static () => RawInputMonitor.ObserveRawInput(UnknownDevice)).Throws<NotSupportedException>();
        await Assert.That(static () => RawInputDeviceMonitor.ObserveDeviceChanges((RawInputDevices)(-1))).Throws<NotSupportedException>();
    }

    /// <summary>Checks that streams of one device share a registration that serves all of them, whatever their order.</summary>
    /// <param name="inputFirst">Whether the input stream starts before the device change stream.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task Registration_CombinesTheActiveStreamsAsync(bool inputFirst)
    {
        using var host = new RawInputTestHost();
        static IDisposable ObserveInput() => RawInputMonitor.ObserveRawInput(RawInputDevices.Keyboard).SubscribeOnNext(static _ => { });
        static IDisposable ObserveChanges() => RawInputDeviceMonitor.ObserveDeviceChanges(RawInputDevices.Keyboard).SubscribeOnNext(static _ => { });

        var first = inputFirst ? ObserveInput() : ObserveChanges();
        host.PublishHandle(WindowHandle);
        var second = inputFirst ? ObserveChanges() : ObserveInput();
        host.PublishHandle(WindowHandle);
        var combined = host.GetRegistration(RawInputDevices.Keyboard);
        await Assert.That(combined.Flags).IsEqualTo(InputFlags);
        await Assert.That(combined.ToIntPtr()).IsEqualTo(new(WindowHandle));
        await Assert.That(host.RegistrationCalls).IsEqualTo(inputFirst ? One : Two);

        (inputFirst ? first : second).Dispose();
        await Assert.That(host.GetRegistration(RawInputDevices.Keyboard).Flags).IsEqualTo(RawInputDeviceFlags.DeviceNotify);

        (inputFirst ? second : first).Dispose();
        await Assert.That(host.Registered.Count).IsEqualTo(0);
        await Assert.That(host.MessageSubscribers).IsEqualTo(0);
    }

    /// <summary>Checks that devices of other streams keep their registration when one stream stops.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Registration_ReleasesOnlyUnusedDevicesAsync()
    {
        using var host = new RawInputTestHost();
        using var keyboard = RawInputMonitor.ObserveRawInput(RawInputDevices.Keyboard).SubscribeOnNext(static _ => { });
        var both = RawInputMonitor.ObserveRawInput(RawInputDevices.Keyboard, RawInputDevices.GamePad).SubscribeOnNext(static _ => { });
        host.PublishHandle(WindowHandle);
        await Assert.That(host.Registered.Count).IsEqualTo(Two);

        both.Dispose();

        await Assert.That(host.Registered.Count).IsEqualTo(One);
        await Assert.That(host.GetRegistration(RawInputDevices.Keyboard).Flags).IsEqualTo(InputFlags);
    }

    /// <summary>Checks that a stream that never got a window releases nothing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Registration_IsNotReleasedWithoutWindowAsync()
    {
        using var host = new RawInputTestHost();
        RawInputMonitor.ObserveRawInput(RawInputDevices.Keyboard).SubscribeOnNext(static _ => { }).Dispose();

        await Assert.That(host.RegistrationCalls).IsEqualTo(0);
    }

    /// <summary>Checks that a rejected registration ends only its own stream and that a later one succeeds.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Registration_FailureEndsOnlyItsStreamAsync()
    {
        using var host = new RawInputTestHost();
        using var keyboard = RawInputMonitor.ObserveRawInput(RawInputDevices.Keyboard).SubscribeOnNext(static _ => { });
        host.PublishHandle(WindowHandle);
        Exception failure = null;
        host.FailRegistration = true;
        using var rejected = RawInputMonitor.ObserveRawInput(RawInputDevices.Mouse).Subscribe(static _ => { }, error => failure = error);
        host.PublishHandle(WindowHandle);
        await Assert.That(failure).IsTypeOf<Win32Exception>();
        await Assert.That(host.MessageSubscribers).IsEqualTo(One);

        host.FailRegistration = false;
        using var retried = RawInputMonitor.ObserveRawInput(RawInputDevices.Mouse).SubscribeOnNext(static _ => { });
        host.PublishHandle(WindowHandle);

        await Assert.That(host.Registered.Count).IsEqualTo(Two);
        await Assert.That(host.GetRegistration(RawInputDevices.Mouse).Flags).IsEqualTo(InputFlags);
    }

    /// <summary>Checks that observers of input that throw end alone, and that the input of the others continues.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ObserveRawInput_ThrowingObserversEndAloneAsync()
    {
        using var host = new RawInputTestHost();
        var record = RawInputTestHost.CreateRecord(RawInputDeviceTypes.Keyboard, FirstHandle, new byte[PayloadSize]);

        await SharedStreamAssertions.ThrowingObserversEndAloneAsync(RawInputMonitor.ObserveRawInput(RawInputDevices.Keyboard), () => _ = host.PublishInput(record));

        await Assert.That(host.MessageSubscribers).IsEqualTo(0);
    }

    /// <summary>Checks that observers of device changes that throw end alone, and that the changes of the others continue.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ObserveDeviceChanges_ThrowingObserversEndAloneAsync()
    {
        using var host = new RawInputTestHost();

        await SharedStreamAssertions.ThrowingObserversEndAloneAsync(
            RawInputDeviceMonitor.ObserveDeviceChanges(RawInputDevices.Keyboard),
            () => _ = host.Publish(WindowsMessages.WM_INPUT_DEVICE_CHANGE, Arrival, (nint)UnknownHandle));

        await Assert.That(host.MessageSubscribers).IsEqualTo(0);
    }

    /// <summary>Checks that a new subscription to the same stream works after the stream ended with an error.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task EndedStream_StartsAgainForTheNextObserverAsync()
    {
        using var host = new RawInputTestHost();
        var input = RawInputMonitor.ObserveRawInput(RawInputDevices.Keyboard);
        var changes = RawInputDeviceMonitor.ObserveDeviceChanges(RawInputDevices.Keyboard);
        List<Exception> failures = [];
        host.FailRegistration = true;
        using var failedInput = input.Subscribe(static _ => { }, failures.Add);
        using var failedChanges = changes.Subscribe(static _ => { }, failures.Add);
        host.PublishHandle(WindowHandle);
        await Assert.That(failures.Count).IsEqualTo(Two);

        host.FailRegistration = false;
        List<RawInputEventArgs> inputs = [];
        List<RawInputDeviceChangeEventArgs> deviceChanges = [];
        using var retriedInput = input.SubscribeOnNext(inputs.Add);
        using var retriedChanges = changes.SubscribeOnNext(deviceChanges.Add);
        host.PublishHandle(WindowHandle);
        _ = host.PublishInput(RawInputTestHost.CreateRecord(RawInputDeviceTypes.Keyboard, FirstHandle, new byte[PayloadSize]));
        _ = host.Publish(WindowsMessages.WM_INPUT_DEVICE_CHANGE, Arrival, (nint)UnknownHandle);

        await Assert.That(host.GetRegistration(RawInputDevices.Keyboard).Flags).IsEqualTo(InputFlags);
        await Assert.That(inputs.Count).IsEqualTo(One);
        await Assert.That(deviceChanges.Count).IsEqualTo(One);
    }

    /// <summary>Checks that a rejected release is logged, stays inside the library and does not block the next registration.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Registration_LogsFailedReleaseAsync()
    {
        using var host = new RawInputTestHost();
        List<LoggedEntry> entries = [];
        using var factory = new RecordingLoggerFactory(entries.Add);
        var subscription = RawInputMonitor.ObserveRawInput(RawInputDevices.Mouse).SubscribeOnNext(static _ => { });
        host.PublishHandle(WindowHandle);
        host.FailRegistration = true;
        try
        {
            WindowsLogging.LoggerFactory = factory;
            subscription.Dispose();
        }
        finally
        {
            TestLogging.UseConsoleLogger();
        }

        await Assert.That(entries.Count).IsEqualTo(One);
        await Assert.That(entries[0].Level).IsEqualTo(LogLevel.Warning);
        await Assert.That(entries[0].Exception).IsTypeOf<Win32Exception>();

        host.FailRegistration = false;
        using var keyboard = RawInputMonitor.ObserveRawInput(RawInputDevices.Keyboard).SubscribeOnNext(static _ => { });
        host.PublishHandle(WindowHandle);
        await Assert.That(host.GetRegistration(RawInputDevices.Keyboard).Flags).IsEqualTo(InputFlags);
    }

    /// <summary>Checks that device changes hold the device information and are limited to the requested devices.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ObserveDeviceChanges_DescribesTheRequestedDevicesAsync()
    {
        using var host = new RawInputTestHost();
        host.AddDevice(new(FirstHandle, RawInputDeviceTypes.Keyboard, HidUsagePages.Generic, 0));
        List<RawInputDeviceChangeEventArgs> changes = [];
        using var subscription = RawInputDeviceMonitor.ObserveDeviceChanges(RawInputDevices.Keyboard).SubscribeOnNext(changes.Add);
        host.PublishHandle(WindowHandle);

        host.RemoveDevice(FirstHandle);
        var removal = host.Publish(WindowsMessages.WM_INPUT_DEVICE_CHANGE, Removal, (nint)FirstHandle);
        host.AddDevice(new(SecondHandle, RawInputDeviceTypes.Mouse, HidUsagePages.Generic, 0));
        var otherArrival = host.Publish(WindowsMessages.WM_INPUT_DEVICE_CHANGE, Arrival, (nint)SecondHandle);
        var otherRemoval = host.Publish(WindowsMessages.WM_INPUT_DEVICE_CHANGE, Removal, (nint)SecondHandle);

        await Assert.That(removal.Handled).IsTrue();
        await Assert.That(otherArrival.Handled).IsTrue();
        await Assert.That(otherRemoval.Handled).IsTrue();
        await Assert.That(changes.Count).IsEqualTo(One);
        await Assert.That(changes[0].Added).IsFalse();
        await Assert.That(changes[0].DeviceInformation.ToIntPtr()).IsEqualTo(new(FirstHandle));
        await Assert.That(changes[0].DeviceInformation.DeviceInfo.Type).IsEqualTo(RawInputDeviceTypes.Keyboard);
    }

    /// <summary>Checks that a change of a device that cannot be described is reported with its handle and keeps the stream alive.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ObserveDeviceChanges_ReportsUnreadableDevicesAsync()
    {
        using var host = new RawInputTestHost();
        List<RawInputDeviceChangeEventArgs> changes = [];
        using var subscription = RawInputDeviceMonitor.ObserveDeviceChanges(RawInputDevices.GamePad).SubscribeOnNext(changes.Add);
        host.PublishHandle(WindowHandle);

        _ = host.Publish(WindowsMessages.WM_INPUT_DEVICE_CHANGE, Arrival, (nint)UnknownHandle);
        _ = host.Publish(WindowsMessages.WM_INPUT_DEVICE_CHANGE, Removal, (nint)UnknownHandle);
        host.AddDevice(new(FirstHandle, RawInputDeviceTypes.HID, HidUsagePages.Generic, (ushort)HidUsagesGeneric.Gamepad));
        _ = host.Publish(WindowsMessages.WM_INPUT_DEVICE_CHANGE, Arrival, (nint)FirstHandle);

        await Assert.That(changes.Count).IsEqualTo(Three);
        await Assert.That(changes[0].Added).IsTrue();
        await Assert.That(changes[0].DeviceInformation.ToIntPtr()).IsEqualTo(new(UnknownHandle));
        await Assert.That(changes[1].Added).IsFalse();
        await Assert.That(changes[1].DeviceInformation.ToIntPtr()).IsEqualTo(new(UnknownHandle));
        await Assert.That(changes[2].DeviceInformation.DeviceInfo.HID.Usage).IsEqualTo((ushort)HidUsagesGeneric.Gamepad);
    }
}
