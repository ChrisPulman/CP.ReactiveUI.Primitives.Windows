// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable

using TUnit.Assertions.Enums;
using Windows.Win32.UI.Input.Pointer;
using PInvoke = Windows.Win32.PInvoke;
using PointerType = Windows.Win32.UI.WindowsAndMessaging.POINTER_INPUT_TYPE;
#if REACTIVE_TEST_SHIM
using CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Input.Pointers;
#else
using CP.ReactiveUI.Primitives.Windows.Desktop.Input.Pointers;
#endif

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Checks the translation of pointer messages.</summary>
public sealed class PointerDecoderTests
{
    /// <summary>The identifier of the pointer.</summary>
    private const uint PointerId = 7U;

    /// <summary>The window of the messages.</summary>
    private const long Window = 0x1234;

    /// <summary>The largest native pressure.</summary>
    private const uint FullPressure = 1024U;

    /// <summary>Checks that a pen reports pressure, rotation, tilt and buttons.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Decode_Pen_HasTheValuesOfThePenAsync()
    {
        const uint Pressure = 512U;
        const double HalfPressure = 0.5D;
        const int Rotation = 90;
        POINTER_PEN_INFO pen = new()
        {
            penMask = PInvoke.PEN_MASK_PRESSURE | PInvoke.PEN_MASK_ROTATION | PInvoke.PEN_MASK_TILT_X | PInvoke.PEN_MASK_TILT_Y,
            penFlags = PInvoke.PEN_FLAG_BARREL | PInvoke.PEN_FLAG_ERASER,
            pressure = Pressure,
            rotation = Rotation,
            tiltX = -Ten,
            tiltY = Twenty,
        };

        var input = PointerDecoder.Decode(CreateMessage(WindowsMessages.WM_POINTERDOWN), CreateOperations(CreateInformation(PointerType.PT_PEN), pen));

        await Assert.That(input.Device).IsEqualTo(PointerDeviceKind.Pen);
        await Assert.That(input.Pressure).IsEqualTo(HalfPressure);
        await Assert.That(input.Rotation).IsEqualTo(Rotation);
        await Assert.That(input.TiltX).IsEqualTo(-Ten);
        await Assert.That(input.TiltY).IsEqualTo(Twenty);
        await Assert.That(input.PenButtons).IsEqualTo(PenButtons.Barrel | PenButtons.Eraser);
        await Assert.That(input.ContactArea).IsNull();
    }

    /// <summary>Checks that a finger reports pressure, rotation and its area.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Decode_Touch_HasTheValuesOfTheFingerAsync()
    {
        const uint Pressure = 1024U;
        const int Rotation = 45;
        POINTER_TOUCH_INFO touch = new()
        {
            touchMask = PInvoke.TOUCH_MASK_PRESSURE | PInvoke.TOUCH_MASK_ORIENTATION | PInvoke.TOUCH_MASK_CONTACTAREA,
            rcContact = new() { left = -Ten, top = Two, right = Three, bottom = Twenty },
            pressure = Pressure,
            orientation = Rotation,
        };

        var input = PointerDecoder.Decode(CreateMessage(WindowsMessages.WM_POINTERUPDATE), CreateOperations(CreateInformation(PointerType.PT_TOUCH), touch: touch));

        await Assert.That(input.Device).IsEqualTo(PointerDeviceKind.Touch);
        await Assert.That(input.Pressure).IsEqualTo(1D);
        await Assert.That(input.Rotation).IsEqualTo(Rotation);
        await Assert.That(input.ContactArea).IsNotNull();
        var area = input.ContactArea.GetValueOrDefault();
        await Assert.That((area.Left, area.Top, area.Right, area.Bottom)).IsEqualTo((-Ten, Two, Three, Twenty));
        await Assert.That(input.TiltX).IsNull();
        await Assert.That(input.PenButtons).IsEqualTo(PenButtons.None);
    }

    /// <summary>Checks that a value that the device does not report is missing.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Decode_DeviceWithoutSensors_HasNoValuesAsync()
    {
        POINTER_PEN_INFO pen = new() { pressure = One, rotation = One, tiltX = One, tiltY = One };
        POINTER_TOUCH_INFO touch = new() { pressure = One, orientation = One, rcContact = new() { right = One } };

        var fromPen = PointerDecoder.Decode(CreateMessage(WindowsMessages.WM_POINTERUPDATE), CreateOperations(CreateInformation(PointerType.PT_PEN), pen));
        var fromTouch = PointerDecoder.Decode(CreateMessage(WindowsMessages.WM_POINTERUPDATE), CreateOperations(CreateInformation(PointerType.PT_TOUCH), touch: touch));

        await Assert.That(HasSensorValue(fromPen)).IsFalse();
        await Assert.That(HasSensorValue(fromTouch)).IsFalse();
    }

    /// <summary>Checks that each value of a pen depends only on its own mask.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Decode_PenWithOneSensor_HasOnlyItsValueAsync()
    {
        const int Rotation = 90;
        uint[] masks = [PInvoke.PEN_MASK_PRESSURE, PInvoke.PEN_MASK_ROTATION, PInvoke.PEN_MASK_TILT_X, PInvoke.PEN_MASK_TILT_Y];
        (double?, int?, int?, int?)[] expected = [(1D, null, null, null), (null, Rotation, null, null), (null, null, -Ten, null), (null, null, null, Twenty)];

        var values = Array.ConvertAll(masks, static mask =>
        {
            POINTER_PEN_INFO pen = new() { penMask = mask, pressure = FullPressure, rotation = Rotation, tiltX = -Ten, tiltY = Twenty };
            var input = PointerDecoder.Decode(CreateMessage(WindowsMessages.WM_POINTERUPDATE), CreateOperations(CreateInformation(PointerType.PT_PEN), pen));
            return (input.Pressure, input.Rotation, input.TiltX, input.TiltY);
        });

        await Assert.That(values).IsEquivalentTo(expected, CollectionOrdering.Matching);
    }

    /// <summary>Checks that each value of a finger depends only on its own mask.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Decode_TouchWithOneSensor_HasOnlyItsValueAsync()
    {
        const int Rotation = 45;
        uint[] masks = [PInvoke.TOUCH_MASK_PRESSURE, PInvoke.TOUCH_MASK_ORIENTATION, PInvoke.TOUCH_MASK_CONTACTAREA];
        (double?, int?, NativeRect?)[] expected = [(1D, null, null), (null, Rotation, null), (null, null, new NativeRect(One, Two, Two, Two))];

        var values = Array.ConvertAll(masks, static mask =>
        {
            POINTER_TOUCH_INFO touch = new() { touchMask = mask, pressure = FullPressure, orientation = Rotation, rcContact = new() { left = One, top = Two, right = Three, bottom = Four } };
            var input = PointerDecoder.Decode(CreateMessage(WindowsMessages.WM_POINTERUPDATE), CreateOperations(CreateInformation(PointerType.PT_TOUCH), touch: touch));
            return (input.Pressure, input.Rotation, input.ContactArea);
        });

        await Assert.That(values).IsEquivalentTo(expected, CollectionOrdering.Matching);
    }

    /// <summary>Checks that each flag sets its own property.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Decode_OneFlag_SetsItsPropertyAsync()
    {
        POINTER_FLAGS[] flags = [POINTER_FLAGS.POINTER_FLAG_INCONTACT, POINTER_FLAGS.POINTER_FLAG_PRIMARY, POINTER_FLAGS.POINTER_FLAG_CONFIDENCE, POINTER_FLAGS.POINTER_FLAG_CANCELED];
        (bool, bool, bool, bool)[] expected = [(true, false, false, false), (false, true, false, false), (false, false, true, false), (false, false, false, true)];

        var values = Array.ConvertAll(flags, static flag =>
        {
            var information = CreateInformation(PointerType.PT_MOUSE);
            information.pointerFlags = flag;
            var input = PointerDecoder.Decode(CreateMessage(WindowsMessages.WM_POINTERUPDATE), CreateOperations(information));
            return (input.IsInContact, input.IsPrimary, input.IsConfident, input.IsCanceled);
        });

        await Assert.That(values).IsEquivalentTo(expected, CollectionOrdering.Matching);
    }

    /// <summary>Checks the values that all pointers have. The pointer is gone when the details of the device cannot be read.</summary>
    /// <param name="pointerType">The native device.</param>
    /// <param name="device">The kind of device.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments((int)PointerType.PT_PEN, (int)PointerDeviceKind.Pen)]
    [Arguments((int)PointerType.PT_TOUCH, (int)PointerDeviceKind.Touch)]
    [Arguments((int)PointerType.PT_MOUSE, (int)PointerDeviceKind.Mouse)]
    [Arguments((int)PointerType.PT_TOUCHPAD, (int)PointerDeviceKind.Touchpad)]
    public async Task Decode_PointerWithoutDetails_HasTheCommonValuesAsync(int pointerType, int device)
    {
        var information = CreateInformation((PointerType)pointerType);
        information.pointerFlags = POINTER_FLAGS.POINTER_FLAG_INCONTACT | POINTER_FLAGS.POINTER_FLAG_PRIMARY | POINTER_FLAGS.POINTER_FLAG_CONFIDENCE | POINTER_FLAGS.POINTER_FLAG_CANCELED;
        information.ptPixelLocation = new() { X = -Ten, Y = Twenty };
        information.dwTime = NativeEventTime.TickCount;

        var input = PointerDecoder.Decode(CreateMessage(WindowsMessages.WM_POINTERUP), CreateOperations(information));

        await Assert.That(input.PointerId).IsEqualTo(PointerId);
        await Assert.That(input.Action).IsEqualTo(PointerAction.Up);
        await Assert.That((int)input.Device).IsEqualTo(device);
        await Assert.That(input.Position).IsEqualTo(new(-Ten, Twenty));
        await Assert.That(input.IsInContact && input.IsPrimary && input.IsConfident && input.IsCanceled).IsTrue();
        await Assert.That((TimeProvider.System.GetLocalNow() - input.Timestamp).Duration()).IsLessThan(TimeSpan.FromMinutes(One));
        await Assert.That(HasSensorValue(input)).IsFalse();
    }

    /// <summary>Checks that input without a time stamp has the current time, and not the time when the computer started.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Decode_InformationWithoutTimeStamp_HasTheCurrentTimeAsync()
    {
        var input = PointerDecoder.Decode(CreateMessage(WindowsMessages.WM_POINTERUPDATE), CreateOperations(CreateInformation(PointerType.PT_PEN)));

        await Assert.That((TimeProvider.System.GetLocalNow() - input.Timestamp).Duration()).IsLessThan(TimeSpan.FromMinutes(One));
    }

    /// <summary>Checks which messages belong to a pointer.</summary>
    /// <param name="message">The message.</param>
    /// <param name="action">The action.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(0x0245, (int)PointerAction.Update)]
    [Arguments(0x0246, (int)PointerAction.Down)]
    [Arguments(0x0247, (int)PointerAction.Up)]
    [Arguments(0x0249, (int)PointerAction.Enter)]
    [Arguments(0x024A, (int)PointerAction.Leave)]
    [Arguments(0x024C, (int)PointerAction.CaptureLost)]
    public async Task Decode_EachMessage_HasItsActionAsync(int message, int action)
    {
        var input = PointerDecoder.Decode(CreateMessage((WindowsMessages)message), CreateOperations(null));

        await Assert.That(PointerDecoder.IsPointerMessage((WindowsMessages)message)).IsTrue();
        await Assert.That((int)input.Action).IsEqualTo(action);
    }

    /// <summary>Checks that other messages do not belong to a pointer.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task IsPointerMessage_OtherMessage_IsFalseAsync()
    {
        await Assert.That(PointerDecoder.IsPointerMessage(WindowsMessages.WM_MOUSEMOVE)).IsFalse();
        await Assert.That(PointerDecoder.IsPointerMessage(WindowsMessages.WM_POINTERACTIVATE)).IsFalse();
    }

    /// <summary>Checks that the parameters of the message are used when Windows does not know the pointer any more.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Decode_UnknownPointer_UsesTheMessageAsync()
    {
        const long Position = 0xFFF0FFF6;
        const int Top = -16;
        const long ContactAndConfidence = 0x40040000;

        var input = PointerDecoder.Decode(CreateMessage(WindowsMessages.WM_POINTERUPDATE, ContactAndConfidence, Position), CreateOperations(null));
        var captureLost = PointerDecoder.Decode(CreateMessage(WindowsMessages.WM_POINTERCAPTURECHANGED, longParameter: Position), CreateOperations(null));

        await Assert.That(input.PointerId).IsEqualTo(PointerId);
        await Assert.That(input.Device).IsEqualTo(PointerDeviceKind.Unknown);
        await Assert.That(input.Position).IsEqualTo(new(-Ten, Top));
        await Assert.That(input.IsInContact && input.IsConfident).IsTrue();
        await Assert.That(input.IsPrimary || input.IsCanceled).IsFalse();
        await Assert.That((TimeProvider.System.GetLocalNow() - input.Timestamp).Duration()).IsLessThan(TimeSpan.FromMinutes(One));
        await Assert.That(captureLost.Position).IsEqualTo(default(NativePoint));
    }

    /// <summary>Checks whether an input has a value of a sensor.</summary>
    /// <param name="input">The input.</param>
    /// <returns>Whether at least one sensor has a value.</returns>
    private static bool HasSensorValue(PointerInput input) =>
        input.Pressure is not null || input.Rotation is not null || input.TiltX is not null || input.TiltY is not null || input.ContactArea is not null;

    /// <summary>Creates a message for the pointer.</summary>
    /// <param name="message">The identifier of the message.</param>
    /// <param name="flags">The flags in the high word.</param>
    /// <param name="longParameter">The long parameter.</param>
    /// <returns>A window message.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static WindowMessageInfo CreateMessage(WindowsMessages message, long flags = 0L, long longParameter = 0L) =>
        WindowMessageInfo.Create(Window, (int)message, flags | PointerId, longParameter);

    /// <summary>Creates the information that all pointers have.</summary>
    /// <param name="pointerType">The device.</param>
    /// <returns>The information.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static POINTER_INFO CreateInformation(PointerType pointerType) => new() { pointerType = pointerType, pointerId = PointerId };

    /// <summary>Creates native operations with fixed results. A missing result fails.</summary>
    /// <param name="information">The information that all pointers have.</param>
    /// <param name="pen">The information of a pen.</param>
    /// <param name="touch">The information of a finger.</param>
    /// <returns>The operations.</returns>
    private static PointerOperations CreateOperations(POINTER_INFO? information, POINTER_PEN_INFO? pen = null, POINTER_TOUCH_INFO? touch = null)
    {
        return new(
            (uint pointerId, out POINTER_INFO result) => TryGet(information, pointerId, out result),
            (uint pointerId, out POINTER_PEN_INFO result) => TryGet(pen, pointerId, out result),
            (uint pointerId, out POINTER_TOUCH_INFO result) => TryGet(touch, pointerId, out result));

        static bool TryGet<T>(T? value, uint pointerId, out T result)
            where T : struct
        {
            result = value.GetValueOrDefault();
            return value is not null && pointerId == PointerId;
        }
    }
}
