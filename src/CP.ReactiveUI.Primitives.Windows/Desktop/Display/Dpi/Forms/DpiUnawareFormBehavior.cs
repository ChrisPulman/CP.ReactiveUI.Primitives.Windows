// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Forms;

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Display.Dpi.Forms;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Display.Dpi.Forms;
#endif
/// <summary>Composes DPI-unaware behavior onto an existing form.</summary>
/// <remarks>
/// The thread uses the unaware context only while this class creates the handle. Windows Forms on .NET creates every handle of a form
/// in the context that the thread had when the form was constructed, also when the form recreates its handle, so construct the form
/// inside <see cref="NativeDpiMethods.ScopedThreadDpiAwarenessContext(DpiAwarenessContext)" />. Windows Forms on .NET Framework can
/// use the context that the thread has when it creates a handle, so also change properties that recreate the handle, such as
/// <see cref="Form.ShowInTaskbar" />, inside that scope.
/// </remarks>
[System.Diagnostics.DebuggerDisplay("Disposed = {_disposed}")]
public sealed class DpiUnawareFormBehavior : IDisposable
{
    /// <summary>Creates the form handle inside the requested DPI awareness context.</summary>
    private readonly FormHandleCreator _handleCreator;

    /// <summary>Tracks whether the behavior has been disposed.</summary>
    private int _disposed;

    /// <summary>Initializes a new instance of the <see cref="T:CP.ReactiveUI.Primitives.Windows.Desktop.Display.Dpi.Forms.DpiUnawareFormBehavior" /> class.</summary>
    /// <param name="form">The form to attach DPI-unaware behavior to.</param>
    public DpiUnawareFormBehavior(Form form)
    {
        _handleCreator = new(form, DpiAwarenessContext.Unaware);
        EnsureHandleCreated();
    }

    /// <inheritdoc />
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    public void Dispose() => Volatile.Write(ref _disposed, 1);

    /// <summary>Creates the form handle inside the configured DPI awareness context when needed.</summary>
    public void EnsureHandleCreated()
    {
        ThrowIfDisposed();
        _handleCreator.EnsureHandleCreated();
    }

    /// <summary>Throws when this behavior has been disposed.</summary>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    private void ThrowIfDisposed() => Throw.IfDisposed(Volatile.Read(ref _disposed) != 0, this);
}
