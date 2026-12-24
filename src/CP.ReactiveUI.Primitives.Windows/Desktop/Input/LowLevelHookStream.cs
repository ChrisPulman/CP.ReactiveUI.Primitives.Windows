// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.ExceptionServices;

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Input;
#endif
/// <summary>Shares one low-level Windows hook between all subscribers.</summary>
/// <typeparam name="T">The event type.</typeparam>
/// <remarks>
/// The hook is installed for the first subscriber and removed after the last one. A failure to install it ends the
/// current subscriptions, and the next subscriber tries again.
/// </remarks>
internal sealed class LowLevelHookStream<T>
{
    /// <summary>The hook result that hides an event from the other hooks and the target window.</summary>
    private const int HandledResult = 1;

    /// <summary>Writes the messages of this class.</summary>
    private static readonly HostLogger Log = new(typeof(LowLevelHookStream<>));

    /// <summary>Synchronizes access to the shared stream.</summary>
    private readonly Lock _gate = new();

    /// <summary>The native hook type.</summary>
    private readonly HookTypes _hookType;

    /// <summary>Reads an event from the message parameter and the data pointer of the hook.</summary>
    private readonly Func<IntPtr, IntPtr, T> _read;

    /// <summary>Checks whether a subscriber handled an event.</summary>
    private readonly Func<T, bool> _isHandled;

    /// <summary>The shared stream, or null when the next subscriber has to create it.</summary>
    private IObservable<T> _shared;

    /// <summary>Initializes a new instance of the <see cref="LowLevelHookStream{T}"/> class.</summary>
    /// <param name="hookType">The native hook type.</param>
    /// <param name="read">Reads an event from the message parameter and the data pointer of the hook.</param>
    /// <param name="isHandled">Checks whether a subscriber handled an event.</param>
    internal LowLevelHookStream(HookTypes hookType, Func<IntPtr, IntPtr, T> read, Func<T, bool> isHandled)
    {
        _hookType = hookType;
        _read = read;
        _isHandled = isHandled;
        Events = ReactiveSignal.Defer(GetShared);
    }

    /// <summary>Gets the events of the hook.</summary>
    internal IObservable<T> Events { get; }

    /// <summary>Rethrows a subscriber failure outside the native callback, where the application can observe it.</summary>
    /// <param name="error">The subscriber failure.</param>
    /// <param name="context">The synchronization context that receives the failure.</param>
    private static void Report(Exception error, SynchronizationContext context)
    {
        try
        {
            context.Post(static state => ((ExceptionDispatchInfo)state).Throw(), ExceptionDispatchInfo.Capture(error));
        }
        catch (Exception postError)
        {
            Log.HookSubscriberFailed(error, postError.Message);
        }
    }

    /// <summary>Gets the shared stream, creating it when needed.</summary>
    /// <returns>The shared stream.</returns>
    private IObservable<T> GetShared()
    {
        lock (_gate)
        {
            return _shared ??= ReactiveSignal.Create<T>(Install).Publish().RefCount();
        }
    }

    /// <summary>Installs the hook for the shared stream.</summary>
    /// <param name="observer">The observer that receives the events.</param>
    /// <returns>The lifetime of the hook.</returns>
    private IDisposable Install(IObserver<T> observer)
    {
        var context = SynchronizationContext.Current ?? new SynchronizationContext();
        var hookHandle = IntPtr.Zero;
        LowLevelHookProc callback = (code, parameter, data) => code >= 0 && Publish(observer, context, parameter, data)
            ? (IntPtr)HandledResult
            : NativeHookMethods.CallNextHookEx(hookHandle, code, parameter, data);
        hookHandle = NativeHookMethods.SetWindowsHookEx(_hookType, callback, IntPtr.Zero, 0U);
        if (hookHandle != IntPtr.Zero)
        {
            return Scope.Create((Handle: hookHandle, Callback: callback), static hook =>
            {
                _ = NativeHookMethods.UnhookWindowsHookEx(hook.Handle);
                GC.KeepAlive(hook.Callback);
            });
        }

        var error = new Win32Exception(Marshal.GetLastWin32Error());
        lock (_gate)
        {
            _shared = null;
        }

        observer.OnError(error);
        return Scope.Empty;
    }

    /// <summary>Publishes one hook event without letting an exception reach the native caller.</summary>
    /// <param name="observer">The observer that receives the event.</param>
    /// <param name="context">The synchronization context that receives a subscriber failure.</param>
    /// <param name="parameter">The hook message parameter.</param>
    /// <param name="data">The hook data pointer.</param>
    /// <returns><see langword="true" /> when a subscriber handled the event.</returns>
    private bool Publish(IObserver<T> observer, SynchronizationContext context, IntPtr parameter, IntPtr data)
    {
        try
        {
            var hookEvent = _read(parameter, data);
            observer.OnNext(hookEvent);
            return _isHandled(hookEvent);
        }
        catch (Exception error)
        {
            Report(error, context);
            return false;
        }
    }
}
