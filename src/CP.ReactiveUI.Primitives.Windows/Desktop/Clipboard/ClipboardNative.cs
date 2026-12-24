// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Clipboard;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Clipboard;
#endif
/// <summary>Provides low level access to the Windows clipboard.</summary>
public static class ClipboardNative
{
    /// <summary>The global clipboard lock provider.</summary>
    private static readonly ClipboardSemaphore ClipboardLockProvider = new();

    /// <summary>Writes the diagnostics of this type.</summary>
    private static readonly HostLogger Log = new(typeof(ClipboardNative));

    /// <summary>The shared clipboard update stream.</summary>
    private static readonly SharedClipboardStream<ClipboardUpdateInformation> UpdateStream = new(ObserveUpdates);

    /// <summary>The shared render-format request stream.</summary>
    private static readonly SharedClipboardStream<ClipboardRenderFormatRequest> RenderRequestStream = new(ObserveRenderRequests);

    /// <summary>Native clipboard operations used by this type.</summary>
    private static ClipboardNativeOperations _operations = new(
        NativeMethods.GetClipboardOwner,
        NativeMethods.GetClipboardSequenceNumber,
        NativeMethods.IsClipboardFormatAvailable);

    /// <summary>The last observed clipboard sequence number.</summary>
    private static uint _previousSequence;

    /// <summary>
    /// Gets an observable that publishes the current clipboard contents, and publishes them again after every change.
    /// An update is skipped while another application keeps the clipboard open.
    /// Best to use SubscribeOn with the UI SynchronizationContext.
    /// </summary>
    public static IObservable<ClipboardUpdateInformation> ClipboardUpdateEvents => UpdateStream;

    /// <summary>
    /// Gets an observable that can be subscribed to be informed if a certain clipboard format is requested.
    /// Best to use SubscribeOn with the UI SynchronizationContext.
    /// </summary>
    public static IObservable<ClipboardRenderFormatRequest> ClipboardRenderFormatRequests => RenderRequestStream;

    /// <summary>Gets whether the clipboard currently has an owner window.</summary>
    public static bool HasOwner => _operations.GetOwner() != IntPtr.Zero;

    /// <summary>
    /// Gets the current clipboard sequence number via GetClipboardSequenceNumber.
    /// This returns 0 if there is no WINSTA_ACCESSCLIPBOARD.
    /// </summary>
    public static uint SequenceNumber => _operations.GetSequenceNumber();

    /// <summary>Get access, a global lock, to the clipboard.</summary>
    /// <returns>IClipboard, which will unlock when Dispose is called.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static IClipboardAccessToken Access() => ClipboardLockProvider.Lock();

    /// <summary>Get access, a global lock, to the clipboard.</summary>
    /// <param name="windowHandle">IntPtr with the windows handle.</param>
    /// <returns>IClipboard, which will unlock when Dispose is called.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static IClipboardAccessToken Access(IntPtr windowHandle) => ClipboardLockProvider.Lock(windowHandle);

    /// <summary>Get access, a global lock, to the clipboard.</summary>
    /// <param name="windowHandle">IntPtr with the windows handle.</param>
    /// <param name="retries">int with the amount of lock attempts are made.</param>
    /// <returns>IClipboard, which will unlock when Dispose is called.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static IClipboardAccessToken Access(IntPtr windowHandle, int retries) => ClipboardLockProvider.Lock(windowHandle, retries);

    /// <summary>Get access, a global lock, to the clipboard.</summary>
    /// <param name="windowHandle">IntPtr with the windows handle.</param>
    /// <param name="retries">int with the amount of lock attempts are made.</param>
    /// <param name="retryInterval">Timespan between retries.</param>
    /// <returns>IClipboard, which will unlock when Dispose is called.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static IClipboardAccessToken Access(IntPtr windowHandle, int retries, TimeSpan retryInterval) => ClipboardLockProvider.Lock(windowHandle, retries, retryInterval);

    /// <summary>Get access, a global lock, to the clipboard.</summary>
    /// <param name="windowHandle">IntPtr with the windows handle.</param>
    /// <param name="retries">int with the amount of lock attempts are made.</param>
    /// <param name="retryInterval">Timespan between retries.</param>
    /// <param name="timeout">Timeout for getting the lock.</param>
    /// <returns>IClipboard, which will unlock when Dispose is called.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static IClipboardAccessToken Access(
        IntPtr windowHandle,
        int retries,
        TimeSpan retryInterval,
        TimeSpan timeout) =>
        ClipboardLockProvider.Lock(windowHandle, retries, retryInterval, timeout);

    /// <summary>Get access, a global lock, to the clipboard.</summary>
    /// <returns>IClipboard in a Task, which will unlock when Dispose is called.</returns>
    /// <remarks>The call blocks while it waits, because the thread that opens the clipboard must also close it.</remarks>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ValueTask<IClipboardAccessToken> AccessAsync() => ClipboardLockProvider.LockAsync();

    /// <summary>Get access, a global lock, to the clipboard.</summary>
    /// <param name="cancellationToken">Ends the wait for the clipboard.</param>
    /// <returns>IClipboard in a Task, which will unlock when Dispose is called.</returns>
    /// <remarks>The call blocks while it waits, because the thread that opens the clipboard must also close it.</remarks>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ValueTask<IClipboardAccessToken> AccessAsync(CancellationToken cancellationToken) => ClipboardLockProvider.LockAsync(cancellationToken);

    /// <summary>Get access, a global lock, to the clipboard.</summary>
    /// <param name="windowHandle">IntPtr with the windows handle.</param>
    /// <returns>IClipboard in a Task, which will unlock when Dispose is called.</returns>
    /// <remarks>The call blocks while it waits, because the thread that opens the clipboard must also close it.</remarks>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ValueTask<IClipboardAccessToken> AccessAsync(IntPtr windowHandle) => ClipboardLockProvider.LockAsync(windowHandle);

    /// <summary>Get access, a global lock, to the clipboard.</summary>
    /// <param name="windowHandle">IntPtr with the windows handle.</param>
    /// <param name="retries">int with the amount of lock attempts are made.</param>
    /// <returns>IClipboard in a Task, which will unlock when Dispose is called.</returns>
    /// <remarks>The call blocks while it waits, because the thread that opens the clipboard must also close it.</remarks>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ValueTask<IClipboardAccessToken> AccessAsync(IntPtr windowHandle, int retries) => ClipboardLockProvider.LockAsync(windowHandle, retries);

    /// <summary>Get access, a global lock, to the clipboard.</summary>
    /// <param name="windowHandle">IntPtr with the windows handle.</param>
    /// <param name="retries">int with the amount of lock attempts are made.</param>
    /// <param name="retryInterval">Timespan between retries.</param>
    /// <returns>IClipboard in a Task, which will unlock when Dispose is called.</returns>
    /// <remarks>The call blocks while it waits, because the thread that opens the clipboard must also close it.</remarks>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ValueTask<IClipboardAccessToken> AccessAsync(IntPtr windowHandle, int retries, TimeSpan retryInterval) => ClipboardLockProvider.LockAsync(windowHandle, retries, retryInterval);

    /// <summary>Get access, a global lock, to the clipboard.</summary>
    /// <param name="windowHandle">IntPtr with the windows handle.</param>
    /// <param name="retries">int with the amount of lock attempts are made.</param>
    /// <param name="retryInterval">Timespan between retries.</param>
    /// <param name="timeout">Timespan to wait for a lock.</param>
    /// <returns>IClipboard in a Task, which will unlock when Dispose is called.</returns>
    /// <remarks>The call blocks while it waits, because the thread that opens the clipboard must also close it.</remarks>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ValueTask<IClipboardAccessToken> AccessAsync(
        IntPtr windowHandle,
        int retries,
        TimeSpan retryInterval,
        TimeSpan timeout) =>
        ClipboardLockProvider.LockAsync(windowHandle, retries, retryInterval, timeout);

    /// <summary>Get access, a global lock, to the clipboard.</summary>
    /// <param name="windowHandle">IntPtr with the windows handle.</param>
    /// <param name="retries">int with the amount of lock attempts are made.</param>
    /// <param name="retryInterval">Timespan between retries.</param>
    /// <param name="timeout">Timespan to wait for a lock.</param>
    /// <param name="cancellationToken">Ends the wait for the clipboard.</param>
    /// <returns>IClipboard in a Task, which will unlock when Dispose is called.</returns>
    /// <remarks>The call blocks while it waits, because the thread that opens the clipboard must also close it.</remarks>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static ValueTask<IClipboardAccessToken> AccessAsync(
        IntPtr windowHandle,
        int retries,
        TimeSpan retryInterval,
        TimeSpan timeout,
        CancellationToken cancellationToken) =>
        ClipboardLockProvider.LockAsync(windowHandle, retries, retryInterval, timeout, cancellationToken);

    /// <summary>Test if the specified format is available on the clipboard.</summary>
    /// <param name="formatId">uint.</param>
    /// <returns>bool.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool HasFormat(uint formatId) => _operations.IsFormatAvailable(formatId);

    /// <summary>Test if the specified format is available on the clipboard.</summary>
    /// <param name="format">string.</param>
    /// <returns>bool.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool HasFormat(string format) => _operations.IsFormatAvailable(ClipboardFormatExtensions.MapFormatToId(format));

    /// <summary>Overrides native clipboard operations for deterministic tests.</summary>
    /// <param name="getOwner">The replacement owner query.</param>
    /// <param name="getSequenceNumber">The replacement sequence-number query.</param>
    /// <param name="isFormatAvailable">The replacement format availability query.</param>
    /// <returns>A scope that restores the previous operations.</returns>
    internal static IDisposable OverrideOperationsForTesting(Func<IntPtr> getOwner, Func<uint> getSequenceNumber, Func<uint, bool> isFormatAvailable)
    {
        Throw.IfNull(getOwner);
        Throw.IfNull(getSequenceNumber);
        Throw.IfNull(isFormatAvailable);
        var operations = _operations;
        _operations = new(getOwner, getSequenceNumber, isFormatAvailable);
        return Scope.Create(operations, static previous => _operations = previous);
    }

    /// <summary>Resets cached clipboard observables for deterministic tests.</summary>
    internal static void ResetObservablesForTesting()
    {
        UpdateStream.Reset();
        RenderRequestStream.Reset();
        _previousSequence = 0U;
    }

    /// <summary>Creates a render-format request from a clipboard window message for deterministic coverage tests.</summary>
    /// <param name="message">The source window message.</param>
    /// <returns>The render-format request.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static ClipboardRenderFormatRequest CreateRenderFormatRequestForTesting(WindowMessage message) =>
        CreateRenderFormatRequest(message);

    /// <summary>Observes the clipboard changes that the shared message window reports.</summary>
    /// <param name="observer">The observer that receives the clipboard contents.</param>
    /// <returns>The subscription to the shared message window.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static IDisposable ObserveUpdates(IObserver<ClipboardUpdateInformation> observer) =>
        SharedMessageWindow.ObserveWindowMessages(
            hwnd => StartListening(observer, (nint)hwnd),
            static hwnd => _ = NativeMethods.RemoveClipboardFormatListener((nint)hwnd))
        .Where(static message => message.Msg == WindowsMessages.WM_CLIPBOARDUPDATE)
        .Subscribe(message => PublishChange(observer, (nint)message.Hwnd), observer.OnError, observer.OnCompleted);

    /// <summary>Observes the clipboard render messages that the shared message window receives.</summary>
    /// <param name="observer">The observer that receives the requests.</param>
    /// <returns>The subscription to the shared message window.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static IDisposable ObserveRenderRequests(IObserver<ClipboardRenderFormatRequest> observer) =>
        SharedMessageWindow.ObserveWindowMessages()
        .Where(static message =>
            message.Msg is WindowsMessages.WM_RENDERALLFORMATS
                or WindowsMessages.WM_RENDERFORMAT
                or WindowsMessages.WM_DESTROYCLIPBOARD)
        .Subscribe(
            message => observer.OnNext(CreateRenderFormatRequest(message)),
            observer.OnError,
            observer.OnCompleted);

    /// <summary>Registers a window for clipboard changes and publishes the current contents.</summary>
    /// <param name="observer">The observer that receives the clipboard contents.</param>
    /// <param name="windowHandle">The window that receives the clipboard messages.</param>
    private static void StartListening(IObserver<ClipboardUpdateInformation> observer, IntPtr windowHandle)
    {
        if (!NativeMethods.AddClipboardFormatListener(windowHandle))
        {
            observer.OnError(new Win32Exception(Marshal.GetLastWin32Error()));
            return;
        }

        var information = ReadContents(observer, windowHandle);
        if (information is not null)
        {
            observer.OnNext(information);
        }
    }

    /// <summary>Publishes the clipboard contents when they changed since the last published change.</summary>
    /// <param name="observer">The observer that receives the clipboard contents.</param>
    /// <param name="windowHandle">The window that received the clipboard message.</param>
    private static void PublishChange(IObserver<ClipboardUpdateInformation> observer, IntPtr windowHandle)
    {
        var information = ReadContents(observer, windowHandle);
        if (information is null || information.Id <= _previousSequence)
        {
            return;
        }

        _previousSequence = information.Id;
        observer.OnNext(information);
    }

    /// <summary>Reads the clipboard contents without throwing into the window procedure.</summary>
    /// <param name="observer">The observer that receives a failure.</param>
    /// <param name="windowHandle">The window that opens the clipboard.</param>
    /// <returns>The clipboard contents, or <see langword="null" /> when the clipboard is in use or cannot be read.</returns>
    private static ClipboardUpdateInformation ReadContents(IObserver<ClipboardUpdateInformation> observer, IntPtr windowHandle)
    {
        try
        {
            return ClipboardUpdateInformation.Create(windowHandle);
        }
        catch (ClipboardAccessDeniedException exception)
        {
            Log.ClipboardUpdateSkipped(exception);
        }
        catch (Exception exception)
        {
            observer.OnError(exception);
        }

        return null;
    }

    /// <summary>Creates a render-format request from a clipboard window message.</summary>
    /// <param name="message">The source window message.</param>
    /// <returns>The render-format request.</returns>
    /// <exception cref="InvalidOperationException">The message is not a supported clipboard render message.</exception>
    private static ClipboardRenderFormatRequest CreateRenderFormatRequest(WindowMessage message) =>
        message.Msg switch
        {
            WindowsMessages.WM_RENDERALLFORMATS => new ClipboardRenderFormatRequest { AccessToken = Access() },
            WindowsMessages.WM_RENDERFORMAT => new ClipboardRenderFormatRequest
            {
                RequestedFormatId = checked((uint)message.WParam),
                AccessToken = new ClipboardAccessToken { CanAccess = true, IsLockTimeout = true },
            },
            WindowsMessages.WM_DESTROYCLIPBOARD => new ClipboardRenderFormatRequest { IsDestroyClipboard = true },
            _ => throw new InvalidOperationException($"Unsupported clipboard message {message.Msg}."),
        };

    /// <summary>Composes native clipboard operations without invoking them during construction.</summary>
    /// <param name="getOwner">The owner query.</param>
    /// <param name="getSequenceNumber">The sequence-number query.</param>
    /// <param name="isFormatAvailable">The format availability query.</param>
    private sealed class ClipboardNativeOperations(
        Func<IntPtr> getOwner,
        Func<uint> getSequenceNumber,
        Func<uint, bool> isFormatAvailable)
    {
        /// <summary>Gets the current clipboard owner handle.</summary>
        /// <returns>The owner handle.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public IntPtr GetOwner() => getOwner();

        /// <summary>Gets the current clipboard sequence number.</summary>
        /// <returns>The sequence number.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public uint GetSequenceNumber() => getSequenceNumber();

        /// <summary>Determines whether a clipboard format is available.</summary>
        /// <param name="formatId">The clipboard format identifier.</param>
        /// <returns><see langword="true" /> when the format is available.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool IsFormatAvailable(uint formatId) => isFormatAvailable(formatId);
    }
}
