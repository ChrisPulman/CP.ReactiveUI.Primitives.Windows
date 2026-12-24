// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Runtime.CompilerServices;
using CP.ReactiveUI.Primitives.Windows.Native.Gdi;
using CP.ReactiveUI.Primitives.Windows.Native.Gdi.Enums;
using CP.ReactiveUI.Primitives.Windows.Native.Gdi.SafeHandles;
using CP.ReactiveUI.Primitives.Windows.Native.Shell.SafeHandles;

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Verifies the release order, failure handling, and argument checks of GDI handles.</summary>
public sealed class GdiHandleLifetimeTests
{
    /// <summary>Defines a synthetic device-context handle.</summary>
    private const int DeviceContextValue = 101;

    /// <summary>Defines a synthetic GDI object handle.</summary>
    private const int ObjectValue = 202;

    /// <summary>Defines the step recorded when a selection is restored.</summary>
    private const string RestoreStep = "restore";

    /// <summary>Defines the step recorded when a device context is released.</summary>
    private const string ReleaseStep = "release";

    /// <summary>Verifies a selection keeps its device context open until the previous object is restored.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SelectObject_DeviceContextDisposedFirst_RestoresBeforeReleaseAsync()
    {
        List<string> steps = [];
        using var operations = SwapOperations(new(ObjectValue), steps);
        using var selectedObject = new SafeNonDisposableObjectHandle(new(ObjectValue));
        var deviceContext = CreateDeviceContext(steps);
        var selection = deviceContext.SelectObject(selectedObject);

        deviceContext.Dispose();
        await Assert.That(steps).IsEmpty();
        selection.Dispose();

        await Assert.That(string.Join(",", steps)).IsEqualTo($"{RestoreStep},{ReleaseStep}");
    }

    /// <summary>Verifies a failed selection returns its device-context reference.</summary>
    /// <param name="selectionResult">The value returned by the failed selection.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(0)]
    [Arguments(-1)]
    public async Task SelectObject_InvalidResult_DoesNotRetainDeviceContextAsync(int selectionResult)
    {
        List<string> steps = [];
        using var operations = SwapOperations(new(selectionResult), steps);
        using var selectedObject = new SafeNonDisposableObjectHandle(new(ObjectValue));
        var deviceContext = CreateDeviceContext(steps);
        using var selection = deviceContext.SelectObject(selectedObject);

        deviceContext.Dispose();

        await Assert.That(selection.IsInvalid).IsTrue();
        await Assert.That(string.Join(",", steps)).IsEqualTo(ReleaseStep);
    }

    /// <summary>Verifies a throwing selection returns its device-context reference.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SelectObject_Throws_DoesNotRetainDeviceContextAsync()
    {
        List<string> steps = [];
        using var operations = SwapOperations(IntPtr.Zero, steps, static () => throw new InvalidOperationException(nameof(SelectObject_Throws_DoesNotRetainDeviceContextAsync)));
        using var selectedObject = new SafeNonDisposableObjectHandle(new(ObjectValue));
        var deviceContext = CreateDeviceContext(steps);

        await Assert.That(() => deviceContext.SelectObject(selectedObject)).Throws<InvalidOperationException>();
        deviceContext.Dispose();

        await Assert.That(string.Join(",", steps)).IsEqualTo(ReleaseStep);
    }

    /// <summary>Verifies a failed device-context release does not throw and still disposes the graphics owner.</summary>
    /// <param name="releaseFails">Whether releasing the device context throws.</param>
    /// <param name="disposeFails">Whether disposing the graphics owner throws.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(true, false)]
    [Arguments(false, true)]
    [Arguments(true, true)]
    public async Task SafeGraphicsDcHandle_FailedReleaseStep_DoesNotThrowAsync(bool releaseFails, bool disposeFails)
    {
        var releaseCalls = 0;
        var disposeCalls = 0;
        var handle = new SafeGraphicsDcHandle(
            new(DeviceContextValue),
            true,
            _ => CountAndThrow(ref releaseCalls, releaseFails),
            () => CountAndThrow(ref disposeCalls, disposeFails));

        await Assert.That(handle.Dispose).ThrowsNothing();

        await Assert.That(handle.IsClosed).IsTrue();
        await Assert.That(releaseCalls).IsEqualTo(1);
        await Assert.That(disposeCalls).IsEqualTo(1);
    }

    /// <summary>Verifies that a failed release step is written to the log of the host.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SafeGraphicsDcHandle_FailedReleaseStep_IsLoggedAsync()
    {
        LoggedEntry entry = null;
        var failure = new InvalidOperationException(ReleaseStep);
        var handle = new SafeGraphicsDcHandle(new(DeviceContextValue), false, _ => throw failure, static () => { });
        using var factory = new RecordingLoggerFactory(logged => entry = ReferenceEquals(logged.Exception, failure) ? logged : entry);
        WindowsLogging.LoggerFactory = factory;
        try
        {
            handle.Dispose();
        }
        finally
        {
            TestLogging.UseConsoleLogger();
        }

        await Assert.That(entry).IsNotNull();
        await Assert.That(entry.Category).IsEqualTo(typeof(SafeGraphicsDcHandle).FullName);
        await Assert.That(entry.Level).IsEqualTo(LogLevel.Warning);
        await Assert.That(entry.Message).IsEqualTo("The device context of a Graphics object could not be released");
    }

    /// <summary>Verifies GDI wrappers reject missing handles before calling native code.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task Gdi32Api_NullHandles_ThrowArgumentNullExceptionAsync()
    {
        using var handle = new SafeNonDisposableObjectHandle(new(ObjectValue));
        using var bitmapHandle = new SafeHBitmapHandle();
        using var windowHandle = new SafeWindowDcHandle();
        using var compatibleDeviceContext = new SafeCompatibleDcHandle();
        var gdiBitmap = default(GdiBitmap);
        var infoHeader = default(BitmapInfoHeader);
        var v5Header = default(BitmapV5Header);

        await Assert.That(() => Gdi32Api.BitBlt(null, default, handle, default, RasterOperations.SourceCopy)).Throws<ArgumentNullException>();
        await Assert.That(() => Gdi32Api.BitBlt(handle, default, null, default, RasterOperations.SourceCopy)).Throws<ArgumentNullException>();
        await Assert.That(() => Gdi32Api.StretchBlt(null, default, handle, default, RasterOperations.SourceCopy)).Throws<ArgumentNullException>();
        await Assert.That(() => Gdi32Api.StretchBlt(handle, default, null, default, RasterOperations.SourceCopy)).Throws<ArgumentNullException>();
        await Assert.That(static () => Gdi32Api.CreateCompatibleDC(null)).Throws<ArgumentNullException>();
        await Assert.That(() => Gdi32Api.CreateDIBSection(null, ref v5Header, DibColors.RgbColors, out _, IntPtr.Zero, 0U)).Throws<ArgumentNullException>();
        await Assert.That(static () => Gdi32Api.GetDeviceCaps(null, DeviceCaps.LOGPIXELSX)).Throws<ArgumentNullException>();
        await Assert.That(static () => Gdi32Api.GetPixel(null, 0, 0)).Throws<ArgumentNullException>();
        await Assert.That(() => Gdi32Api.GetObject(null, 0, ref gdiBitmap)).Throws<ArgumentNullException>();
        await Assert.That(() => Gdi32Api.GetDIBits(null, bitmapHandle, 0U, 0U, IntPtr.Zero, ref infoHeader, DibColors.RgbColors)).Throws<ArgumentNullException>();
        await Assert.That(() => Gdi32Api.GetDIBits(windowHandle, null, 0U, 0U, IntPtr.Zero, ref infoHeader, DibColors.RgbColors)).Throws<ArgumentNullException>();
        await Assert.That(() => Gdi32Api.SelectObject(null, bitmapHandle)).Throws<ArgumentNullException>();
        await Assert.That(() => Gdi32Api.SelectObject(compatibleDeviceContext, null)).Throws<ArgumentNullException>();
    }

    /// <summary>Verifies the bitmap and region helpers reject missing instances.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DrawingHelpers_NullInstances_ThrowArgumentNullExceptionAsync()
    {
        Bitmap bitmap = null;
        Graphics graphics = null;
        Region region = null;

        await Assert.That(() => new SafeHBitmapHandle(bitmap)).Throws<ArgumentNullException>();
        await Assert.That(() => new SafeIconHandle(bitmap)).Throws<ArgumentNullException>();
        await Assert.That(() => graphics.BitBlt(null, default, default, RasterOperations.SourceCopy)).Throws<ArgumentNullException>();
        await Assert.That(() => graphics.StretchBlt(null, default, default, RasterOperations.SourceCopy)).Throws<ArgumentNullException>();
        await Assert.That(() => region.AreRectangleCornersVisible(default)).Throws<ArgumentNullException>();
    }

    /// <summary>Verifies the last pixels of a rectangle decide its visibility, not its exclusive edges.</summary>
    /// <param name="x">The horizontal position.</param>
    /// <param name="y">The vertical position.</param>
    /// <param name="width">The width.</param>
    /// <param name="height">The height.</param>
    /// <param name="expected">The expected visibility.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(0, 0, 1920, 1080, true)]
    [Arguments(0, 0, 1921, 1080, false)]
    [Arguments(0, 0, 1920, 1081, false)]
    [Arguments(-1, 0, 10, 10, false)]
    [Arguments(5, 5, 0, 10, false)]
    [Arguments(5, 5, 10, 0, false)]
    public async Task AreRectangleCornersVisible_UsesInclusiveCornersAsync(int x, int y, int width, int height, bool expected)
    {
        const int ScreenWidth = 1920;
        const int ScreenHeight = 1080;
        using var screen = new Region(new Rectangle(0, 0, ScreenWidth, ScreenHeight));
        NativeRect rectangle = new(x, y, width, height);
        await Assert.That(screen.AreRectangleCornersVisible(rectangle)).IsEqualTo(expected);
        await Assert.That(screen.AreRectangleCornersVisisble(rectangle)).IsEqualTo(expected);
    }

    /// <summary>Verifies integer rectangles convert without a loss of precision.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task NativeRect_LargeCoordinates_ConvertExactlyAsync()
    {
        const int LargeCoordinate = 16_777_217;
        const int LargeWidth = 33_554_433;
        const float Fraction = 0.75F;
        NativeRect native = new(LargeCoordinate, -LargeCoordinate, LargeWidth, 1);
        Rectangle drawing = native;
        var fractional = new NativeRectFloat(Ten + Fraction, -Ten - Fraction, Twelve + Fraction, Eight + Fraction).ToRectangle();

        await Assert.That(drawing).IsEqualTo(new(LargeCoordinate, -LargeCoordinate, LargeWidth, 1));
        await Assert.That(native.ToRectangle()).IsEqualTo(drawing);
        await Assert.That(fractional).IsEqualTo(new(Ten, -Ten, Twelve, Eight));
    }

    /// <summary>Verifies integer rectangles convert to the Windows Presentation Foundation types without a loss of precision.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task NativeRect_LargeCoordinates_ConvertExactlyToWindowsTypesAsync()
    {
        const int LargeCoordinate = 16_777_217;
        const int LargeWidth = 33_554_433;
        NativeRect native = new(LargeCoordinate, -LargeCoordinate, LargeWidth, 1);
        System.Windows.Int32Rect windows = native;
        System.Windows.Rect floating = native;

        await Assert.That(windows).IsEqualTo(new(LargeCoordinate, -LargeCoordinate, LargeWidth, 1));
        await Assert.That(native.ToInt32Rect()).IsEqualTo(windows);
        await Assert.That(floating).IsEqualTo(new(LargeCoordinate, -LargeCoordinate, LargeWidth, 1));
    }

    /// <summary>Verifies an appbar value returns the window handle it holds.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task AppBarData_ExposesWindowHandleAsync()
    {
        var data = AppBarData.Create();
        data.SetWindowHandle(new(ObjectValue));

        await Assert.That(data.ToWindowHandle()).IsEqualTo(new(ObjectValue));
    }

    /// <summary>Creates a device context that records its release.</summary>
    /// <param name="steps">The recorded steps.</param>
    /// <returns>The device context.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static SafeGraphicsDcHandle CreateDeviceContext(List<string> steps) =>
        new(new(DeviceContextValue), false, _ => steps.Add(ReleaseStep), static () => { });

    /// <summary>Replaces the GDI operations with recording operations.</summary>
    /// <param name="selectionResult">The previous object returned by a selection.</param>
    /// <param name="steps">The recorded steps.</param>
    /// <param name="onSelect">An optional action that runs in a selection.</param>
    /// <returns>A scope that restores the previous operations.</returns>
    private static RestoreScope SwapOperations(IntPtr selectionResult, List<string> steps, Action onSelect = null)
    {
        var previous = GdiSafeHandleApi.Swap(
            new GdiSafeHandleOperations(
                static _ => true,
                (_, _) =>
                {
                    onSelect?.Invoke();
                    return selectionResult;
                },
                (_, restored) =>
                {
                    steps.Add(RestoreStep);
                    return restored;
                }));
        return new(previous);
    }

    /// <summary>Counts a call and optionally throws.</summary>
    /// <param name="calls">The call count.</param>
    /// <param name="fails">Whether to throw.</param>
    /// <exception cref="InvalidOperationException">Thrown when <paramref name="fails"/> is set.</exception>
    private static void CountAndThrow(ref int calls, bool fails)
    {
        calls++;
        if (fails)
        {
            throw new InvalidOperationException(nameof(CountAndThrow));
        }
    }

    /// <summary>Restores the previous GDI operations when disposed.</summary>
    /// <param name="previous">The previous operations.</param>
    private sealed class RestoreScope(IGdiSafeHandleApi previous) : IDisposable
    {
        /// <inheritdoc/>
        public void Dispose() => _ = GdiSafeHandleApi.Swap(previous);
    }
}
