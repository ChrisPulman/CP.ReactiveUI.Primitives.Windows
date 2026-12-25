// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
#if REACTIVE_SHIM
using CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Processes;
#else
using CP.ReactiveUI.Primitives.Windows.Desktop.Processes;
#endif

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Taskbar;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Taskbar;
#endif

/// <summary>
/// Reads and sets the Application User Model ID, which decides how the taskbar groups windows, which jump list they have, and which
/// application the user pins. The methods accept calls from every thread.
/// </summary>
public static class AppUserModelId
{
    /// <summary>The largest number of characters of an Application User Model ID.</summary>
    public static readonly int MaximumLength = AppUserModelIdRule.MaximumLength;

    /// <summary>Calls Windows.</summary>
    private static readonly WindowsAppIdentityApi Api = new();

    /// <summary>Gets the ID that this process set.</summary>
    /// <returns>The ID, or <see langword="null" /> when the process did not set one. Windows then derives the ID from the program file.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static string? GetForProcess() => Api.GetProcessId();

    /// <summary>
    /// Sets the ID of this process. Call it at the start, before the first window, jump list and recent document. There is no way back
    /// to a process without an ID. Do not call it in a ClickOnce application, because ClickOnce sets its own ID.
    /// </summary>
    /// <param name="applicationId">The ID in the form Company.Product.SubProduct.Version, without white space.</param>
    /// <exception cref="ArgumentNullException"><paramref name="applicationId"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="applicationId"/> is empty, has white space, or is longer than <see cref="MaximumLength"/>.</exception>
    /// <exception cref="NativeWin32Exception">Windows refused the ID.</exception>
    public static void SetForProcess(string applicationId)
    {
        AppUserModelIdRule.Validate(applicationId, nameof(applicationId));
        NativeError.ThrowIfFailed(Api.SetProcessId(applicationId));
    }

    /// <summary>Gets the ID of a window.</summary>
    /// <param name="windowHandle">The handle of the window.</param>
    /// <returns>The ID, or <see langword="null" /> when the window has none of its own and uses the one of its process.</returns>
    /// <exception cref="NativeWin32Exception">There is no such window, or Windows does not allow the access.</exception>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static string? GetForWindow(IntPtr windowHandle) => WindowIdentityStore.Read(Api, windowHandle);

    /// <summary>
    /// Gives a window its own ID and relaunch information, which replace earlier ones. The ID of a window has priority over the ID of
    /// its process. Call it before the window appears, because the taskbar otherwise shows the window in the wrong group for a moment.
    /// </summary>
    /// <param name="windowHandle">The handle of the window.</param>
    /// <param name="identity">The ID and the relaunch information.</param>
    /// <returns>
    /// An object that removes all of these values from the window. Dispose it before the window closes, because Windows otherwise does not
    /// release the memory. The disposal does not throw, also when the window does not exist any more. It does nothing when a later call
    /// replaced the values.
    /// </returns>
    /// <exception cref="ArgumentNullException"><paramref name="identity"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">
    /// Only one of <see cref="WindowAppIdentity.RelaunchCommand"/> and <see cref="WindowAppIdentity.RelaunchDisplayName"/> is set, or the
    /// relaunch command contains a null character.
    /// </exception>
    /// <exception cref="NativeWin32Exception">There is no such window, or Windows refused a value. The window then has none of the values.</exception>
    public static IDisposable SetForWindow(IntPtr windowHandle, WindowAppIdentity identity)
    {
        Throw.IfNull(identity, nameof(identity));
        if (identity.RelaunchCommand is null != identity.RelaunchDisplayName is null)
        {
            throw new ArgumentException("Windows uses the relaunch command and the relaunch display name only together.", nameof(identity));
        }

        ShellPath.ThrowIfCut(identity.RelaunchCommand, nameof(identity));
        return WindowIdentityStore.Write(Api, windowHandle, identity);
    }
}
