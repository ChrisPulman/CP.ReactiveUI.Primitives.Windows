// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Keyboard;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Input.Keyboard;
#endif

/// <summary>Observes key combinations that work while any application is in the foreground.</summary>
/// <remarks>
/// <para>
/// This class needs neither a window nor a message loop of your application, but it needs a user session with a desktop. It is of no use
/// in a service. Values arrive on the background thread of <see cref="SharedMessageWindow"/>.
/// </para>
/// <para>
/// All observers of the same hot key share one registration. The first observer registers it, and the last one releases it. Windows
/// gives each combination to one owner. <c>Subscribe</c> returns before Windows answered. When another application owns the keys, the
/// stream then ends with a <see cref="NativeWin32Exception"/> with the error code 1409. You can subscribe again after an error. The
/// stream completes only when something else destroys the shared window.
/// </para>
/// <para>
/// The error for keys that Windows refuses arrives on the thread of the shared window, as the values do. When Windows cannot send the
/// request to that thread, for example because its message queue is full, the error arrives on a thread pool thread.
/// </para>
/// <para>
/// Microsoft reserves F12 for debuggers, and the combinations with the Windows key for Windows. This class does not reject them.
/// Use <see cref="KeyboardHook"/> to see or suppress all keys.
/// </para>
/// </remarks>
public static class HotKeys
{
    /// <summary>The name of the message that moves work to the thread of the window.</summary>
    private const string SynchronizeMessageName = "CP.ReactiveUI.Primitives.Windows.HotKeys";

    /// <summary>The shared streams.</summary>
    private static readonly ConcurrentDictionary<HotKeyRequest, RestartableShare<HotKey>> Streams = new();

    /// <summary>The native operations.</summary>
    private static readonly Lazy<HotKeyOperations> NativeOperations = new(static () =>
        new(HotKeyNative.Register, HotKeyNative.Unregister, HotKeyNative.Post, WindowsMessage.RegisterWindowsMessage(SynchronizeMessageName)));

    /// <summary>Observes a global hot key. Holding the keys is reported once.</summary>
    /// <param name="hotKey">The keys to observe.</param>
    /// <returns>A shared stream with one value for each press. It has no initial value.</returns>
    /// <exception cref="ArgumentException">The hot key is not valid.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static IObservable<HotKey> Observe(HotKey hotKey) => Observe(hotKey, allowRepeat: false);

    /// <summary>Observes a global hot key.</summary>
    /// <param name="hotKey">The keys to observe.</param>
    /// <param name="allowRepeat">
    /// Whether holding the keys reports repeated presses. Streams with a different value are different registrations, and Windows
    /// rejects the second one.
    /// </param>
    /// <returns>A shared stream with one value for each press. It has no initial value.</returns>
    /// <exception cref="ArgumentException">The hot key is not valid.</exception>
    public static IObservable<HotKey> Observe(HotKey hotKey, bool allowRepeat)
    {
        if (!hotKey.IsValid)
        {
            throw new ArgumentException($"'{hotKey}' is not a valid hot key.", nameof(hotKey));
        }

        return Streams.GetOrAdd(new(hotKey, allowRepeat), static request => new(new HotKeySource(
            request,
            ReactiveSignal.Defer(static () => SharedMessageWindow.ObserveWindowMessages()),
            ReactiveSignal.Defer(static () => SharedMessageWindow.ObserveHandleChanges()),
            static () => NativeOperations.Value)));
    }
}
