// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using Windows.Win32;
using Windows.Win32.Foundation;
using Windows.Win32.System.Power;
using Windows.Win32.System.Threading;

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Power;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Power;
#endif

/// <summary>Keeps the computer awake for a stated reason, which <c>powercfg /requests</c> shows.</summary>
/// <remarks>
/// Each call makes its own request, and the computer stays awake while one exists. A request belongs to the returned object and not to
/// a thread, so it also works around an <c>await</c>. Windows ends it with the process. A request does not stop the user: the power
/// button, the lid and the Sleep command still work and end it. A computer with Modern Standby that runs on battery ends the
/// requests five minutes after the time at which the system would sleep.
/// </remarks>
public static class PowerRequest
{
    /// <summary>The requests for a system that does not sleep.</summary>
    private static readonly POWER_REQUEST_TYPE[] SystemTypes = [POWER_REQUEST_TYPE.PowerRequestSystemRequired];

    /// <summary>The requests for a display that stays on. The request for the display alone does not keep the system awake.</summary>
    private static readonly POWER_REQUEST_TYPE[] DisplayTypes = [POWER_REQUEST_TYPE.PowerRequestSystemRequired, POWER_REQUEST_TYPE.PowerRequestDisplayRequired];

    /// <summary>The native operations.</summary>
    private static Operations _operations = new(Create, Set, Clear);

    /// <summary>Keeps the system from sleeping when the user is idle. The display can turn off.</summary>
    /// <param name="reason">The reason, for example "Copying files".</param>
    /// <returns>An object that ends the request. You can dispose it on any thread.</returns>
    /// <exception cref="ArgumentNullException">The reason is <see langword="null" />.</exception>
    /// <exception cref="ArgumentException">The reason is empty or only has white space.</exception>
    /// <exception cref="NativeWin32Exception">Windows refused the request.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static IDisposable KeepSystemAwake(string reason) => Start(reason, SystemTypes);

    /// <summary>Keeps the system from sleeping and the display from turning off when the user is idle.</summary>
    /// <param name="reason">The reason, for example "Playing a video".</param>
    /// <returns>An object that ends the request. You can dispose it on any thread.</returns>
    /// <exception cref="ArgumentNullException">The reason is <see langword="null" />.</exception>
    /// <exception cref="ArgumentException">The reason is empty or only has white space.</exception>
    /// <exception cref="NativeWin32Exception">Windows refused the request.</exception>
    /// <remarks>A service has no display, so this request has no use in a service.</remarks>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static IDisposable KeepDisplayOn(string reason) => Start(reason, DisplayTypes);

    /// <summary>Replaces the native operations for a test.</summary>
    /// <param name="create">Creates a request from its reason.</param>
    /// <param name="set">Starts a type of a request.</param>
    /// <param name="clear">Ends a type of a request.</param>
    /// <returns>An object that restores the previous operations.</returns>
    internal static IDisposable OverrideOperationsForTesting(
        Func<string, SafeHandle> create,
        Func<SafeHandle, POWER_REQUEST_TYPE, bool> set,
        Func<SafeHandle, POWER_REQUEST_TYPE, bool> clear)
    {
        var previous = _operations;
        _operations = new(create, set, clear);
        return Scope.Create(previous, static operations => _operations = operations);
    }

    /// <summary>Starts a request.</summary>
    /// <param name="reason">The reason.</param>
    /// <param name="types">The types to start.</param>
    /// <returns>An object that ends the request.</returns>
    /// <exception cref="NativeWin32Exception">Windows refused the request.</exception>
    private static IDisposable Start(string reason, POWER_REQUEST_TYPE[] types)
    {
        Throw.IfNullOrWhiteSpace(reason, nameof(reason));
        var operations = _operations;
        var request = operations.Create(reason);
        var started = 0;
        while (started < types.Length && !request.IsInvalid && operations.Set(request, types[started]))
        {
            started++;
        }

        if (started < types.Length)
        {
            var error = Marshal.GetLastWin32Error();
            End(operations, request, types, started);
            throw new NativeWin32Exception(error);
        }

        return Scope.Create((operations, request, types), static state => End(state.operations, state.request, state.types, state.types.Length));
    }

    /// <summary>Ends a request.</summary>
    /// <param name="operations">The native operations.</param>
    /// <param name="request">The request.</param>
    /// <param name="types">The types of the request.</param>
    /// <param name="started">The number of types that were started.</param>
    private static void End(Operations operations, SafeHandle request, POWER_REQUEST_TYPE[] types, int started)
    {
        for (var index = 0; index < started; index++)
        {
            _ = operations.Clear(request, types[index]);
        }

        request.Dispose();
    }

    /// <summary>Creates the native request.</summary>
    /// <param name="reason">The reason.</param>
    /// <returns>The request, which is invalid on failure.</returns>
    private static unsafe SafeFileHandle Create(string reason)
    {
        fixed (char* text = reason.AsSpan())
        {
            REASON_CONTEXT context = default;
            context.Version = PInvoke.POWER_REQUEST_CONTEXT_VERSION;
            context.Flags = POWER_REQUEST_CONTEXT_FLAGS.POWER_REQUEST_CONTEXT_SIMPLE_STRING;
            context.Reason.SimpleReasonString = new(text);
            return PInvoke.PowerCreateRequest(in context);
        }
    }

    /// <summary>Starts a type of the native request.</summary>
    /// <param name="request">The request.</param>
    /// <param name="type">The type.</param>
    /// <returns><see langword="true" /> on success.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static bool Set(SafeHandle request, POWER_REQUEST_TYPE type) => PInvoke.PowerSetRequest(request, type);

    /// <summary>Ends a type of the native request.</summary>
    /// <param name="request">The request.</param>
    /// <param name="type">The type.</param>
    /// <returns><see langword="true" /> on success.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static bool Clear(SafeHandle request, POWER_REQUEST_TYPE type) => PInvoke.PowerClearRequest(request, type);

    /// <summary>The native operations, which tests replace.</summary>
    /// <param name="Create">Creates a request from its reason.</param>
    /// <param name="Set">Starts a type of a request.</param>
    /// <param name="Clear">Ends a type of a request.</param>
    private sealed record Operations(Func<string, SafeHandle> Create, Func<SafeHandle, POWER_REQUEST_TYPE, bool> Set, Func<SafeHandle, POWER_REQUEST_TYPE, bool> Clear);
}
