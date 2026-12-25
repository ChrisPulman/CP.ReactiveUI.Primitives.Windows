// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
#if REACTIVE_TEST_SHIM
using CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Terminal;
#else
using CP.ReactiveUI.Primitives.Windows.Desktop.Terminal;
#endif

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies the signals of a console. No test sends a real signal, because it would reach the test process.</summary>
public sealed class ConsoleControlTests
{
    /// <summary>The Windows error of a refused registration.</summary>
    private const int InvalidParameter = 87;

    /// <summary>A signal that Windows does not have.</summary>
    private const uint UnknownSignal = 3;

    /// <summary>Verifies the real registration for two observers, which ends with the last one.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ObserveSignals_RealRegistration_StartsAndEndsAsync()
    {
        for (var index = 0; index < Two; index++)
        {
            var observer = new CoreInteropCoverageTests.RecordingObserver<ConsoleControlMessage>();
            using (ConsoleControl.ObserveSignals().Subscribe(observer))
            using (ConsoleControl.ObserveSignals().Subscribe(observer))
            {
                await Assert.That(observer.Error).IsNull();
            }

            await Assert.That(observer.Completed).IsFalse();
        }
    }

    /// <summary>Verifies the native function delivers each signal and returns the answer of the observers.</summary>
    /// <param name="kind">The signal.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(ConsoleControlKind.CtrlC)]
    [Arguments(ConsoleControlKind.CtrlBreak)]
    [Arguments(ConsoleControlKind.Close)]
    [Arguments(ConsoleControlKind.Logoff)]
    [Arguments(ConsoleControlKind.Shutdown)]
    public async Task Signal_EachKind_ReachesObserversAsync(ConsoleControlKind kind)
    {
        using var console = new FakeConsole();
        var observer = new CoreInteropCoverageTests.RecordingObserver<ConsoleControlMessage>();
        using (ConsoleControl.ObserveSignals().Subscribe(observer))
        {
            await Assert.That(console.Send((uint)kind)).IsEqualTo(0);
            using (ConsoleControl.ObserveSignals().Subscribe(static message => message.Handled = true))
            {
                await Assert.That(console.Send((uint)kind)).IsEqualTo(1);
            }

            await Assert.That(console.Send(UnknownSignal)).IsEqualTo(0);
        }

        await Assert.That(console.Send((uint)kind)).IsEqualTo(0);
        await Assert.That(observer.Values.Count).IsEqualTo(Two);
        await Assert.That(observer.Values.TrueForAll(message => message.Kind == kind)).IsTrue();
        await Assert.That(console.Calls).IsEqualTo("add remove");
    }

    /// <summary>Verifies an answer cannot be taken back by a later observer.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Handled_OnceSet_StaysSetAsync()
    {
        var message = new ConsoleControlMessage(ConsoleControlKind.Close);
        await Assert.That(message.Handled).IsFalse();
        message.Handled = true;
        message.Handled = false;
        await Assert.That(message.Handled).IsTrue();
        await Assert.That(message.Kind).IsEqualTo(ConsoleControlKind.Close);
    }

    /// <summary>Verifies an observer that throws does not end the process, and the others still get the signal.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ObserveSignals_ThrowingObservers_EndAloneAsync()
    {
        using var console = new FakeConsole();
        await SharedStreamAssertions.ThrowingObserversEndAloneAsync(ConsoleControl.ObserveSignals(), () => _ = console.Send((uint)ConsoleControlKind.CtrlC));
    }

    /// <summary>Verifies a refused registration ends the stream with the Windows error, and the next observer tries again.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ObserveSignals_RegistrationRefused_ReportsErrorAsync()
    {
        using var console = new FakeConsole { IsRefusing = true };
        var refused = new CoreInteropCoverageTests.RecordingObserver<ConsoleControlMessage>();
        using var refusedSubscription = ConsoleControl.ObserveSignals().Subscribe(refused);
        await Assert.That((refused.Error as NativeWin32Exception)?.NativeErrorCode).IsEqualTo(InvalidParameter);
        ConsoleControl.Register();
        await Assert.That(console.Calls).IsEqualTo("add");

        console.IsRefusing = false;
        var observer = new CoreInteropCoverageTests.RecordingObserver<ConsoleControlMessage>();
        using var subscription = ConsoleControl.ObserveSignals().Subscribe(observer);
        await Assert.That(observer.Error).IsNull();
        await Assert.That(console.Calls).IsEqualTo("add add");
    }

    /// <summary>Verifies the registration is made again only when there are observers, and a refusal ends the stream.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Register_OnlyWithObservers_RegistersAgainAsync()
    {
        using var console = new FakeConsole();
        ConsoleControl.Register();
        await Assert.That(console.Calls).IsEmpty();
        var observer = new CoreInteropCoverageTests.RecordingObserver<ConsoleControlMessage>();
        using var subscription = ConsoleControl.ObserveSignals().Subscribe(observer);

        ConsoleControl.Register();
        await Assert.That(console.Calls).IsEqualTo("add remove add");
        _ = console.Send((uint)ConsoleControlKind.CtrlC);
        await Assert.That(observer.Values.Count).IsEqualTo(1);

        console.IsRefusing = true;
        ConsoleControl.Register();
        await Assert.That((observer.Error as NativeWin32Exception)?.NativeErrorCode).IsEqualTo(InvalidParameter);
    }

    /// <summary>Verifies no registration stays when the last observer leaves on another thread while the function is registered again.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Register_LastObserverLeavesMeanwhile_RemovesRegistrationAsync()
    {
        using var console = new FakeConsole();
        var subscription = ConsoleControl.ObserveSignals().Subscribe(static _ => { });
        console.BeforeCall = call =>
        {
            if (call == Two)
            {
                subscription.Dispose();
            }
        };

        ConsoleControl.Register();

        await Assert.That(console.Calls).IsEqualTo("add remove remove add remove");
    }

    /// <summary>Takes the place of Windows: records the registrations and calls the registered function.</summary>
    private sealed class FakeConsole : IDisposable
    {
        /// <summary>The replaced registration.</summary>
        private readonly IDisposable _operations;

        /// <summary>The registered native function.</summary>
        private IntPtr _handler;

        /// <summary>The number of calls.</summary>
        private int _count;

        /// <summary>Initializes a new instance of the <see cref="FakeConsole"/> class.</summary>
        internal FakeConsole() => _operations = ConsoleControl.OverrideOperationsForTesting(SetHandler);

        /// <summary>Gets or sets a value indicating whether each registration fails.</summary>
        internal bool IsRefusing { get; set; }

        /// <summary>Gets or sets an action that runs before each call takes effect, with the number of the call from zero.</summary>
        internal Action<int> BeforeCall { get; set; } = static _ => { };

        /// <summary>Gets the calls.</summary>
        internal string Calls { get; private set; } = string.Empty;

        /// <inheritdoc />
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Dispose() => _operations.Dispose();

        /// <summary>Calls the registered function as Windows does.</summary>
        /// <param name="controlType">The signal.</param>
        /// <returns>The answer.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal unsafe int Send(uint controlType) => ((delegate* unmanaged[Stdcall]<uint, int>)_handler)(controlType);

        /// <summary>Records a registration.</summary>
        /// <param name="handler">The function.</param>
        /// <param name="isAdded">Whether to add it.</param>
        /// <returns><see langword="true"/> on success.</returns>
        private bool SetHandler(IntPtr handler, bool isAdded)
        {
            var call = _count;
            _count++;
            BeforeCall(call);
            Calls = $"{Calls} {(isAdded ? "add" : "remove")}".TrimStart(' ');
            _handler = handler;
            if (!IsRefusing)
            {
                return true;
            }

            // The process does not exist, so this call sets the Windows error.
            _ = Kernel32Api.OpenProcess(ProcessAccessRights.QueryInformation, inheritHandle: false, 0);
            return false;
        }
    }
}
