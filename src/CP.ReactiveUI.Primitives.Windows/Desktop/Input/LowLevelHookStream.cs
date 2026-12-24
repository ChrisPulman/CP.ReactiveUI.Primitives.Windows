// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Input;
#endif
/// <summary>Shares one low-level Windows hook between all subscribers.</summary>
/// <typeparam name="T">The event type.</typeparam>
/// <remarks>
/// The hook is installed for the first subscriber and removed after the last one. A failure to install it ends the
/// current subscriptions, and the next subscriber tries again. A subscriber that throws is removed, and the other
/// subscribers continue.
/// </remarks>
internal sealed class LowLevelHookStream<T>
{
    /// <summary>The hook result that hides an event from the other hooks and the target window.</summary>
    private const int HandledResult = 1;

    /// <summary>The native hook type.</summary>
    private readonly HookTypes _hookType;

    /// <summary>Reads an event from the message parameter and the data pointer of the hook.</summary>
    private readonly Func<IntPtr, IntPtr, T> _read;

    /// <summary>Checks whether a subscriber handled an event.</summary>
    private readonly Func<T, bool> _isHandled;

    /// <summary>Initializes a new instance of the <see cref="LowLevelHookStream{T}"/> class.</summary>
    /// <param name="hookType">The native hook type.</param>
    /// <param name="read">Reads an event from the message parameter and the data pointer of the hook.</param>
    /// <param name="isHandled">Checks whether a subscriber handled an event.</param>
    internal LowLevelHookStream(HookTypes hookType, Func<IntPtr, IntPtr, T> read, Func<T, bool> isHandled)
    {
        _hookType = hookType;
        _read = read;
        _isHandled = isHandled;
        Events = new RestartableShare<T>(ReactiveSignal.Create<T>(Install));
    }

    /// <summary>Gets the events of the hook.</summary>
    internal IObservable<T> Events { get; }

    /// <summary>Installs the hook for the shared stream.</summary>
    /// <param name="observer">The observer that receives the events.</param>
    /// <returns>The lifetime of the hook.</returns>
    private IDisposable Install(IObserver<T> observer)
    {
        var hookHandle = IntPtr.Zero;
        LowLevelHookProc callback = (code, parameter, data) => code >= 0 && Publish(observer, parameter, data)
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

        observer.OnError(new Win32Exception(Marshal.GetLastWin32Error()));
        return Scope.Empty;
    }

    /// <summary>Publishes one hook event. An event that cannot be read ends the stream with the exception, which never reaches the native caller.</summary>
    /// <param name="observer">The observer that receives the event.</param>
    /// <param name="parameter">The hook message parameter.</param>
    /// <param name="data">The hook data pointer.</param>
    /// <returns><see langword="true" /> when a subscriber handled the event.</returns>
    private bool Publish(IObserver<T> observer, IntPtr parameter, IntPtr data)
    {
        try
        {
            var hookEvent = _read(parameter, data);
            observer.OnNext(hookEvent);
            return _isHandled(hookEvent);
        }
        catch (Exception error)
        {
            observer.OnError(error);
            return false;
        }
    }
}
