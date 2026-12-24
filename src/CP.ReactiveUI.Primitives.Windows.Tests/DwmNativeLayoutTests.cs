// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Tests for the native layout of DWM structures and the values of DWM attributes.</summary>
public sealed class DwmNativeLayoutTests
{
    /// <summary>The size of DWM_THUMBNAIL_PROPERTIES.</summary>
    private const int ThumbnailPropertiesSize = 45;

    /// <summary>The offset of fVisible in DWM_THUMBNAIL_PROPERTIES.</summary>
    private const int VisibleOffset = 37;

    /// <summary>The offset of fSourceClientAreaOnly in DWM_THUMBNAIL_PROPERTIES.</summary>
    private const int SourceClientAreaOnlyOffset = 41;

    /// <summary>The value of DWMWA_SYSTEMBACKDROP_TYPE.</summary>
    private const int SystemBackdropTypeValue = 38;

    /// <summary>Verifies the thumbnail properties have no padding, as dwmapi.h declares them.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ThumbnailProperties_ArePackedAsync()
    {
        var properties = new NativeDwmThumbnailProperties(
            DwmThumbnailPropertyFlags.Visible | DwmThumbnailPropertyFlags.SourceClientAreaOnly,
            NativeRect.Empty,
            NativeRect.Empty,
            0,
            One,
            One);
        var bytes = CopyBytes(properties);

        await Assert.That(bytes.Length).IsEqualTo(ThumbnailPropertiesSize);
        await Assert.That((int)bytes[VisibleOffset]).IsEqualTo(One);
        await Assert.That((int)bytes[SourceClientAreaOnlyOffset]).IsEqualTo(One);
    }

    /// <summary>Verifies the blur-behind structure has no padding, as dwmapi.h declares it.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task BlurBehind_IsPackedAsync()
    {
        var blurBehind = new NativeDwmBlurBehind(DwmBlurBehindFlags.TransitionMaximized, Zero, IntPtr.Zero, One);
        var bytes = CopyBytes(blurBehind);

        await Assert.That(bytes.Length).IsEqualTo(Twelve + IntPtr.Size);
        await Assert.That((int)bytes[Eight + IntPtr.Size]).IsEqualTo(One);
    }

    /// <summary>Verifies the attribute values that follow the visible frame border thickness.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task WindowAttributes_IncludeSystemBackdropTypeAsync()
    {
        DwmWindowAttributes[] attributes = [DwmWindowAttributes.VisibleFrameBorderThickness, DwmWindowAttributes.SystemBackdropType, DwmWindowAttributes.Last];

        await Assert.That((int)attributes[Zero]).IsEqualTo(SystemBackdropTypeValue - One);
        await Assert.That((int)attributes[One]).IsEqualTo(SystemBackdropTypeValue);
        await Assert.That((int)attributes[Two]).IsEqualTo(SystemBackdropTypeValue + One);
    }

    /// <summary>Copies the bytes of a structure.</summary>
    /// <typeparam name="T">The structure type.</typeparam>
    /// <param name="value">The structure to copy.</param>
    /// <returns>The bytes that native code reads.</returns>
    private static byte[] CopyBytes<T>(T value)
        where T : unmanaged
    {
        var bytes = new byte[Unsafe.SizeOf<T>()];
        Unsafe.WriteUnaligned(ref bytes[0], value);
        return bytes;
    }
}
