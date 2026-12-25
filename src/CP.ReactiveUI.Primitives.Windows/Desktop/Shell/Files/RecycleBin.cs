// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Files;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Files;
#endif

/// <summary>Reads and empties the Recycle Bin of the current user.</summary>
/// <remarks>
/// Every member works on any thread. Each drive has its own Recycle Bin, and each user has a separate one on every drive. A service uses the
/// one of its own account.
/// </remarks>
public static class RecycleBin
{
    /// <summary>The native functions.</summary>
    private static IRecycleBinApi _api = new WindowsRecycleBinApi();

    /// <summary>Gets the content of the Recycle Bins on all drives.</summary>
    /// <returns>The number of items and their size.</returns>
    /// <exception cref="NativeWin32Exception">Windows cannot read the Recycle Bin.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static RecycleBinInfo GetInfo() => Read(null);

    /// <summary>Gets the content of the Recycle Bin on the drive of a path.</summary>
    /// <param name="path">Any path on the drive, such as <c>C:\</c>.</param>
    /// <returns>The number of items and their size.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="path"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="path"/> is empty or consists only of white space.</exception>
    /// <exception cref="NativeWin32Exception">Windows cannot read the Recycle Bin, for example because the drive does not exist.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static RecycleBinInfo GetInfo(string path) => Read(GetRoot(path));

    /// <summary>Observes the content of the Recycle Bins on all drives.</summary>
    /// <param name="interval">
    /// The time between two reads. Windows has no notification for the Recycle Bin, so this stream reads it again and again. 5 to 30 seconds are enough.
    /// </param>
    /// <returns>
    /// A stream that delivers the current content at once and after an interval in which it changed, on thread pool threads. It ends with a
    /// <see cref="NativeWin32Exception"/> when Windows cannot read the Recycle Bin.
    /// </returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="interval"/> is shorter than one millisecond or too long for a Windows timer.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static IObservable<RecycleBinInfo> ObserveInfo(TimeSpan interval) =>
        SystemPolling.Observe(static () => new DelegateSampler<RecycleBinInfo>(GetInfo), interval).DistinctUntilChanged();

    /// <summary>Permanently deletes everything in the Recycle Bins of all drives.</summary>
    /// <param name="options">Selects what the user sees and hears.</param>
    /// <exception cref="InvalidOperationException">
    /// <paramref name="options"/> does not contain <see cref="RecycleBinEmptyOptions.NoConfirmation"/>, but no user can answer, for example in a service.
    /// </exception>
    /// <exception cref="NativeWin32Exception">Windows did not delete everything.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void Empty(RecycleBinEmptyOptions options) => EmptyCore(null, options, IntPtr.Zero);

    /// <summary>Permanently deletes everything in the Recycle Bin on the drive of a path, with dialogs that belong to a window.</summary>
    /// <param name="path">Any path on the drive, such as <c>C:\</c>.</param>
    /// <param name="options">Selects what the user sees and hears.</param>
    /// <param name="ownerHandle">The window that owns the dialogs, or zero. With a window, call this method on the thread of the window.</param>
    /// <exception cref="ArgumentNullException"><paramref name="path"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="path"/> is empty or consists only of white space.</exception>
    /// <exception cref="InvalidOperationException">
    /// <paramref name="options"/> does not contain <see cref="RecycleBinEmptyOptions.NoConfirmation"/>, but no user can answer, for example in a service.
    /// </exception>
    /// <exception cref="NativeWin32Exception">Windows did not delete everything, or the drive does not exist.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void Empty(string path, RecycleBinEmptyOptions options, IntPtr ownerHandle) => EmptyCore(GetRoot(path), options, ownerHandle);

    /// <summary>Replaces the native functions for a test.</summary>
    /// <param name="api">The functions to use.</param>
    /// <returns>A scope that restores the previous functions.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static IDisposable OverrideApiForTesting(IRecycleBinApi api) =>
        Scope.Create(Interlocked.Exchange(ref _api, api), static previous => Volatile.Write(ref _api, previous));

    /// <summary>Gets the root of the drive of a path, because Windows accepts only short paths here.</summary>
    /// <param name="path">The path.</param>
    /// <returns>The root.</returns>
    private static string? GetRoot(string path)
    {
        Throw.IfNullOrWhiteSpace(path, nameof(path));
        return Path.GetPathRoot(Path.GetFullPath(path));
    }

    /// <summary>Reads the content.</summary>
    /// <param name="rootPath">The root of a drive, or null for all drives.</param>
    /// <returns>The content.</returns>
    /// <exception cref="NativeWin32Exception">Windows cannot read the Recycle Bin.</exception>
    private static RecycleBinInfo Read(string? rootPath)
    {
        var result = TryRead(rootPath, out var info);
        return result >= 0 ? info : throw NativeError.Create(result);
    }

    /// <summary>Reads the content without an exception.</summary>
    /// <param name="rootPath">The root of a drive, or null for all drives.</param>
    /// <param name="info">Receives the content.</param>
    /// <returns>The native result.</returns>
    private static int TryRead(string? rootPath, out RecycleBinInfo info)
    {
        var record = RecycleBinRecord.Create(IntPtr.Size);
        var result = Volatile.Read(ref _api).Query(rootPath, record);
        info = RecycleBinRecord.Read(record, IntPtr.Size);
        return result;
    }

    /// <summary>Deletes everything, unless there is nothing.</summary>
    /// <param name="rootPath">The root of a drive, or null for all drives.</param>
    /// <param name="options">Selects what the user sees and hears.</param>
    /// <param name="ownerHandle">The window that owns the dialogs, or zero.</param>
    /// <exception cref="InvalidOperationException">The user must confirm, but no user can answer.</exception>
    /// <exception cref="NativeWin32Exception">Windows did not delete everything.</exception>
    private static void EmptyCore(string? rootPath, RecycleBinEmptyOptions options, IntPtr ownerHandle)
    {
        var api = Volatile.Read(ref _api);
        if ((options & RecycleBinEmptyOptions.NoConfirmation) == 0 && !api.IsInteractive)
        {
            throw new InvalidOperationException("No user can confirm the deletion in this process. Use RecycleBinEmptyOptions.NoConfirmation.");
        }

        // Windows reports an empty Recycle Bin as an error, so look first.
        if (IsEmpty(rootPath))
        {
            return;
        }

        var result = ComApartment.Run(ApartmentState.STA, () => api.Empty(ownerHandle, rootPath, unchecked((uint)options)));
        if (result < 0 && !ShellCancellation.IsCancelled(result) && !IsEmpty(rootPath))
        {
            throw NativeError.Create(result);
        }
    }

    /// <summary>Decides whether there is surely nothing to delete.</summary>
    /// <param name="rootPath">The root of a drive, or null for all drives.</param>
    /// <returns><see langword="true"/> when Windows reports no items.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static bool IsEmpty(string? rootPath) => TryRead(rootPath, out var info) >= 0 && info.ItemCount == 0;
}
