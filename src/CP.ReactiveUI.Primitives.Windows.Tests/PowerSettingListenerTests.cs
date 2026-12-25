// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.InteropServices;

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies native notification ownership and payload lifetime.</summary>
public sealed class PowerSettingListenerTests
{
    /// <summary>The first message window handle.</summary>
    private const int OriginalWindow = 7;

    /// <summary>The replacement message window handle.</summary>
    private const int ReplacementWindow = 8;

    /// <summary>The number of registered settings per window.</summary>
    private const int SettingCount = 3;

    /// <summary>The native call that fails in the partial failure test.</summary>
    private const int FailureRegistration = 2;

    /// <summary>The GUID and DWORD header plus one DWORD value.</summary>
    private const int PayloadSize = 24;

    /// <summary>The native DWORD length offset.</summary>
    private const int LengthOffset = 16;

    /// <summary>The native DWORD value offset.</summary>
    private const int ValueOffset = 20;

    /// <summary>A payload length too short for a DWORD.</summary>
    private const int InvalidPayloadLength = 3;

    /// <summary>The maximum valid battery percentage.</summary>
    private const byte MaximumPercentage = 100;

    /// <summary>An unknown battery saver status.</summary>
    private const uint UnknownSaverValue = 2;

    /// <summary>An unknown power source.</summary>
    private const uint UnknownSourceValue = 99;

    /// <summary>The number of distinct windows exercised.</summary>
    private const int WindowCount = 2;

    /// <summary>The PBT_POWERSETTINGCHANGE event.</summary>
    private const int SettingChangeEvent = 0x8013;

    /// <summary>The longest wait for the first native notification, in seconds.</summary>
    private const int TimeoutSeconds = 30;

    /// <summary>The settings of the stream without parameters.</summary>
    private static readonly Guid[] DefaultSettings =
    [
        PowerSettingListener.PowerSourceSetting,
        PowerSettingListener.BatteryPercentageSetting,
        PowerSettingListener.BatterySaverSetting,
    ];

    /// <summary>Registration waits for a window and releases every acquired token once.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task Registration_TracksWindowAndDisposal()
    {
        using var messages = new Signal<WindowMessage>();
        using var handles = new BehaviorSignal<long>(0);
        var registered = new List<nint>();
        var released = new List<nint>();
        using (PowerSettingListener.ObserveCore(
            messages,
            handles,
            (_, _) =>
            {
                var token = (nint)(registered.Count + 1);
                registered.Add(token);
                return token;
            },
            released.Add,
            DefaultSettings).Subscribe(static _ => { }))
        {
            await Assert.That(registered.Count).IsEqualTo(0);
            handles.OnNext(OriginalWindow);
            handles.OnNext(OriginalWindow);
            await Assert.That(registered.Count).IsEqualTo(SettingCount);
            handles.OnNext(0);
            await Assert.That(released.Count).IsEqualTo(SettingCount);
            handles.OnNext(ReplacementWindow);
        }

        await Assert.That(handles.HasObservers).IsFalse();
        await Assert.That(messages.HasObservers).IsFalse();
        handles.OnNext(OriginalWindow);
        await Assert.That(registered.Count).IsEqualTo(SettingCount * WindowCount);
        await Assert.That(released.Count).IsEqualTo(SettingCount * WindowCount);
    }

    /// <summary>A partial native registration failure releases earlier tokens.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task Registration_PartialFailure_ReleasesTokens()
    {
        using var messages = new Signal<WindowMessage>();
        using var handles = new BehaviorSignal<long>(OriginalWindow);
        var count = 0;
        var released = new List<nint>();
        var observer = new StreamRecorder<PowerSettingChange>();
        using var subscription = PowerSettingListener.ObserveCore(
            messages,
            handles,
            (_, _) =>
            {
                count++;
                return count == FailureRegistration ? throw new InvalidOperationException("Registration failure") : (nint)count;
            },
            released.Add,
            DefaultSettings).Subscribe(observer);
        var failure = await observer.WaitForEndAsync();
        await Assert.That(count).IsEqualTo(FailureRegistration);
        await Assert.That(released.Count).IsEqualTo(1);
        await Assert.That(failure).IsTypeOf<InvalidOperationException>();
    }

    /// <summary>A registration that Windows refuses is reported after earlier tokens are released.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task Registration_Refused_ReportsNativeErrorAndReleasesTokens()
    {
        using var messages = new Signal<WindowMessage>();
        using var handles = new BehaviorSignal<long>(OriginalWindow);
        var count = 0;
        var released = new List<nint>();
        var observer = new StreamRecorder<PowerSettingChange>();
        using var subscription = PowerSettingListener.ObserveCore(
            messages,
            handles,
            (_, _) =>
            {
                count++;
                return count == FailureRegistration ? 0 : (nint)count;
            },
            released.Add,
            DefaultSettings).Subscribe(observer);
        await Assert.That(await observer.WaitForEndAsync()).IsTypeOf<NativeWin32Exception>();
        await Assert.That(released).IsEquivalentTo([(nint)1]);
        await Assert.That(messages.HasObservers).IsFalse();
        await Assert.That(handles.HasObservers).IsFalse();
    }

    /// <summary>
    /// An error handler can wait for another thread that starts to use the shared window. The window publishes its handle under a lock,
    /// which this thread also needs, so the error does not arrive under that lock.
    /// </summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task Registration_Refused_HandlerCanWaitForAnotherUserOfTheWindow()
    {
        using var window = new FakeMessageWindow();
        using var handled = new ManualResetEventSlim();
        var timeout = TimeSpan.FromSeconds(TimeoutSeconds);
        var isUserServed = false;
        using var subscription = PowerSettingListener.ObserveCore(
            SharedMessageWindow.ObserveWindowMessages(),
            SharedMessageWindow.ObserveHandleChanges(),
            static (_, _) => 0,
            static _ => { },
            DefaultSettings).Subscribe(static _ => { }, _ =>
        {
            // The failed stream was the only user of the window, so the other thread starts it again.
            var user = new Thread(static () => SharedMessageWindow.ObserveWindowMessages().Subscribe(static _ => { }).Dispose()) { IsBackground = true };
            user.Start();
            isUserServed = user.Join(timeout);
            handled.Set();
        });
        window.Enqueue(() => _ = handled.Wait(timeout));
        window.RunMessageLoop();

        await Assert.That(handled.IsSet).IsTrue();
        await Assert.That(isUserServed).IsTrue();
        await Assert.That(window.DestroyedCount).IsEqualTo(1);
    }

    /// <summary>A refused registration of a stream without an error handler is logged. On a thread pool thread, the exception would end the process.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task Registration_RefusedWithoutErrorHandler_IsLogged()
    {
        using var log = new RecordedLog();
        using var messages = new Signal<WindowMessage>();
        using var handles = new BehaviorSignal<long>(0);
        using var subscription = PowerSettingListener.ObserveCore(messages, handles, static (_, _) => 0, static _ => { }, DefaultSettings).Subscribe(static _ => { });
        handles.OnNext(OriginalWindow);
        var isLogged = SpinWait.SpinUntil(() => log.ObserverFailures.Count != 0, TimeSpan.FromSeconds(TimeoutSeconds));

        await Assert.That(isLogged).IsTrue();
        await Assert.That(log.ObserverFailures[0]).IsTypeOf<NativeWin32Exception>();
    }

    /// <summary>The end of the window stream releases the tokens and completes the settings once.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task Completion_WindowStreamEnds_ReleasesTokensAndCompletes()
    {
        using var messages = new Signal<WindowMessage>();
        using var handles = new BehaviorSignal<long>(OriginalWindow);
        var released = new List<nint>();
        var observer = new CoreInteropCoverageTests.RecordingObserver<PowerSettingChange>();
        using var subscription = PowerSettingListener.ObserveCore(messages, handles, static (_, _) => (nint)1, released.Add, DefaultSettings).Subscribe(observer);
        handles.OnCompleted();
        await Assert.That(observer.Completed).IsTrue();
        await Assert.That(observer.Error).IsNull();
        await Assert.That(released.Count).IsEqualTo(SettingCount);
    }

    /// <summary>An error and a completion that arrive after disposal are not delivered and release nothing twice.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task End_AfterDisposal_IsIgnored()
    {
        var messages = new LateSource();
        using var handles = new BehaviorSignal<long>(OriginalWindow);
        var released = new List<nint>();
        var observer = new CoreInteropCoverageTests.RecordingObserver<PowerSettingChange>();
        PowerSettingListener.ObserveCore(messages, handles, static (_, _) => (nint)1, released.Add, DefaultSettings).Subscribe(observer).Dispose();
        messages.Observer.OnError(new InvalidOperationException());
        messages.Observer.OnCompleted();
        await Assert.That(observer.Error).IsNull();
        await Assert.That(observer.Completed).IsFalse();
        await Assert.That(released.Count).IsEqualTo(SettingCount);
    }

    /// <summary>Only setting changes of the registered window and the registered settings are delivered.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task Notification_OtherMessages_AreIgnored()
    {
        using var messages = new Signal<WindowMessage>();
        using var handles = new BehaviorSignal<long>(OriginalWindow);
        var changes = new List<PowerSettingChange>();
        using var subscription = PowerSettingListener.ObserveCore(messages, handles, static (_, _) => (nint)1, static _ => { }, DefaultSettings).Subscribe(changes.Add);
        var pointer = Marshal.AllocHGlobal(PayloadSize);
        try
        {
            Marshal.StructureToPtr(Guid.NewGuid(), pointer, false);
            Marshal.WriteInt32(pointer, LengthOffset, sizeof(uint));
            Marshal.WriteInt32(pointer, ValueOffset, 1);
            messages.OnNext(new(OriginalWindow, WindowsMessages.WM_POWERBROADCAST, SettingChangeEvent, pointer));
            Marshal.StructureToPtr(PowerSettingListener.BatterySaverSetting, pointer, false);
            messages.OnNext(new(ReplacementWindow, WindowsMessages.WM_POWERBROADCAST, SettingChangeEvent, pointer));
            messages.OnNext(new(OriginalWindow, WindowsMessages.WM_APP, SettingChangeEvent, pointer));
            messages.OnNext(new(OriginalWindow, WindowsMessages.WM_POWERBROADCAST, (int)PowerBroadcastEvent.PBT_APMRESUMEAUTOMATIC, pointer));
            messages.OnNext(new(OriginalWindow, WindowsMessages.WM_POWERBROADCAST, SettingChangeEvent, 0));
            await Assert.That(changes).IsEmpty();
            messages.OnNext(new(OriginalWindow, WindowsMessages.WM_POWERBROADCAST, SettingChangeEvent, pointer));
        }
        finally
        {
            Marshal.FreeHGlobal(pointer);
        }

        await Assert.That(changes.Count).IsEqualTo(1);
        await Assert.That(changes[0].IsBatterySaverEnabled).IsTrue();
    }

    /// <summary>The exception of an observer releases the tokens, is logged, and reaches the error handler of that observer.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task Notification_ThrowingObserver_GetsItsException()
    {
        using var log = new RecordedLog();
        using var messages = new ManualObservable<WindowMessage>();
        using var handles = new BehaviorSignal<long>(OriginalWindow);
        var released = new List<nint>();
        var failure = new InvalidOperationException("observer");
        var observer = new ThrowingObserver<PowerSettingChange>(failure);
        using var subscription = PowerSettingListener.ObserveCore(new RestartableShare<WindowMessage>(messages), handles, static (_, _) => (nint)1, released.Add, DefaultSettings).Subscribe(observer);
        var pointer = Marshal.AllocHGlobal(PayloadSize);
        try
        {
            Marshal.StructureToPtr(PowerSettingListener.BatterySaverSetting, pointer, false);
            Marshal.WriteInt32(pointer, LengthOffset, sizeof(uint));
            Marshal.WriteInt32(pointer, ValueOffset, 1);
            messages.OnNext(new(OriginalWindow, WindowsMessages.WM_POWERBROADCAST, SettingChangeEvent, pointer));
            messages.OnNext(new(OriginalWindow, WindowsMessages.WM_POWERBROADCAST, SettingChangeEvent, pointer));
        }
        finally
        {
            Marshal.FreeHGlobal(pointer);
        }

        await Assert.That(observer.ValueCount).IsEqualTo(1);
        await Assert.That(observer.Errors.Count).IsEqualTo(1);
        await Assert.That(observer.Errors[0]).IsSameReferenceAs(failure);
        await Assert.That(log.ObserverFailures.Count).IsEqualTo(1);
        await Assert.That(released.Count).IsEqualTo(SettingCount);
        await Assert.That(messages.HasObservers).IsFalse();
    }

    /// <summary>Windows accepts the registrations and reports the current power source.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task Observe_Windows_ReportsCurrentPowerSource()
    {
        var first = new TaskCompletionSource<PowerSettingChange>(TaskCreationOptions.RunContinuationsAsynchronously);
        using var subscription = PowerSettingListener.Observe().Subscribe(
            change => _ = change.Setting == PowerSettingListener.PowerSourceSetting && first.TrySetResult(change),
            error => _ = first.TrySetException(error));
        var change = await TaskTimeout.WithinAsync(first.Task, TimeSpan.FromSeconds(TimeoutSeconds));
        await Assert.That(change.Source).IsNotNull();
    }

    /// <summary>DWORD values are copied before native storage is overwritten or freed.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task Notification_CopiesPayloadAndIgnoresInvalidLength()
    {
        using var messages = new Signal<WindowMessage>();
        using var handles = new BehaviorSignal<long>(OriginalWindow);
        var changes = new List<PowerSettingChange>();
        using var subscription = PowerSettingListener.ObserveCore(messages, handles, static (_, _) => (nint)1, static _ => { }, DefaultSettings).Subscribe(changes.Add);
        var pointer = Marshal.AllocHGlobal(PayloadSize);
        try
        {
            Marshal.StructureToPtr(PowerSettingListener.PowerSourceSetting, pointer, false);
            Marshal.WriteInt32(pointer, LengthOffset, sizeof(uint));
            Marshal.WriteInt32(pointer, ValueOffset, (int)PowerSource.ShortTerm);
            messages.OnNext(new(OriginalWindow, WindowsMessages.WM_POWERBROADCAST, 0x8013, pointer));
            Marshal.WriteInt32(pointer, ValueOffset, 0);
            Marshal.WriteInt32(pointer, LengthOffset, InvalidPayloadLength);
            messages.OnNext(new(OriginalWindow, WindowsMessages.WM_POWERBROADCAST, 0x8013, pointer));
        }
        finally
        {
            Marshal.FreeHGlobal(pointer);
        }

        await Assert.That(changes.Count).IsEqualTo(1);
        await Assert.That(changes[0].Source).IsEqualTo(PowerSource.ShortTerm);
        await Assert.That(changes[0].BatteryPercentage).IsNull();
    }

    /// <summary>A replayed raw pointer is never read before native registrations exist.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task Notification_IgnoresStaleReplayBeforeRegistration()
    {
        using var messages = new BehaviorSignal<WindowMessage>(new(OriginalWindow, WindowsMessages.WM_POWERBROADCAST, 0x8013, (nint)1));
        using var handles = new BehaviorSignal<long>(OriginalWindow);
        var changes = new List<PowerSettingChange>();
        using var subscription = PowerSettingListener.ObserveCore(messages, handles, static (_, _) => (nint)1, static _ => { }, DefaultSettings).Subscribe(changes.Add);
        await Assert.That(changes.Count).IsEqualTo(0);
    }

    /// <summary>Selected settings are registered once each, also when the list has duplicates and changes later. Other settings are ignored.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task ObserveCore_SelectedSettings_RegistersOnlyThem()
    {
        using var messages = new Signal<WindowMessage>();
        using var handles = new BehaviorSignal<long>(OriginalWindow);
        var registered = new List<Guid>();
        var released = new List<nint>();
        var changes = new List<PowerSettingChange>();
        const nint SecondRegistration = 2;
        Guid[] settings = [PowerSettingListener.EnergySaverSetting, PowerSettingListener.LidSetting, PowerSettingListener.EnergySaverSetting];
        var stream = PowerSettingListener.ObserveCore(
            messages,
            handles,
            (_, setting) =>
            {
                registered.Add(setting);
                return (nint)registered.Count;
            },
            released.Add,
            settings);
        settings[0] = PowerSettingListener.PowerSourceSetting;
        using (stream.Subscribe(changes.Add))
        {
            var pointer = Marshal.AllocHGlobal(PayloadSize);
            try
            {
                Marshal.StructureToPtr(PowerSettingListener.PowerSourceSetting, pointer, false);
                Marshal.WriteInt32(pointer, LengthOffset, sizeof(uint));
                Marshal.WriteInt32(pointer, ValueOffset, 1);
                messages.OnNext(new(OriginalWindow, WindowsMessages.WM_POWERBROADCAST, SettingChangeEvent, pointer));
                await Assert.That(changes).IsEmpty();
                Marshal.StructureToPtr(PowerSettingListener.LidSetting, pointer, false);
                messages.OnNext(new(OriginalWindow, WindowsMessages.WM_POWERBROADCAST, SettingChangeEvent, pointer));
            }
            finally
            {
                Marshal.FreeHGlobal(pointer);
            }
        }

        await Assert.That(changes.Count).IsEqualTo(1);
        await Assert.That(changes[0].IsLidOpen).IsTrue();
        await Assert.That(registered).IsEquivalentTo([PowerSettingListener.EnergySaverSetting, PowerSettingListener.LidSetting]);
        await Assert.That(released).IsEquivalentTo([(nint)1, SecondRegistration]);
    }

    /// <summary>Windows reports the current state of the display after the registration.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task Observe_Display_ReportsCurrentState()
    {
        var first = new TaskCompletionSource<PowerSettingChange>(TaskCreationOptions.RunContinuationsAsynchronously);
        using var subscription = PowerSettingListener.Observe(PowerSettingListener.ConsoleDisplaySetting).Subscribe(
            change => _ = first.TrySetResult(change),
            error => _ = first.TrySetException(error));
        var change = await TaskTimeout.WithinAsync(first.Task, TimeSpan.FromSeconds(TimeoutSeconds));
        await Assert.That(change.Display).IsNotNull();
    }

    /// <summary>A version of Windows without energy saver can accept or refuse the registration.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task Observe_EnergySaver_IsAcceptedOrReportsWindowsError()
    {
        var observer = new CoreInteropCoverageTests.RecordingObserver<PowerSettingChange>();
        using (PowerSettingListener.Observe(PowerSettingListener.EnergySaverSetting).Subscribe(observer))
        {
            await Assert.That(observer.Error is null or NativeWin32Exception).IsTrue();
        }

        await Assert.That(observer.Values.TrueForAll(static change => change.Setting == PowerSettingListener.EnergySaverSetting)).IsTrue();
    }

    /// <summary>A list without settings is refused.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task Observe_WithoutSettings_IsRefused()
    {
        await Assert.That(static () => PowerSettingListener.Observe(null)).ThrowsExactly<ArgumentNullException>();
        await Assert.That(static () => PowerSettingListener.Observe([])).ThrowsExactly<ArgumentException>();
    }

    /// <summary>Each typed value of the additional settings exists only for its own settings and for known numbers.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task TypedValues_AdditionalSettings_ValidateSettingAndRange()
    {
        const uint Unknown = 3;
        await Assert.That(new PowerSettingChange(PowerSettingListener.EnergySaverSetting, (uint)EnergySaverMode.HighSavings).EnergySaver).IsEqualTo(EnergySaverMode.HighSavings);
        await Assert.That(new PowerSettingChange(PowerSettingListener.EnergySaverSetting, Unknown).EnergySaver).IsNull();
        await Assert.That(new PowerSettingChange(PowerSettingListener.LidSetting, 0).EnergySaver).IsNull();

        await Assert.That(new PowerSettingChange(PowerSettingListener.SessionDisplaySetting, 0).Display).IsEqualTo(DisplayPowerState.Off);
        await Assert.That(new PowerSettingChange(PowerSettingListener.ConsoleDisplaySetting, (uint)DisplayPowerState.Dimmed).Display).IsEqualTo(DisplayPowerState.Dimmed);
        await Assert.That(new PowerSettingChange(PowerSettingListener.ConsoleDisplaySetting, Unknown).Display).IsNull();
        await Assert.That(new PowerSettingChange(PowerSettingListener.LidSetting, 0).Display).IsNull();

        await Assert.That(new PowerSettingChange(PowerSettingListener.SessionUserPresenceSetting, 0).UserPresence).IsEqualTo(UserPresence.Present);
        await Assert.That(new PowerSettingChange(PowerSettingListener.GlobalUserPresenceSetting, (uint)UserPresence.Inactive).UserPresence).IsEqualTo(UserPresence.Inactive);
        await Assert.That(new PowerSettingChange(PowerSettingListener.GlobalUserPresenceSetting, Unknown).UserPresence).IsNull();
        await Assert.That(new PowerSettingChange(PowerSettingListener.LidSetting, 0).UserPresence).IsNull();

        await Assert.That(new PowerSettingChange(PowerSettingListener.LidSetting, 1).IsLidOpen).IsTrue();
        await Assert.That(new PowerSettingChange(PowerSettingListener.LidSetting, 0).IsLidOpen).IsFalse();
        await Assert.That(new PowerSettingChange(PowerSettingListener.LidSetting, Unknown).IsLidOpen).IsNull();
        await Assert.That(new PowerSettingChange(PowerSettingListener.EnergySaverSetting, 1).IsLidOpen).IsNull();
    }

    /// <summary>Unknown future DWORD values retain raw values without inventing typed state.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task TypedValues_ValidateNativeRanges()
    {
        await Assert.That(new PowerSettingChange(PowerSettingListener.BatteryPercentageSetting, MaximumPercentage).BatteryPercentage).IsEqualTo(MaximumPercentage);
        await Assert.That(new PowerSettingChange(PowerSettingListener.BatteryPercentageSetting, byte.MaxValue).BatteryPercentage).IsNull();
        await Assert.That(new PowerSettingChange(PowerSettingListener.BatterySaverSetting, 1).IsBatterySaverEnabled).IsTrue();
        await Assert.That(new PowerSettingChange(PowerSettingListener.BatterySaverSetting, UnknownSaverValue).IsBatterySaverEnabled).IsNull();
        await Assert.That(new PowerSettingChange(PowerSettingListener.PowerSourceSetting, UnknownSourceValue).Source).IsNull();
    }

    /// <summary>Keeps its observer after the subscription ends, as a source that is already delivering does.</summary>
    private sealed class LateSource : IObservable<WindowMessage>
    {
        /// <summary>Gets the subscribed observer.</summary>
        internal IObserver<WindowMessage> Observer { get; private set; }

        /// <inheritdoc />
        public IDisposable Subscribe(IObserver<WindowMessage> observer)
        {
            Observer = observer;
            return new Signal<WindowMessage>();
        }
    }
}
