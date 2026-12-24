// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Printing;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Printing;
#endif

/// <summary>Owns a change notification of the spooler.</summary>
internal sealed class PrinterChangeHandle : SafeHandleZeroOrMinusOneIsInvalid
{
    /// <summary>Initializes a new instance of the <see cref="PrinterChangeHandle"/> class.</summary>
    public PrinterChangeHandle()
        : base(true)
    {
    }

    /// <summary>Creates a handle that waits for the notification, but does not own it: CloseHandle is wrong for it.</summary>
    /// <returns>The handle. It must be disposed before this object.</returns>
    internal SafeWaitHandle CreateWaitHandle() => new(handle, ownsHandle: false);

    /// <summary>Closes the handle.</summary>
    /// <returns><see langword="true"/> when the spooler closed the handle.</returns>
    protected override bool ReleaseHandle() => PrinterNativeMethods.NativeMethods.FindClosePrinterChangeNotification(handle);
}
