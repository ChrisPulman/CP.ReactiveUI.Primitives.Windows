// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies the lifetime, failures and event data of the low-level keyboard and mouse hooks.</summary>
[NotInParallel]
public sealed class LowLevelHookTests
{
    /// <summary>The WM_KEYDOWN message.</summary>
    private const int WmKeyDown = 0x0100;

    /// <summary>The WM_KEYUP message.</summary>
    private const int WmKeyUp = 0x0101;

    /// <summary>The WM_SYSKEYDOWN message.</summary>
    private const int WmSysKeyDown = 0x0104;

    /// <summary>The WM_SYSKEYUP message.</summary>
    private const int WmSysKeyUp = 0x0105;

    /// <summary>The number of bits below the wheel distance or X button in the native mouse data.</summary>
    private const int MouseDataShift = 16;

    /// <summary>The size of the native keyboard hook structure on a 64-bit system.</summary>
    private const int KeyboardDataSize = 24;

    /// <summary>The offset of the flags in the native keyboard hook structure.</summary>
    private const int KeyboardFlagsOffset = 8;

    /// <summary>The result of a hook that hides an event.</summary>
    private const int HandledResult = 1;

    /// <summary>The message of the subscriber failures.</summary>
    private const string FailureMessage = "subscriber";

    /// <summary>Checks that a subscriber failure stays outside the native callback and reaches the synchronization context.</summary>
    /// <param name="useKeyboard">Whether the keyboard hook is used instead of the mouse hook.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task SubscriberFailure_IsRethrownOnTheSynchronizationContextAsync(bool useKeyboard)
    {
        using var scope = new HookScope();
        var context = new RecordingContext();
        var failure = new InvalidOperationException(FailureMessage);
        var received = 0;
        using var subscription = SubscribeWithContext(context, () => Observe(
            useKeyboard,
            () =>
            {
                received++;
                throw failure;
            },
            null));

        var results = new[] { Invoke(scope.Api, useKeyboard), Invoke(scope.Api, useKeyboard) };

        await Assert.That(results[0]).IsEqualTo(scope.Api.NextResult);
        await Assert.That(results[1]).IsEqualTo(scope.Api.NextResult);
        await Assert.That(scope.Api.CallNextHookCount).IsEqualTo(Two);
        await Assert.That(received).IsGreaterThanOrEqualTo(One);
        await Assert.That(context.PostCount).IsEqualTo(received);
        await Assert.That(await Assert.That(context.RunFirst).Throws<InvalidOperationException>()).IsSameReferenceAs(failure);
    }

    /// <summary>Checks that a subscriber failure does not end the hook for another subscriber.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SubscriberFailure_KeepsTheHookForOtherSubscribersAsync()
    {
        using var scope = new HookScope();
        var received = 0;
        var shouldFail = true;
        using var healthy = SubscribeWithContext(new RecordingContext(), () => Observe(true, () => received++, null));
        using var failing = Observe(true, () => Throw(shouldFail), null);

        _ = Invoke(scope.Api, true);
        shouldFail = false;
        _ = Invoke(scope.Api, true);

        await Assert.That(received).IsEqualTo(Two);
        await Assert.That(scope.Api.UnhookCount).IsEqualTo(0);
    }

    /// <summary>Checks that a failure is logged when the synchronization context does not accept it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SubscriberFailure_IsLoggedWhenItCannotBePostedAsync()
    {
        using var scope = new HookScope();
        List<LoggedEntry> entries = [];
        using var factory = new RecordingLoggerFactory(entries.Add);
        var failure = new InvalidOperationException(FailureMessage);
        using var subscription = SubscribeWithContext(new RejectingContext(), () => Observe(true, () => throw failure, null));
        IntPtr result;
        try
        {
            WindowsLogging.LoggerFactory = factory;
            result = Invoke(scope.Api, true);
        }
        finally
        {
            TestLogging.UseConsoleLogger();
        }

        await Assert.That(result).IsEqualTo(scope.Api.NextResult);
        await Assert.That(entries.Count).IsEqualTo(One);
        await Assert.That(entries[0].Level).IsEqualTo(LogLevel.Error);
        await Assert.That(entries[0].Exception).IsSameReferenceAs(failure);
        await Assert.That(entries[0].Message).Contains(RejectingContext.Message);
    }

    /// <summary>Checks that a hook that Windows does not install ends with an error and can be installed later.</summary>
    /// <param name="useKeyboard">Whether the keyboard hook is used instead of the mouse hook.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task InstallFailure_IsReportedAndCanBeRetriedAsync(bool useKeyboard)
    {
        using var scope = new HookScope();
        var handle = scope.Api.HookHandle;
        scope.Api.HookHandle = IntPtr.Zero;
        Exception failure = null;
        Observe(useKeyboard, static () => { }, error => failure = error).Dispose();
        await Assert.That(failure).IsTypeOf<Win32Exception>();
        await Assert.That(scope.Api.UnhookCount).IsEqualTo(0);

        scope.Api.HookHandle = handle;
        var received = 0;
        var subscription = SubscribeWithContext(null, () => Observe(useKeyboard, () => received++, null));
        _ = Invoke(scope.Api, useKeyboard);
        subscription.Dispose();

        await Assert.That(received).IsEqualTo(One);
        await Assert.That(scope.Api.UnhookCount).IsEqualTo(One);
        await Assert.That(scope.Api.UnhookHandle).IsEqualTo(handle);
    }

    /// <summary>Checks that the mouse hook hides handled events and forwards the others.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task MouseHook_HidesOnlyHandledEventsAsync()
    {
        using var scope = new HookScope();
        using var subscription = MouseHook.MouseHookEvents.SubscribeOnNext(static e => e.Handled = e.WindowsMessage == WindowsMessages.WM_LBUTTONDOWN);

        var handled = InvokeMouse(scope.Api, WindowsMessages.WM_LBUTTONDOWN, default);
        var forwarded = InvokeMouse(scope.Api, WindowsMessages.WM_LBUTTONUP, default);
        var skipped = scope.Api.Invoke(-1, (IntPtr)(int)WindowsMessages.WM_LBUTTONDOWN, IntPtr.Zero);

        await Assert.That(handled).IsEqualTo((IntPtr)HandledResult);
        await Assert.That(forwarded).IsEqualTo(scope.Api.NextResult);
        await Assert.That(skipped).IsEqualTo(scope.Api.NextResult);
        await Assert.That(scope.Api.HookType).IsEqualTo(HookTypes.WH_MOUSE_LL);
    }

    /// <summary>Checks the wheel distance and extra button of mouse messages.</summary>
    /// <param name="message">The mouse message.</param>
    /// <param name="messageData">The high word of the native mouse data.</param>
    /// <param name="wheelDelta">The expected wheel distance.</param>
    /// <param name="button">The expected extra button.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(WindowsMessages.WM_MOUSEWHEEL, OneHundredTwenty, OneHundredTwenty, MouseButtons.None)]
    [Arguments(WindowsMessages.WM_MOUSEHWHEEL, -OneHundredTwenty, -OneHundredTwenty, MouseButtons.None)]
    [Arguments(WindowsMessages.WM_XBUTTONDOWN, One, 0, MouseButtons.XButton1)]
    [Arguments(WindowsMessages.WM_XBUTTONUP, Two, 0, MouseButtons.XButton2)]
    [Arguments(WindowsMessages.WM_XBUTTONDBLCLK, Three, 0, MouseButtons.None)]
    [Arguments(WindowsMessages.WM_NCXBUTTONDOWN, One, 0, MouseButtons.XButton1)]
    [Arguments(WindowsMessages.WM_NCXBUTTONDBLCLK, Two, 0, MouseButtons.XButton2)]
    [Arguments(WindowsMessages.WM_NCLBUTTONDOWN, One, 0, MouseButtons.None)]
    [Arguments(WindowsMessages.WM_MOUSEMOVE, One, 0, MouseButtons.None)]
    public async Task MouseHook_DecodesTheMessageDataAsync(WindowsMessages message, int messageData, int wheelDelta, MouseButtons button)
    {
        using var scope = new HookScope();
        List<MouseHookEventArgs> events = [];
        using var subscription = MouseHook.MouseHookEvents.SubscribeOnNext(events.Add);

        _ = InvokeMouse(scope.Api, message, new() { MouseData = unchecked((uint)(messageData << MouseDataShift)) });

        await Assert.That(events[0].WindowsMessage).IsEqualTo(message);
        await Assert.That(events[0].WheelDelta).IsEqualTo(wheelDelta);
        await Assert.That(events[0].XButton).IsEqualTo(button);
    }

    /// <summary>Checks the position, time and injection details of mouse events.</summary>
    /// <param name="flags">The native flags.</param>
    /// <param name="isInjected">Whether another process injected the event.</param>
    /// <param name="isLowerIntegrity">Whether a lower-integrity process injected the event.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(ExtendedMouseFlags.None, false, false)]
    [Arguments(ExtendedMouseFlags.Injected, true, false)]
    [Arguments(ExtendedMouseFlags.LowerIntegrityInjected, false, false)]
    [Arguments(ExtendedMouseFlags.Injected | ExtendedMouseFlags.LowerIntegrityInjected, true, true)]
    public async Task MouseHook_ReportsTheEventOriginAsync(ExtendedMouseFlags flags, bool isInjected, bool isLowerIntegrity)
    {
        using var scope = new HookScope();
        List<MouseHookEventArgs> events = [];
        using var subscription = MouseHook.MouseHookEvents.SubscribeOnNext(events.Add);
        var timeStamp = NativeEventTime.TickCount;

        _ = InvokeMouse(scope.Api, WindowsMessages.WM_MOUSEMOVE, new() { Pt = new(Ten, Twenty), Flags = flags, TimeStamp = timeStamp });

        await Assert.That(events[0].Point).IsEqualTo(new(Ten, Twenty));
        await Assert.That(events[0].Flags).IsEqualTo(flags);
        await Assert.That(events[0].TimeStamp).IsEqualTo(timeStamp);
        await Assert.That(events[0].IsInjectedByProcess).IsEqualTo(isInjected);
        await Assert.That(events[0].IsInjectedByLowerIntegrityLevelProcess).IsEqualTo(isLowerIntegrity);
        await Assert.That((TimeProvider.System.GetLocalNow() - events[0].EventTime).Duration()).IsLessThan(TimeSpan.FromMinutes(One));
        await Assert.That(() => events[0].GetEventTime(null)).Throws<ArgumentNullException>();
    }

    /// <summary>Checks the system key and Alt state of keyboard events.</summary>
    /// <param name="message">The keyboard message.</param>
    /// <param name="key">The key.</param>
    /// <param name="flags">The native flags.</param>
    /// <param name="pressedAlt">The Alt key that Windows reports as pressed, or no key.</param>
    /// <param name="isSystemKey">Whether the event is a system key.</param>
    /// <param name="isLeftAlt">Whether the left Alt key is held.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(WmSysKeyDown, VirtualKeyCode.F4, ExtendedKeyFlags.AltDown, VirtualKeyCode.LeftMenu, true, true)]
    [Arguments(WmSysKeyDown, VirtualKeyCode.F4, ExtendedKeyFlags.AltDown, VirtualKeyCode.RightMenu, true, false)]
    [Arguments(WmSysKeyDown, VirtualKeyCode.F4, ExtendedKeyFlags.AltDown, VirtualKeyCode.None, true, true)]
    [Arguments(WmSysKeyDown, VirtualKeyCode.F10, ExtendedKeyFlags.None, VirtualKeyCode.None, true, false)]
    [Arguments(WmSysKeyUp, VirtualKeyCode.LeftMenu, ExtendedKeyFlags.AltDown, VirtualKeyCode.None, true, false)]
    [Arguments(WmSysKeyUp, VirtualKeyCode.RightMenu, ExtendedKeyFlags.AltDown, VirtualKeyCode.None, true, false)]
    [Arguments(WmSysKeyUp, VirtualKeyCode.Menu, ExtendedKeyFlags.AltDown, VirtualKeyCode.None, true, false)]
    [Arguments(WmKeyDown, VirtualKeyCode.KeyA, ExtendedKeyFlags.None, VirtualKeyCode.None, false, false)]
    [Arguments(WmKeyUp, VirtualKeyCode.KeyA, ExtendedKeyFlags.None, VirtualKeyCode.None, false, false)]
    public async Task KeyboardHook_ReportsSystemKeysAndAltAsync(int message, VirtualKeyCode key, ExtendedKeyFlags flags, VirtualKeyCode pressedAlt, bool isSystemKey, bool isLeftAlt)
    {
        using var scope = new HookScope();
        _ = scope.Api.PressedKeys.Add(pressedAlt);
        List<KeyboardHookEventArgs> events = [];
        using var subscription = KeyboardHook.KeyboardHookEvents.SubscribeOnNext(events.Add);

        _ = InvokeKeyboard(scope.Api, message, key, flags);

        await Assert.That(events[0].IsSystemKey).IsEqualTo(isSystemKey);
        await Assert.That(events[0].IsLeftAlt).IsEqualTo(isLeftAlt);
    }

    /// <summary>Checks that the flag for input of a process with a lower integrity level has its Windows value under its current and its former name.</summary>
    /// <param name="name">The name of the flag.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("LowerIntegrityInjected")]
    [Arguments("LowerIntegretyInjected")]
    public async Task LowerIntegrityFlag_KeepsItsFormerNameAsync(string name)
    {
        await Assert.That(Enum.TryParse(name, out ExtendedKeyFlags keyFlag)).IsTrue();
        await Assert.That(Enum.TryParse(name, out ExtendedMouseFlags mouseFlag)).IsTrue();
        await Assert.That((int)keyFlag).IsEqualTo(Two);
        await Assert.That((int)mouseFlag).IsEqualTo(Two);
    }

    /// <summary>Throws when requested.</summary>
    /// <param name="condition">Whether to throw.</param>
    /// <exception cref="InvalidOperationException">The condition is true.</exception>
    private static void Throw(bool condition)
    {
        if (condition)
        {
            throw new InvalidOperationException(FailureMessage);
        }
    }

    /// <summary>Subscribes to one of the hooks.</summary>
    /// <param name="useKeyboard">Whether the keyboard hook is used instead of the mouse hook.</param>
    /// <param name="onNext">Receives the events.</param>
    /// <param name="onError">Receives the error, or null to use the default behavior.</param>
    /// <returns>The subscription.</returns>
    private static IDisposable Observe(bool useKeyboard, Action onNext, Action<Exception> onError)
    {
        var report = onError ?? (static _ => { });
        return useKeyboard
            ? KeyboardHook.KeyboardHookEvents.Subscribe(_ => onNext(), report)
            : MouseHook.MouseHookEvents.Subscribe(_ => onNext(), report);
    }

    /// <summary>Subscribes while a synchronization context is current.</summary>
    /// <param name="context">The synchronization context, or null.</param>
    /// <param name="subscribe">Creates the subscription.</param>
    /// <returns>The subscription.</returns>
    private static IDisposable SubscribeWithContext(SynchronizationContext context, Func<IDisposable> subscribe)
    {
        var previous = SynchronizationContext.Current;
        SynchronizationContext.SetSynchronizationContext(context);
        try
        {
            return subscribe();
        }
        finally
        {
            SynchronizationContext.SetSynchronizationContext(previous);
        }
    }

    /// <summary>Sends an ordinary event to one of the hooks.</summary>
    /// <param name="api">The native API.</param>
    /// <param name="useKeyboard">Whether the keyboard hook is used instead of the mouse hook.</param>
    /// <returns>The hook result.</returns>
    private static IntPtr Invoke(InputCoverage2Tests.FakeNativeHookApi api, bool useKeyboard) => useKeyboard
        ? InvokeKeyboard(api, WmKeyDown, VirtualKeyCode.KeyA, ExtendedKeyFlags.None)
        : InvokeMouse(api, WindowsMessages.WM_MOUSEMOVE, default);

    /// <summary>Sends a keyboard event to the hook.</summary>
    /// <param name="api">The native API.</param>
    /// <param name="message">The keyboard message.</param>
    /// <param name="key">The key.</param>
    /// <param name="flags">The native flags.</param>
    /// <returns>The hook result.</returns>
    private static IntPtr InvokeKeyboard(InputCoverage2Tests.FakeNativeHookApi api, int message, VirtualKeyCode key, ExtendedKeyFlags flags)
    {
        var data = Marshal.AllocHGlobal(KeyboardDataSize);
        try
        {
            Marshal.Copy(new byte[KeyboardDataSize], 0, data, KeyboardDataSize);
            Marshal.WriteInt32(data, (int)key);
            Marshal.WriteInt32(data, KeyboardFlagsOffset, (int)flags);
            return api.Invoke(0, (IntPtr)message, data);
        }
        finally
        {
            Marshal.FreeHGlobal(data);
        }
    }

    /// <summary>Sends a mouse event to the hook.</summary>
    /// <param name="api">The native API.</param>
    /// <param name="message">The mouse message.</param>
    /// <param name="hookData">The native hook data.</param>
    /// <returns>The hook result.</returns>
    private static IntPtr InvokeMouse(InputCoverage2Tests.FakeNativeHookApi api, WindowsMessages message, in MouseLowLevelHookStruct hookData)
    {
        var data = Marshal.AllocHGlobal(Marshal.SizeOf<MouseLowLevelHookStruct>());
        try
        {
            Marshal.StructureToPtr(hookData, data, false);
            return api.Invoke(0, (IntPtr)(int)message, data);
        }
        finally
        {
            Marshal.FreeHGlobal(data);
        }
    }

    /// <summary>Replaces the native hook API during a test.</summary>
    private sealed class HookScope : IDisposable
    {
        /// <summary>The native API that was active before.</summary>
        private readonly INativeHookApi _previous;

        /// <summary>Initializes a new instance of the <see cref="HookScope"/> class.</summary>
        internal HookScope() => _previous = NativeHookMethods.SetApiForTesting(Api);

        /// <summary>Gets the simulated native API.</summary>
        internal InputCoverage2Tests.FakeNativeHookApi Api { get; } = new();

        /// <inheritdoc />
        public void Dispose() => _ = NativeHookMethods.SetApiForTesting(_previous);
    }

    /// <summary>Records the callbacks that are posted to it.</summary>
    private sealed class RecordingContext : SynchronizationContext
    {
        /// <summary>The posted callbacks.</summary>
        private readonly List<Action> _callbacks = [];

        /// <summary>Gets the number of posted callbacks.</summary>
        internal int PostCount => _callbacks.Count;

        /// <inheritdoc />
        public override void Post(SendOrPostCallback d, object state) => _callbacks.Add(() => d(state));

        /// <summary>Runs the first posted callback.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal void RunFirst() => _callbacks[0]();
    }

    /// <summary>Rejects all callbacks, like the context of a stopped message loop.</summary>
    private sealed class RejectingContext : SynchronizationContext
    {
        /// <summary>The message of the exception.</summary>
        internal const string Message = "stopped";

        /// <inheritdoc />
        /// <exception cref="InvalidOperationException">The method is called.</exception>
        public override void Post(SendOrPostCallback d, object state) => throw new InvalidOperationException(Message);
    }
}
