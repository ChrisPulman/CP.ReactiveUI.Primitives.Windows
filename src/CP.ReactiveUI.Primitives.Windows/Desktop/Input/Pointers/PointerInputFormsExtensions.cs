// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

using System.Windows.Forms;

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Pointers;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Input.Pointers;
#endif

/// <summary>Observes the touch and pen input of Windows Forms controls.</summary>
public static class PointerInputFormsExtensions
{
    /// <summary>The native operations.</summary>
    private static readonly PointerOperations NativeOperations = new(PointerNative.TryGetInfo, PointerNative.TryGetPenInfo, PointerNative.TryGetTouchInfo);

    /// <summary>Provides extension members for <see cref="Control" />.</summary>
    /// <param name="control">The control to observe.</param>
    extension(Control control)
    {
        /// <summary>Observes the fingers and pens on this control. The control still gets its mouse events.</summary>
        /// <returns>
        /// A shared stream on the UI thread, which completes when the control is disposed. It has no initial value, and no value before Windows 8.
        /// </returns>
        /// <exception cref="ArgumentNullException">The control is <see langword="null"/>.</exception>
        /// <exception cref="ObjectDisposedException">The control is disposed.</exception>
        /// <remarks>
        /// Subscribe on the UI thread. Each child control has its own window and gets the messages of the pointers over it, so observe the control
        /// that you draw on. <see cref="PointerAction.Down"/> and <see cref="PointerAction.Up"/> are not always paired. End a stroke also after
        /// <see cref="PointerAction.Leave"/>, <see cref="PointerAction.CaptureLost"/> and <see cref="PointerInput.IsCanceled"/>.
        /// </remarks>
        public IObservable<PointerInput> ObservePointerInput()
        {
            Throw.IfNull(control, nameof(control));
            return new RestartableShare<PointerInput>(control.ObserveWindowMessages().SelectPointerInput(NativeOperations));
        }
    }

    /// <summary>Provides extension members for window messages.</summary>
    /// <param name="messages">The messages, delivered while the window handles them.</param>
    extension(IObservable<WindowMessageInfo> messages)
    {
        /// <summary>Selects the pointer input from the messages of a window.</summary>
        /// <param name="operations">The native operations.</param>
        /// <returns>The pointer input.</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        internal IObservable<PointerInput> SelectPointerInput(PointerOperations operations) =>
            messages.Where(static message => PointerDecoder.IsPointerMessage(message.Message)).Select(message => PointerDecoder.Decode(message, operations));
    }
}
