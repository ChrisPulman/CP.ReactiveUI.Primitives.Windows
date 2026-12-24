// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Forms;

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Display.Dpi.Forms;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Display.Dpi.Forms;
#endif
/// <summary>Composes DPI-aware behavior onto an existing form.</summary>
/// <remarks>
/// The thread uses a per-monitor DPI awareness context only while this class creates the handle. Windows Forms on .NET creates every
/// handle of a form in the context that the thread had when the form was constructed, also when the form recreates its handle, so
/// construct the form inside <see cref="NativeDpiMethods.DefaultScopedThreadDpiAwarenessContext" />. Windows Forms on .NET Framework
/// can use the context that the thread has when it creates a handle, so also change properties that recreate the handle, such as
/// <see cref="Form.ShowInTaskbar" />, inside that scope.
/// </remarks>
[System.Diagnostics.DebuggerDisplay("Disposed = {_disposed}")]
public sealed class DpiAwareFormBehavior : IDisposable
{
    /// <summary>Creates the form handle inside the requested DPI awareness context.</summary>
    private readonly FormHandleCreator _handleCreator;

    /// <summary>Tracks whether the behavior has been disposed.</summary>
    private int _disposed;

    /// <summary>Initializes a new instance of the <see cref="T:CP.ReactiveUI.Primitives.Windows.Desktop.Display.Dpi.Forms.DpiAwareFormBehavior" /> class.</summary>
    /// <param name="form">The form to attach DPI-aware behavior to.</param>
    public DpiAwareFormBehavior(Form form)
    {
        _handleCreator = new(form, DpiAwarenessContext.PerMonitorAwareV2, DpiAwarenessContext.PerMonitorAware);
        DpiHandler = new(needsListenerWorkaround: true, changesThreadContext: false);
        DpiHandler.MessageHandler = new FormDpiConnection(form, DpiHandler, static control => control.ObserveWindowMessages(), scalesNonClientArea: true);
        EnsureHandleCreated();
    }

    /// <summary>Gets the DpiHandler used for this form. It ends when the form or this behavior is disposed.</summary>
    public DpiHandler DpiHandler { get; }

    /// <inheritdoc />
    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0)
        {
            return;
        }

        DpiHandler.Dispose();
    }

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
