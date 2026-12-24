// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CP.ReactiveUI.Primitives.Windows.Native.Gdi.Enums;

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies that the enumeration values match the Windows SDK headers.</summary>
public sealed class NativeConstantTests
{
    /// <summary>Verifies the monitor fallback values.</summary>
    /// <param name="value">The enumeration value.</param>
    /// <param name="expected">The value in winuser.h.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(MonitorFrom.None, 0)]
    [Arguments(MonitorFrom.DefaultToNull, 0)]
    [Arguments(MonitorFrom.DefaultToPrimary, 1)]
    [Arguments(MonitorFrom.DefaultToNearest, 2)]
    public async Task MonitorFrom_HasTheNativeValueAsync(MonitorFrom value, int expected) =>
        await Assert.That((int)value).IsEqualTo(expected);

    /// <summary>Verifies the device capability indexes.</summary>
    /// <param name="value">The enumeration value.</param>
    /// <param name="expected">The value in wingdi.h.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(DeviceCaps.BLTALIGNMENT, 119)]
    [Arguments(DeviceCaps.SHADEBLENDCAPS, 120)]
    public async Task DeviceCaps_HasTheNativeValueAsync(DeviceCaps value, int expected) =>
        await Assert.That((int)value).IsEqualTo(expected);

    /// <summary>Verifies the system metric indexes.</summary>
    /// <param name="value">The enumeration value.</param>
    /// <param name="expected">The value in winuser.h.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(SystemMetric.SM_CXVSCROLL, 2)]
    [Arguments(SystemMetric.SM_CYHSCROLL, 3)]
    [Arguments(SystemMetric.SM_CYVSCROLL, 20)]
    [Arguments(SystemMetric.SM_CXHSCROLL, 21)]
    [Arguments(SystemMetric.SM_STARTER, 88)]
    [Arguments(SystemMetric.SM_CMETRICS_NT, 88)]
    [Arguments(SystemMetric.SM_CARETBLINKINGENABLED, 0x2002)]
    [Arguments(SystemMetric.SM_CONVERTIBLESLATEMODE, 0x2003)]
    [Arguments(SystemMetric.SM_SYSTEMDOCKED, 0x2004)]
    public async Task SystemMetric_HasTheNativeValueAsync(SystemMetric value, int expected) =>
        await Assert.That((int)value).IsEqualTo(expected);

    /// <summary>Verifies that the scroll bar metrics return the sizes their names promise.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SystemMetric_ScrollBarSizes_MatchTheSystemAsync()
    {
        await Assert.That(User32Api.GetSystemMetrics(SystemMetric.SM_CXVSCROLL)).IsEqualTo(System.Windows.Forms.SystemInformation.VerticalScrollBarWidth);
        await Assert.That(User32Api.GetSystemMetrics(SystemMetric.SM_CYHSCROLL)).IsEqualTo(System.Windows.Forms.SystemInformation.HorizontalScrollBarHeight);
        await Assert.That(User32Api.GetSystemMetrics(SystemMetric.SM_CYVSCROLL)).IsEqualTo(System.Windows.Forms.SystemInformation.VerticalScrollBarArrowHeight);
        await Assert.That(User32Api.GetSystemMetrics(SystemMetric.SM_CXHSCROLL)).IsEqualTo(System.Windows.Forms.SystemInformation.HorizontalScrollBarArrowWidth);
    }

    /// <summary>Verifies the display affinity and window index values.</summary>
    /// <param name="affinity">The display affinity.</param>
    /// <param name="expectedAffinity">The display affinity in winuser.h.</param>
    /// <param name="index">The window index.</param>
    /// <param name="expectedIndex">The window index in winuser.h.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(WindowDisplayAffinity.ExcludeFromCapture, 0x11, WindowLongIndex.GWLP_HWNDPARENT, -8)]
    public async Task WindowValues_HaveTheNativeValuesAsync(
        WindowDisplayAffinity affinity,
        int expectedAffinity,
        WindowLongIndex index,
        int expectedIndex)
    {
        await Assert.That((int)affinity).IsEqualTo(expectedAffinity);
        await Assert.That((int)index).IsEqualTo(expectedIndex);
    }

    /// <summary>Verifies the system parameter actions.</summary>
    /// <param name="value">The enumeration value.</param>
    /// <param name="expected">The value in winuser.h.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(SystemParametersInfoActions.SPI_GETWHEELSCROLLCHARS, 0x6C)]
    [Arguments(SystemParametersInfoActions.SPI_SETWHEELSCROLLCHARS, 0x6D)]
    [Arguments(SystemParametersInfoActions.SPI_GETCLIENTAREAANIMATION, 0x1042)]
    [Arguments(SystemParametersInfoActions.SPI_SETCLIENTAREAANIMATION, 0x1043)]
    public async Task SystemParametersInfoActions_HaveTheNativeValuesAsync(SystemParametersInfoActions value, int expected) =>
        await Assert.That((int)value).IsEqualTo(expected);

    /// <summary>Verifies the gesture, touch and pointer messages.</summary>
    /// <param name="value">The enumeration value.</param>
    /// <param name="expected">The value in winuser.h.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(WindowsMessages.WM_GESTURE, 0x0119)]
    [Arguments(WindowsMessages.WM_GESTURENOTIFY, 0x011A)]
    [Arguments(WindowsMessages.WM_POINTERDEVICECHANGE, 0x0238)]
    [Arguments(WindowsMessages.WM_POINTERDEVICEINRANGE, 0x0239)]
    [Arguments(WindowsMessages.WM_POINTERDEVICEOUTOFRANGE, 0x023A)]
    [Arguments(WindowsMessages.WM_TOUCH, 0x0240)]
    [Arguments(WindowsMessages.WM_NCPOINTERUPDATE, 0x0241)]
    [Arguments(WindowsMessages.WM_NCPOINTERDOWN, 0x0242)]
    [Arguments(WindowsMessages.WM_NCPOINTERUP, 0x0243)]
    [Arguments(WindowsMessages.WM_POINTERUPDATE, 0x0245)]
    [Arguments(WindowsMessages.WM_POINTERDOWN, 0x0246)]
    [Arguments(WindowsMessages.WM_POINTERUP, 0x0247)]
    [Arguments(WindowsMessages.WM_POINTERENTER, 0x0249)]
    [Arguments(WindowsMessages.WM_POINTERLEAVE, 0x024A)]
    [Arguments(WindowsMessages.WM_POINTERACTIVATE, 0x024B)]
    [Arguments(WindowsMessages.WM_POINTERCAPTURECHANGED, 0x024C)]
    [Arguments(WindowsMessages.WM_TOUCHHITTESTING, 0x024D)]
    [Arguments(WindowsMessages.WM_POINTERWHEEL, 0x024E)]
    [Arguments(WindowsMessages.WM_POINTERHWHEEL, 0x024F)]
    [Arguments(WindowsMessages.DM_POINTERHITTEST, 0x0250)]
    [Arguments(WindowsMessages.WM_POINTERROUTEDTO, 0x0251)]
    [Arguments(WindowsMessages.WM_POINTERROUTEDAWAY, 0x0252)]
    [Arguments(WindowsMessages.WM_POINTERROUTEDRELEASED, 0x0253)]
    public async Task WindowsMessages_HaveTheNativeValuesAsync(WindowsMessages value, int expected) =>
        await Assert.That((int)value).IsEqualTo(expected);

    /// <summary>Verifies the Win32 error codes.</summary>
    /// <param name="value">The enumeration value.</param>
    /// <param name="expected">The value in winerror.h.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(Win32Error.BrokenPipe, 109)]
    [Arguments(Win32Error.InsufficientBuffer, 122)]
    [Arguments(Win32Error.AlreadyExists, 183)]
    [Arguments(Win32Error.MoreData, 234)]
    [Arguments(Win32Error.WaitTimeout, 258)]
    [Arguments(Win32Error.NoMoreItems, 259)]
    [Arguments(Win32Error.IoPending, 997)]
    [Arguments(Win32Error.NotFound, 1168)]
    [Arguments(Win32Error.Cancelled, 1223)]
    [Arguments(Win32Error.InvalidWindowHandle, 1400)]
    [Arguments(Win32Error.Timeout, 1460)]
    [Arguments(Win32Error.RpcServerUnavailable, 1722)]
    public async Task Win32Error_HasTheNativeValueAsync(Win32Error value, int expected) =>
        await Assert.That((int)value).IsEqualTo(expected);
}
