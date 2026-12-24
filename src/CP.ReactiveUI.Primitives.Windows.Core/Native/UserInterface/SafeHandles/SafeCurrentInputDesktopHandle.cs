// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#if NETFRAMEWORK
using System.Security.Permissions;
#endif

namespace CP.ReactiveUI.Primitives.Windows.Native.UserInterface.SafeHandles;

/// <summary>
/// Opens the current input desktop and assigns the calling thread to it. Dispose must be called on the thread which created the handle:
/// it assigns that thread to its previous desktop again, because Windows does not close a desktop which a thread still uses.
/// </summary>
[System.Diagnostics.DebuggerDisplay("SafeCurrentInputDesktopHandle: {_closeDesktop}")]
public class SafeCurrentInputDesktopHandle : SafeHandleZeroOrMinusOneIsInvalid
{
    /// <summary>Stores the log value.</summary>
    private static readonly HostLogger Log = new(typeof(SafeCurrentInputDesktopHandle));

    /// <summary>Stores the operations used by the public constructor.</summary>
    private static InputDesktopOperations _defaultOperations = new(
        static () => User32Api.OpenInputDesktop(
            0U,
            inherit: true,
            DesktopAccessRight.GENERIC_ALL),
        User32Api.GetCurrentThreadDesktop,
        User32Api.SetThreadDesktop,
        User32Api.CloseDesktop);

    /// <summary>Assigns the current thread to a desktop.</summary>
    private readonly Func<IntPtr, bool> _setThreadDesktop;

    /// <summary>Closes a desktop handle.</summary>
    private readonly Func<IntPtr, bool> _closeDesktop;

    /// <summary>The managed identifier of the thread which created this handle.</summary>
    private readonly int _threadId = Environment.CurrentManagedThreadId;

    /// <summary>The desktop to assign to the creating thread on dispose, or zero when there is nothing to restore. It is not owned by this handle.</summary>
    private IntPtr _previousDesktop;

    /// <summary>Initializes a new instance of the <see cref="T:CP.ReactiveUI.Primitives.Windows.Native.UserInterface.SafeHandles.SafeCurrentInputDesktopHandle" /> class.</summary>
    public SafeCurrentInputDesktopHandle()
        : this(Volatile.Read(ref _defaultOperations)) { }

    /// <summary>
    /// Initializes a new instance of the <see cref="T:CP.ReactiveUI.Primitives.Windows.Native.UserInterface.SafeHandles.SafeCurrentInputDesktopHandle" /> class
    /// using composed desktop operations. This handle does not assign the thread to its previous desktop on dispose.
    /// </summary>
    /// <param name="openInputDesktop">Opens the current input desktop.</param>
    /// <param name="setThreadDesktop">Assigns the current thread to a desktop.</param>
    /// <param name="closeDesktop">Closes a desktop handle.</param>
    protected SafeCurrentInputDesktopHandle(
        Func<IntPtr> openInputDesktop,
        Func<IntPtr, bool> setThreadDesktop,
        Func<IntPtr, bool> closeDesktop)
        : this(openInputDesktop, static () => IntPtr.Zero, setThreadDesktop, closeDesktop) { }

    /// <summary>Initializes a new instance of the <see cref="SafeCurrentInputDesktopHandle"/> class.</summary>
    /// <param name="operations">The operations used to open, switch, and close the desktop.</param>
    private SafeCurrentInputDesktopHandle(InputDesktopOperations operations)
        : this(operations.OpenInputDesktop, operations.GetThreadDesktop, operations.SetThreadDesktop, operations.CloseDesktop) { }

    /// <summary>Initializes a new instance of the <see cref="SafeCurrentInputDesktopHandle"/> class.</summary>
    /// <param name="openInputDesktop">Opens the current input desktop.</param>
    /// <param name="getThreadDesktop">Gets the desktop of the current thread, or zero when it must not be restored.</param>
    /// <param name="setThreadDesktop">Assigns the current thread to a desktop.</param>
    /// <param name="closeDesktop">Closes a desktop handle.</param>
    private SafeCurrentInputDesktopHandle(
        Func<IntPtr> openInputDesktop,
        Func<IntPtr> getThreadDesktop,
        Func<IntPtr, bool> setThreadDesktop,
        Func<IntPtr, bool> closeDesktop)
        : base(ownsHandle: true)
    {
        Throw.IfNull(openInputDesktop);
        Throw.IfNull(setThreadDesktop);
        Throw.IfNull(closeDesktop);
        _setThreadDesktop = setThreadDesktop;
        _closeDesktop = closeDesktop;
        var desktopHandle = openInputDesktop();
        if (desktopHandle != IntPtr.Zero)
        {
            SetHandle(desktopHandle);
            var previousDesktop = getThreadDesktop();
            if (setThreadDesktop(desktopHandle))
            {
                _previousDesktop = previousDesktop;
                Log.DesktopSwitched(desktopHandle);
                return;
            }

            Log.DesktopSwitchFailed(User32Api.CreateWin32Exception("SetThreadDesktop"), desktopHandle);
        }
        else
        {
            Log.DesktopOpenFailed(User32Api.CreateWin32Exception("OpenInputDesktop"));
        }
    }

    /// <summary>Atomically overrides public-constructor operations for deterministic tests. The previous thread desktop is not known.</summary>
    /// <param name="openInputDesktop">Opens the current input desktop.</param>
    /// <param name="setThreadDesktop">Assigns the current thread to a desktop.</param>
    /// <param name="closeDesktop">Closes a desktop handle.</param>
    /// <returns>A scope that restores the previous operations.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static IDisposable OverrideDefaultOperationsForTesting(
        Func<IntPtr> openInputDesktop,
        Func<IntPtr, bool> setThreadDesktop,
        Func<IntPtr, bool> closeDesktop) =>
        OverrideDefaultOperationsForTesting(openInputDesktop, static () => IntPtr.Zero, setThreadDesktop, closeDesktop);

    /// <summary>Atomically overrides public-constructor operations for deterministic tests.</summary>
    /// <param name="openInputDesktop">Opens the current input desktop.</param>
    /// <param name="getThreadDesktop">Gets the desktop of the current thread.</param>
    /// <param name="setThreadDesktop">Assigns the current thread to a desktop.</param>
    /// <param name="closeDesktop">Closes a desktop handle.</param>
    /// <returns>A scope that restores the previous operations.</returns>
    internal static IDisposable OverrideDefaultOperationsForTesting(
        Func<IntPtr> openInputDesktop,
        Func<IntPtr> getThreadDesktop,
        Func<IntPtr, bool> setThreadDesktop,
        Func<IntPtr, bool> closeDesktop)
    {
        Throw.IfNull(openInputDesktop);
        Throw.IfNull(getThreadDesktop);
        Throw.IfNull(setThreadDesktop);
        Throw.IfNull(closeDesktop);
        var previous = Interlocked.Exchange(
            ref _defaultOperations,
            new(openInputDesktop, getThreadDesktop, setThreadDesktop, closeDesktop));
        return Scope.Create(previous, static value => Volatile.Write(ref _defaultOperations, value));
    }

    /// <inheritdoc />
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            RestorePreviousDesktop();
        }

        base.Dispose(disposing);
    }

    /// <summary>Close the desktop.</summary>
    /// <returns>True if this succeeded.</returns>
#if NETFRAMEWORK
    [SecurityPermission(SecurityAction.LinkDemand, UnmanagedCode = true)]
#endif
    protected override bool ReleaseHandle() => _closeDesktop(handle);

    /// <summary>Assigns the creating thread to its previous desktop. Does nothing on another thread or when there is nothing to restore.</summary>
    private void RestorePreviousDesktop()
    {
        if (_previousDesktop == IntPtr.Zero || Environment.CurrentManagedThreadId != _threadId)
        {
            return;
        }

        var previousDesktop = _previousDesktop;
        _previousDesktop = IntPtr.Zero;
        if (_setThreadDesktop(previousDesktop))
        {
            Log.DesktopSwitched(previousDesktop);
            return;
        }

        Log.DesktopSwitchFailed(User32Api.CreateWin32Exception("SetThreadDesktop"), previousDesktop);
    }

    /// <summary>Groups operations used to manage the current input desktop.</summary>
    private sealed class InputDesktopOperations
    {
        /// <summary>Initializes a new instance of the <see cref="InputDesktopOperations"/> class.</summary>
        /// <param name="openInputDesktop">Opens the current input desktop.</param>
        /// <param name="getThreadDesktop">Gets the desktop of the current thread.</param>
        /// <param name="setThreadDesktop">Assigns the current thread to a desktop.</param>
        /// <param name="closeDesktop">Closes a desktop handle.</param>
        internal InputDesktopOperations(
            Func<IntPtr> openInputDesktop,
            Func<IntPtr> getThreadDesktop,
            Func<IntPtr, bool> setThreadDesktop,
            Func<IntPtr, bool> closeDesktop)
        {
            OpenInputDesktop = openInputDesktop;
            GetThreadDesktop = getThreadDesktop;
            SetThreadDesktop = setThreadDesktop;
            CloseDesktop = closeDesktop;
        }

        /// <summary>Gets the desktop-opening operation.</summary>
        internal Func<IntPtr> OpenInputDesktop { get; }

        /// <summary>Gets the operation which returns the desktop of the current thread.</summary>
        internal Func<IntPtr> GetThreadDesktop { get; }

        /// <summary>Gets the thread-desktop operation.</summary>
        internal Func<IntPtr, bool> SetThreadDesktop { get; }

        /// <summary>Gets the desktop-closing operation.</summary>
        internal Func<IntPtr, bool> CloseDesktop { get; }
    }
}
