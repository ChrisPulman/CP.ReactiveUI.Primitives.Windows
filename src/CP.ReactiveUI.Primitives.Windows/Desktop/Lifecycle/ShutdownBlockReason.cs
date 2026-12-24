// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using Windows.Win32;
using Windows.Win32.Foundation;

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Lifecycle;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Lifecycle;
#endif
/// <summary>Sets the reason that Windows shows to the user while an application refuses the end of the session.</summary>
/// <remarks>
/// Call the members, and dispose the result of <see cref="Create" />, on the thread that created the window. Microsoft documents that Windows
/// refuses other threads. Some versions of Windows accept them, but do not rely on it.
/// Also refuse the end of the session with an <see cref="EndSessionMessage" />, because Windows shows the reason of an application that
/// refuses. It does not accept a refusal from an application without a visible window.
/// </remarks>
public static class ShutdownBlockReason
{
    /// <summary>
    /// The newest reason of each window. The entry of a window that was destroyed before its reason was removed stays until another window
    /// gets the same handle and a reason.
    /// </summary>
    private static readonly ConcurrentDictionary<IntPtr, Registration> _registrations = new();

    /// <summary>The native operations used by this process.</summary>
    private static ShutdownBlockReasonOperations _operations = new(CreateNative, QueryNative, DestroyNative);

    /// <summary>Sets the reason of a window. A window has one reason, and a new one replaces it.</summary>
    /// <param name="windowHandle">The handle of the main window of the application.</param>
    /// <param name="reason">
    /// The reason to show to the user. Keep it short, such as "A document is not saved.", because the user reads it in a hurry. Windows cuts
    /// a text off after MAX_STR_BLOCKREASON characters when it shows it.
    /// </param>
    /// <returns>
    /// An object that removes the reason when you dispose it on the thread of the window. It never throws, and it does nothing after a later
    /// call of this method replaced the reason. When Windows refuses the thread, the reason stays, and disposing it again does not help.
    /// </returns>
    /// <exception cref="ArgumentNullException"><paramref name="reason" /> is <see langword="null" />.</exception>
    /// <exception cref="ArgumentException"><paramref name="reason" /> is empty or consists only of white space.</exception>
    /// <exception cref="Win32Exception">Windows refused the reason, for example because the window does not exist.</exception>
    public static IDisposable Create(IntPtr windowHandle, string reason)
    {
        Throw.IfNull(reason, nameof(reason));
        Throw.IfNullOrWhiteSpace(reason, nameof(reason));

        // Windows does not document what happens to an earlier reason, so remove it. This does nothing for a window without a reason.
        _ = _operations.Destroy(windowHandle);
        if (!_operations.Create(windowHandle, reason))
        {
            throw new Win32Exception(Marshal.GetLastWin32Error());
        }

        Registration registration = new(windowHandle);
        _registrations[windowHandle] = registration;
        return registration;
    }

    /// <summary>Gets the reason of a window.</summary>
    /// <param name="windowHandle">The handle of the window.</param>
    /// <returns>
    /// The reason, or <see langword="null" /> when the window has none and when the query fails, for example because the window does not
    /// exist.
    /// </returns>
    public static string Query(IntPtr windowHandle)
    {
        // Without a buffer Windows returns the length. The documentation does not say whether it includes the null character at the end.
        var buffer = new char[checked(_operations.Query(windowHandle, []) + 1)];
        _ = _operations.Query(windowHandle, buffer);

        // The buffer stays empty when the window has no reason and when the call fails.
        var reason = new string(buffer).TrimEnd('\0');
        return reason.Length == 0 ? null : reason;
    }

    /// <summary>Overrides the native operations for deterministic tests.</summary>
    /// <param name="create">The replacement operation that sets a reason.</param>
    /// <param name="query">The replacement operation that copies a reason to a buffer and returns its length.</param>
    /// <param name="destroy">The replacement operation that removes a reason.</param>
    /// <returns>A scope that restores the previous operations.</returns>
    internal static IDisposable OverrideOperationsForTesting(
        Func<IntPtr, string, bool> create,
        Func<IntPtr, char[], int> query,
        Func<IntPtr, bool> destroy)
    {
        Throw.IfNull(create);
        Throw.IfNull(query);
        Throw.IfNull(destroy);
        var operations = _operations;
        _operations = new(create, query, destroy);
        return Scope.Create(operations, static previous =>
        {
            _operations = previous;
        });
    }

    /// <summary>Sets the reason of a window with the native function.</summary>
    /// <param name="windowHandle">The window handle.</param>
    /// <param name="reason">The reason.</param>
    /// <returns><see langword="true" /> when the window has the reason. Otherwise the last native error tells why.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static bool CreateNative(IntPtr windowHandle, string reason) => PInvoke.ShutdownBlockReasonCreate((HWND)windowHandle, reason);

    /// <summary>Copies the reason of a window to a buffer with the native function.</summary>
    /// <param name="windowHandle">The window handle.</param>
    /// <param name="buffer">The buffer, or an empty array to get only the length.</param>
    /// <returns>The number of characters that Windows reported, which is the length of the buffer when the call failed.</returns>
    private static int QueryNative(IntPtr windowHandle, char[] buffer)
    {
        var length = checked((uint)buffer.Length);
        _ = PInvoke.ShutdownBlockReasonQuery((HWND)windowHandle, buffer, ref length);
        return checked((int)length);
    }

    /// <summary>Removes the reason of a window with the native function.</summary>
    /// <param name="windowHandle">The window handle.</param>
    /// <returns><see langword="true" /> when the window has no reason any more.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static bool DestroyNative(IntPtr windowHandle) => PInvoke.ShutdownBlockReasonDestroy((HWND)windowHandle);

    /// <summary>Composes the native operations without invoking them during construction.</summary>
    /// <param name="create">The operation that sets a reason.</param>
    /// <param name="query">The operation that copies a reason to a buffer and returns its length.</param>
    /// <param name="destroy">The operation that removes a reason.</param>
    private sealed class ShutdownBlockReasonOperations(
        Func<IntPtr, string, bool> create,
        Func<IntPtr, char[], int> query,
        Func<IntPtr, bool> destroy)
    {
        /// <summary>Sets the reason of a window.</summary>
        /// <param name="windowHandle">The window handle.</param>
        /// <param name="reason">The reason.</param>
        /// <returns><see langword="true" /> when the window has the reason.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool Create(IntPtr windowHandle, string reason) => create(windowHandle, reason);

        /// <summary>Copies the reason of a window to a buffer.</summary>
        /// <param name="windowHandle">The window handle.</param>
        /// <param name="buffer">The buffer, or an empty array to get only the length.</param>
        /// <returns>The number of characters.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int Query(IntPtr windowHandle, char[] buffer) => query(windowHandle, buffer);

        /// <summary>Removes the reason of a window.</summary>
        /// <param name="windowHandle">The window handle.</param>
        /// <returns><see langword="true" /> when the window has no reason any more.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool Destroy(IntPtr windowHandle) => destroy(windowHandle);
    }

    /// <summary>Removes the reason of a window unless a later reason replaced it.</summary>
    /// <param name="windowHandle">The window handle.</param>
    private sealed class Registration(IntPtr windowHandle) : IDisposable
    {
        /// <inheritdoc />
        public void Dispose()
        {
            // The entry is removed only when it is this object, so the first disposal of the newest reason is the only one that counts.
            ICollection<KeyValuePair<IntPtr, Registration>> registrations = _registrations;
            if (!registrations.Remove(new(windowHandle, this)))
            {
                return;
            }

            _ = _operations.Destroy(windowHandle);
        }
    }
}
