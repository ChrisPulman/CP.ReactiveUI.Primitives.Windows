// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Printing;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Printing;
#endif

/// <summary>Owns an open printer or print server.</summary>
internal sealed class PrinterHandle : SafeHandleZeroOrMinusOneIsInvalid
{
    /// <summary>Initializes a new instance of the <see cref="PrinterHandle"/> class.</summary>
    public PrinterHandle()
        : base(true)
    {
    }

    /// <summary>Closes the handle.</summary>
    /// <returns><see langword="true"/> when the spooler closed the handle.</returns>
    protected override bool ReleaseHandle() => PrinterNativeMethods.NativeMethods.ClosePrinter(handle);
}
