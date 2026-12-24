// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Clipboard.Internals;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Clipboard.Internals;
#endif
/// <summary>Contains native information to handle the clipboard contents.</summary>
internal sealed class ClipboardNativeInfo : IDisposable
{
    /// <summary>The global memory unlock operation used by this type.</summary>
    private static Func<IntPtr, bool> _globalUnlock = Kernel32Api.GlobalUnlock;

    /// <summary>The global memory size query used by this type.</summary>
    private static Func<IntPtr, int> _globalSize = Kernel32Api.GlobalSize;

    /// <summary>Gets or sets the global clipboard memory handle.</summary>
    internal IntPtr GlobalHandle { get; set; }

    /// <summary>Gets or sets a value indicating whether this instance owns the memory until <see cref="Commit" /> hands it to the clipboard.</summary>
    internal bool NeedsWrite { get; set; }

    /// <summary>Gets or sets the format id which is processed.</summary>
    internal uint FormatId { get; set; }

    /// <summary>Gets or sets the locked clipboard memory pointer.</summary>
    internal IntPtr MemoryPtr { get; set; }

    /// <summary>Gets the size of the clipboard area.</summary>
    internal int Size => _globalSize(GlobalHandle);

    /// <summary>Unlocks the memory, and frees it when it was allocated for writing and not committed.</summary>
    public void Dispose()
    {
        if (GlobalHandle == IntPtr.Zero)
        {
            return;
        }

        Unlock();
        if (!NeedsWrite)
        {
            return;
        }

        GlobalHandle.FreeMemory();
        GlobalHandle = IntPtr.Zero;
    }

    /// <summary>Overrides global memory unlocking for deterministic tests.</summary>
    /// <param name="globalUnlock">The replacement global unlock operation.</param>
    /// <returns>A scope that restores the previous operation.</returns>
    internal static IDisposable OverrideGlobalUnlockForTesting(Func<IntPtr, bool> globalUnlock)
    {
        Throw.IfNull(globalUnlock);
        var previous = _globalUnlock;
        _globalUnlock = globalUnlock;
        return Scope.Create(previous, static previousOperation => _globalUnlock = previousOperation);
    }

    /// <summary>Overrides the global memory size query for deterministic tests.</summary>
    /// <param name="globalSize">The replacement global size query.</param>
    /// <returns>A scope that restores the previous operation.</returns>
    internal static IDisposable OverrideGlobalSizeForTesting(Func<IntPtr, int> globalSize)
    {
        Throw.IfNull(globalSize);
        var previous = _globalSize;
        _globalSize = globalSize;
        return Scope.Create(previous, static previousOperation => _globalSize = previousOperation);
    }

    /// <summary>Places the written memory on the clipboard, which owns the memory from then on.</summary>
    /// <exception cref="Win32Exception">The clipboard rejected the data. This instance still owns the memory.</exception>
    internal void Commit()
    {
        Unlock();
        NativeMethods.SetClipboardDataWithErrorHandling(FormatId, GlobalHandle);
        GlobalHandle = IntPtr.Zero;
    }

    /// <summary>Unlocks the memory when it is locked.</summary>
    private void Unlock()
    {
        if (MemoryPtr == IntPtr.Zero)
        {
            return;
        }

        _ = _globalUnlock(GlobalHandle);
        MemoryPtr = IntPtr.Zero;
    }
}
