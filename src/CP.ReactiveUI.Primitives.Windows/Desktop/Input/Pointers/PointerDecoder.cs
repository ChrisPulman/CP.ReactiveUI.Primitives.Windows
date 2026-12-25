// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

using global::Windows.Win32.UI.Input.Pointer;

using PInvoke = global::Windows.Win32.PInvoke;
using PointerType = global::Windows.Win32.UI.WindowsAndMessaging.POINTER_INPUT_TYPE;

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Pointers;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Input.Pointers;
#endif

/// <summary>Translates pointer messages.</summary>
internal static class PointerDecoder
{
    /// <summary>The largest native pressure.</summary>
    private const double MaximumPressure = 1024D;

    /// <summary>The number of bits in a word.</summary>
    private const int WordBits = 16;

    /// <summary>Checks whether a message belongs to a pointer.</summary>
    /// <param name="message">The message.</param>
    /// <returns><see langword="true"/> for a pointer message.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static bool IsPointerMessage(WindowsMessages message) => GetAction(message) is not null;

    /// <summary>Translates a pointer message on the thread that handles it.</summary>
    /// <param name="message">The window message.</param>
    /// <param name="operations">The native operations.</param>
    /// <returns>The input.</returns>
    internal static PointerInput Decode(WindowMessageInfo message, PointerOperations operations)
    {
        var action = GetAction(message.Message).GetValueOrDefault();
        var pointerId = (uint)unchecked((ushort)message.WordParam);
        if (!operations.GetInfo(pointerId, out var information))
        {
            return FromMessage(message, pointerId, action);
        }

        var input = FromInformation(information, pointerId, action);
        return information.pointerType switch
        {
            PointerType.PT_PEN when operations.GetPenInfo(pointerId, out var pen) => AddPen(input, pen),
            PointerType.PT_TOUCH when operations.GetTouchInfo(pointerId, out var touch) => AddTouch(input, touch),
            _ => input,
        };
    }

    /// <summary>Gets the action of a pointer message.</summary>
    /// <param name="message">The message.</param>
    /// <returns>The action, or <see langword="null"/> for another message.</returns>
    private static PointerAction? GetAction(WindowsMessages message) => message switch
    {
        WindowsMessages.WM_POINTERUPDATE => PointerAction.Update,
        WindowsMessages.WM_POINTERDOWN => PointerAction.Down,
        WindowsMessages.WM_POINTERUP => PointerAction.Up,
        WindowsMessages.WM_POINTERENTER => PointerAction.Enter,
        WindowsMessages.WM_POINTERLEAVE => PointerAction.Leave,
        WindowsMessages.WM_POINTERCAPTURECHANGED => PointerAction.CaptureLost,
        _ => null,
    };

    /// <summary>Creates the input from the parameters of the message, for a pointer that Windows does not know any more.</summary>
    /// <param name="message">The message.</param>
    /// <param name="pointerId">The pointer identifier.</param>
    /// <param name="action">The action.</param>
    /// <returns>The input.</returns>
    private static PointerInput FromMessage(WindowMessageInfo message, uint pointerId, PointerAction action)
    {
        var flags = (POINTER_FLAGS)unchecked((ushort)(message.WordParam >> WordBits));
        return AddFlags(
            new()
            {
                PointerId = pointerId,
                Action = action,
                Position = action == PointerAction.CaptureLost ? default : new(unchecked((short)message.LongParam), unchecked((short)(message.LongParam >> WordBits))),
                Timestamp = TimeProvider.System.GetLocalNow(),
            },
            flags);
    }

    /// <summary>Creates the input from the information that all pointers have.</summary>
    /// <param name="information">The information.</param>
    /// <param name="pointerId">The pointer identifier.</param>
    /// <param name="action">The action.</param>
    /// <returns>The input.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static PointerInput FromInformation(POINTER_INFO information, uint pointerId, PointerAction action) =>
        AddFlags(
            new()
            {
                PointerId = pointerId,
                Action = action,
                Device = (PointerDeviceKind)information.pointerType,
                Position = new(information.ptPixelLocation.X, information.ptPixelLocation.Y),
                Timestamp = GetTime(information.dwTime),
            },
            information.pointerFlags);

    /// <summary>Gets the local time of a time stamp. Windows can report zero instead of the time of the message.</summary>
    /// <param name="timeStamp">The time stamp of the pointer, or zero.</param>
    /// <returns>The time of the input, or the current time without a time stamp.</returns>
    private static DateTimeOffset GetTime(uint timeStamp) =>
        timeStamp == 0U ? TimeProvider.System.GetLocalNow() : NativeEventTime.GetEventTime(TimeProvider.System, timeStamp, NativeEventTime.TickCount);

    /// <summary>Adds the pointer flags.</summary>
    /// <param name="input">The input.</param>
    /// <param name="flags">The native flags.</param>
    /// <returns>The input with the flags.</returns>
    private static PointerInput AddFlags(PointerInput input, POINTER_FLAGS flags) => input with
    {
        IsInContact = (flags & POINTER_FLAGS.POINTER_FLAG_INCONTACT) != 0,
        IsPrimary = (flags & POINTER_FLAGS.POINTER_FLAG_PRIMARY) != 0,
        IsConfident = (flags & POINTER_FLAGS.POINTER_FLAG_CONFIDENCE) != 0,
        IsCanceled = (flags & POINTER_FLAGS.POINTER_FLAG_CANCELED) != 0,
    };

    /// <summary>Adds the information of a pen.</summary>
    /// <param name="input">The input.</param>
    /// <param name="pen">The native information.</param>
    /// <returns>The input with the pen information.</returns>
    private static PointerInput AddPen(PointerInput input, POINTER_PEN_INFO pen) => input with
    {
        Pressure = (pen.penMask & PInvoke.PEN_MASK_PRESSURE) != 0 ? pen.pressure / MaximumPressure : null,
        Rotation = (pen.penMask & PInvoke.PEN_MASK_ROTATION) != 0 ? (int)pen.rotation : null,
        TiltX = (pen.penMask & PInvoke.PEN_MASK_TILT_X) != 0 ? pen.tiltX : null,
        TiltY = (pen.penMask & PInvoke.PEN_MASK_TILT_Y) != 0 ? pen.tiltY : null,
        PenButtons = (PenButtons)pen.penFlags,
    };

    /// <summary>Adds the information of a touch contact.</summary>
    /// <param name="input">The input.</param>
    /// <param name="touch">The native information.</param>
    /// <returns>The input with the touch information.</returns>
    private static PointerInput AddTouch(PointerInput input, POINTER_TOUCH_INFO touch) => input with
    {
        Pressure = (touch.touchMask & PInvoke.TOUCH_MASK_PRESSURE) != 0 ? touch.pressure / MaximumPressure : null,
        Rotation = (touch.touchMask & PInvoke.TOUCH_MASK_ORIENTATION) != 0 ? (int)touch.orientation : null,
        ContactArea = (touch.touchMask & PInvoke.TOUCH_MASK_CONTACTAREA) != 0
            ? new NativeRect(new NativePoint(touch.rcContact.left, touch.rcContact.top), new NativePoint(touch.rcContact.right, touch.rcContact.bottom))
            : null,
    };
}
