// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using Windows.Win32;
using Windows.Win32.Foundation;

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Terminal;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Terminal;
#endif

/// <summary>Observes the signals of a console, such as CTRL+C, CTRL+BREAK and the end of the console window.</summary>
/// <remarks>
/// A process that uses <c>user32.dll</c> or <c>gdi32.dll</c> does not get <see cref="ConsoleControlKind.Logoff" /> and
/// <see cref="ConsoleControlKind.Shutdown" />, and many features of this library use them. Use
/// <c>ApplicationRestartManager.ObserveEndSessionMessages</c> for the end of a session.
/// </remarks>
public static class ConsoleControl
{
    /// <summary>The function that Windows calls. The field keeps it alive.</summary>
    private static readonly ConsoleControlCallback Callback = static kind => Dispatch(kind) ? 1 : 0;

    /// <summary>The shared signals.</summary>
    private static readonly RestartableShare<ConsoleControlMessage> Signals = new(ReactiveSignal.Create<ConsoleControlMessage>(Connect));

    /// <summary>Adds or removes the function that Windows calls.</summary>
    private static Func<IntPtr, bool, bool> _setHandler = SetHandler;

    /// <summary>Receives the signals, or null while nobody observes them.</summary>
    private static IObserver<ConsoleControlMessage>? _observer;

    /// <summary>Handles a signal.</summary>
    /// <param name="controlType">The signal.</param>
    /// <returns>One when the application handled it, which ends the search for another handler; otherwise zero.</returns>
    [UnmanagedFunctionPointer(CallingConvention.Winapi)]
    private delegate int ConsoleControlCallback(uint controlType);

    /// <summary>Observes the signals of the console of this process.</summary>
    /// <returns>
    /// A shared stream, which never completes. It ends with a <see cref="NativeWin32Exception" /> when Windows refuses the registration.
    /// </returns>
    /// <remarks>
    /// Windows makes a thread for each signal. The observers run on it, one after another, and Windows waits for them. An observer must not
    /// wait for a thread that ends the subscription, because Windows can let that thread wait until the observers return. A process without a
    /// console gets no signal. Windows forgets the registration when the process attaches to, opens or leaves a console.
    /// <see cref="ConsoleWindow" /> registers again itself. After other calls that do this, dispose all subscriptions and then subscribe
    /// again. All subscriptions share one registration, so an additional subscription does not register again.
    /// </remarks>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static IObservable<ConsoleControlMessage> ObserveSignals() => Signals;

    /// <summary>Registers again when there are observers, because Windows forgot the registration.</summary>
    internal static void Register()
    {
        if (Volatile.Read(ref _observer) is not { } observer)
        {
            return;
        }

        // Windows calls a function that is registered twice two times, so this removes a registration that Windows did not forget.
        _ = SetHandler(false);
        if (!SetHandler(true))
        {
            observer.OnError(CreateError());
            return;
        }

        // The last observer can leave on another thread meanwhile. Its release then came too early for the new registration.
        if (Volatile.Read(ref _observer) is null)
        {
            _ = SetHandler(false);
        }
    }

    /// <summary>Replaces the registration for a test.</summary>
    /// <param name="setHandler">Adds a native function for <see langword="true" />, and removes it for <see langword="false" />.</param>
    /// <returns>An object that restores the previous registration.</returns>
    internal static IDisposable OverrideOperationsForTesting(Func<IntPtr, bool, bool> setHandler)
    {
        var previous = _setHandler;
        _setHandler = setHandler;
        return Scope.Create(previous, static operation => _setHandler = operation);
    }

    /// <summary>Sends a signal to the observers.</summary>
    /// <param name="controlType">The signal. Windows could add new ones, which are not reported.</param>
    /// <returns><see langword="true" /> when an observer handled it.</returns>
    private static bool Dispatch(uint controlType)
    {
        var kind = unchecked((ConsoleControlKind)controlType);
        var isKnown = kind is ConsoleControlKind.CtrlC or ConsoleControlKind.CtrlBreak or ConsoleControlKind.Close or ConsoleControlKind.Logoff or ConsoleControlKind.Shutdown;
        if (!isKnown || Volatile.Read(ref _observer) is not { } observer)
        {
            return false;
        }

        var message = new ConsoleControlMessage(kind);
        observer.OnNext(message);
        return message.Handled;
    }

    /// <summary>Starts the delivery of the signals.</summary>
    /// <param name="observer">Receives the signals for all observers.</param>
    /// <returns>An object that stops the delivery.</returns>
    private static IDisposable Connect(IObserver<ConsoleControlMessage> observer)
    {
        Volatile.Write(ref _observer, observer);
        if (SetHandler(true))
        {
            return Scope.Create(observer, static current =>
            {
                Clear(current);
                _ = SetHandler(false);
            });
        }

        var error = CreateError();
        Clear(observer);
        observer.OnError(error);
        return EmptyDisposable.Instance;
    }

    /// <summary>Creates the exception for a refused registration.</summary>
    /// <returns>The exception.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static NativeWin32Exception CreateError() => new(Marshal.GetLastWin32Error());

    /// <summary>Forgets an observer, unless a new one replaced it already.</summary>
    /// <param name="observer">The observer.</param>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static void Clear(IObserver<ConsoleControlMessage> observer) => _ = Interlocked.CompareExchange(ref _observer, null, observer);

    /// <summary>Adds or removes the function that Windows calls.</summary>
    /// <param name="isAdded">Whether to add it.</param>
    /// <returns><see langword="true" /> on success.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static bool SetHandler(bool isAdded) => _setHandler(Marshal.GetFunctionPointerForDelegate(Callback), isAdded);

    /// <summary>Adds or removes a native function.</summary>
    /// <param name="handler">The function.</param>
    /// <param name="isAdded">Whether to add it.</param>
    /// <returns><see langword="true" /> on success.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static unsafe bool SetHandler(IntPtr handler, bool isAdded) =>
        PInvoke.SetConsoleCtrlHandler((delegate* unmanaged[Stdcall]<uint, BOOL>)handler, isAdded);
}
