// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Security;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Security;
#endif

/// <summary>
/// Owns one change registration of Security Center. Windows does not document whether the release waits for a running callback. So the
/// callback gets a number and looks up its receiver, and a late callback finds none.
/// </summary>
internal sealed class SecurityCenterRegistration : SafeHandleZeroOrMinusOneIsInvalid
{
    /// <summary>The receivers of the active registrations by their numbers.</summary>
    private static readonly ConcurrentDictionary<nint, Action> Receivers = new();

#if NETFRAMEWORK
    /// <summary>The callback, which lives as long as the process.</summary>
    private static readonly ChangeCallback Callback = OnChanged;
#endif

    /// <summary>The number of the last registration.</summary>
    private static int _lastNumber;

    /// <summary>Releases the registration.</summary>
    private readonly Func<nint, int> _unregister;

    /// <summary>The number of this registration.</summary>
    private readonly nint _number;

    /// <summary>Initializes a new instance of the <see cref="SecurityCenterRegistration"/> class.</summary>
    /// <param name="registration">The native registration.</param>
    /// <param name="number">The number of the receiver.</param>
    /// <param name="unregister">Releases the registration.</param>
    private SecurityCenterRegistration(nint registration, nint number, Func<nint, int> unregister)
        : base(true)
    {
        _number = number;
        _unregister = unregister;
        SetHandle(registration);
    }

#if NETFRAMEWORK
    /// <summary>Receives a change. It has the signature of a thread procedure.</summary>
    /// <param name="context">The number of the registration.</param>
    /// <returns>A value that Windows ignores.</returns>
    [UnmanagedFunctionPointer(CallingConvention.Winapi)]
    private delegate uint ChangeCallback(nint context);
#endif

    /// <summary>Gets the address of the native callback.</summary>
#if NETFRAMEWORK
    private static nint CallbackAddress => Marshal.GetFunctionPointerForDelegate(Callback);
#else
    private static unsafe nint CallbackAddress
    {
        get
        {
            delegate* unmanaged<nint, uint> callback = &OnChanged;
            return (nint)callback;
        }
    }
#endif

    /// <summary>Registers for changes.</summary>
    /// <param name="changed">Called after each change.</param>
    /// <param name="register">Registers the callback.</param>
    /// <param name="unregister">Releases the registration.</param>
    /// <returns>The registration, or null when Windows has no Security Center.</returns>
    internal static SecurityCenterRegistration? Create(Action changed, SecurityCenterRegister register, Func<nint, int> unregister)
    {
        nint number = Interlocked.Increment(ref _lastNumber);
        Receivers[number] = changed;
        if (register(CallbackAddress, number, out var registration) == 0)
        {
            return new(registration, number, unregister);
        }

        _ = Receivers.TryRemove(number, out _);
        return null;
    }

    /// <summary>Releases the registration and forgets the receiver.</summary>
    /// <returns><see langword="true"/> when Security Center released it.</returns>
    protected override bool ReleaseHandle()
    {
        _ = Receivers.TryRemove(_number, out _);
        return _unregister(handle) == 0;
    }

    /// <summary>Forwards a change to its receiver. Windows calls this on its own thread.</summary>
    /// <param name="context">The number of the registration.</param>
    /// <returns>Always zero.</returns>
#if !NETFRAMEWORK
    [UnmanagedCallersOnly]
#endif
    private static uint OnChanged(nint context)
    {
        if (Receivers.TryGetValue(context, out var changed))
        {
            changed();
        }

        return 0;
    }
}
