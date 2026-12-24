// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Drawing.Imaging;

using TUnit.Assertions.Enums;

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Tests for the state that DPI handlers and bitmap scale handlers keep between messages.</summary>
public sealed class DpiHandlerStateTests
{
    /// <summary>The key of the test image.</summary>
    private const string ImageKey = "image";

    /// <summary>Verifies the scale helpers use the default screen DPI until a message reports the DPI.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ScaleHelpers_BeforeFirstMessage_KeepValuesAsync()
    {
        var api = new RecordingDpiApi();
        using var installed = api.Install();
        using var handler = new DpiHandler();
        var size = new NativeSize(Ten, Twelve);
        var point = new NativePoint(Ten, Twelve);
        var preciseSize = new NativeSizeFloat(TenFloat, TwelveFloat);
        var precisePoint = new NativePointFloat(TenFloat, TwelveFloat);

        await Assert.That(handler.CurrentDpi).IsEqualTo(Zero);
        await Assert.That(handler.ScaleWithCurrentDpi(Ten)).IsEqualTo(Ten);
        await Assert.That(handler.ScaleWithCurrentDpi(TenDouble)).IsEqualTo(TenDouble);
        await Assert.That(handler.ScaleWithCurrentDpi(size)).IsEqualTo(size);
        await Assert.That(handler.ScaleWithCurrentDpi(point)).IsEqualTo(point);
        await Assert.That(handler.ScaleWithCurrentDpi(preciseSize)).IsEqualTo(preciseSize);
        await Assert.That(handler.ScaleWithCurrentDpi(precisePoint)).IsEqualTo(precisePoint);
        await Assert.That(handler.UnscaleWithCurrentDpi(Ten)).IsEqualTo(Ten);
        await Assert.That(handler.UnscaleWithCurrentDpi(TenDouble)).IsEqualTo(TenDouble);
        await Assert.That(handler.UnscaleWithCurrentDpi(size)).IsEqualTo(size);
        await Assert.That(handler.UnscaleWithCurrentDpi(point)).IsEqualTo(point);
        await Assert.That(handler.UnscaleWithCurrentDpi(preciseSize)).IsEqualTo(preciseSize);
        await Assert.That(handler.UnscaleWithCurrentDpi(precisePoint)).IsEqualTo(precisePoint);
    }

    /// <summary>Verifies an observer that subscribes after the DPI is known starts with the last change.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task LaterObserver_StartsWithTheLastChangeAsync()
    {
        var api = new RecordingDpiApi();
        using var installed = api.Install();
        using var handler = new DpiHandler();
        var earlyChanges = new List<(int PreviousDpi, int NewDpi)>();
        var laterChanges = new List<(int PreviousDpi, int NewDpi)>();

        using var earlySubscription = handler.ObserveDpiChanges().Subscribe(change => earlyChanges.Add((change.PreviousDpi, change.NewDpi)));
        api.Report(handler, OneHundredTwenty);
        api.Report(handler, OneHundredFiftySix);
        using var laterSubscription = handler.ObserveDpiChanges().Subscribe(change => laterChanges.Add((change.PreviousDpi, change.NewDpi)));
        api.Report(handler, OneHundredNinetyTwo);

        await Assert.That(earlyChanges).IsEquivalentTo(
            [(Zero, OneHundredTwenty), (OneHundredTwenty, OneHundredFiftySix), (OneHundredFiftySix, OneHundredNinetyTwo)],
            CollectionOrdering.Matching);
        await Assert.That(laterChanges).IsEquivalentTo(
            [(OneHundredTwenty, OneHundredFiftySix), (OneHundredFiftySix, OneHundredNinetyTwo)],
            CollectionOrdering.Matching);
    }

    /// <summary>Verifies a subscription to an ended handler completes at once and does not get the last change.</summary>
    /// <param name="isDestroyed">A value indicating whether the window is destroyed. Otherwise the handler is disposed.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task ObserverOfEndedHandler_CompletesWithoutChangeAsync(bool isDestroyed)
    {
        var api = new RecordingDpiApi();
        using var installed = api.Install();
        var handler = new DpiHandler();
        var observer = new CoreInteropCoverageTests.RecordingObserver<DpiChangeInfo>();
        api.Report(handler, OneHundredTwenty);

        End(handler, isDestroyed);
        handler.ObserveDpiChanges().Subscribe(observer).Dispose();

        await Assert.That(observer.Completed).IsTrue();
        await Assert.That(observer.Error).IsNull();
        await Assert.That(observer.Values.Count).IsEqualTo(Zero);
        await Assert.That(handler.CurrentDpi).IsEqualTo(OneHundredTwenty);
    }

    /// <summary>Verifies an observer that ends the handler while it gets the last change also gets the completion.</summary>
    /// <param name="isDestroyed">A value indicating whether the window is destroyed. Otherwise the handler is disposed.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task HandlerEndedDuringTheLastChange_CompletesTheObserverAsync(bool isDestroyed)
    {
        var api = new RecordingDpiApi();
        using var installed = api.Install();
        var handler = new DpiHandler();
        var changes = new List<int>();
        var completions = Zero;
        api.Report(handler, OneHundredTwenty);

        using var subscription = handler.ObserveDpiChanges().Subscribe(
            change =>
            {
                changes.Add(change.NewDpi);
                End(handler, isDestroyed);
            },
            () => completions++);

        await Assert.That(changes).IsEquivalentTo([OneHundredTwenty]);
        await Assert.That(completions).IsEqualTo(One);
    }

    /// <summary>Verifies an observer that changes the DPI while it gets the last change also gets that change.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task DpiChangedDuringTheLastChange_ReachesTheObserverAsync()
    {
        var api = new RecordingDpiApi();
        using var installed = api.Install();
        using var handler = new DpiHandler();
        var changes = new List<(int PreviousDpi, int NewDpi)>();
        api.Report(handler, OneHundredTwenty);

        using var subscription = handler.ObserveDpiChanges().Subscribe(change =>
        {
            changes.Add((change.PreviousDpi, change.NewDpi));
            if (changes.Count == One)
            {
                api.Report(handler, OneHundredFiftySix);
            }
        });
        api.Report(handler, OneHundredNinetyTwo);

        await Assert.That(changes[Zero]).IsEqualTo((Zero, OneHundredTwenty));
        await Assert.That(changes[One]).IsEqualTo((OneHundredTwenty, OneHundredFiftySix));
        await Assert.That(changes[Two]).IsEqualTo((OneHundredFiftySix, OneHundredNinetyTwo));
    }

    /// <summary>Verifies a subscription from the completion of another observer completes without the last change.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SubscriptionDuringTheCompletion_CompletesWithoutChangeAsync()
    {
        var api = new RecordingDpiApi();
        using var installed = api.Install();
        var handler = new DpiHandler();
        var observer = new CoreInteropCoverageTests.RecordingObserver<DpiChangeInfo>();
        api.Report(handler, OneHundredTwenty);
        using var subscription = handler.ObserveDpiChanges().Subscribe(
            static _ => { },
            () => handler.ObserveDpiChanges().Subscribe(observer).Dispose());

        End(handler, isDestroyed: true);

        await Assert.That(observer.Completed).IsTrue();
        await Assert.That(observer.Error).IsNull();
        await Assert.That(observer.Values.Count).IsEqualTo(Zero);
    }

    /// <summary>Verifies a message subscription that arrives after the end of the handler is released at once.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task EndedHandler_ReleasesNewMessageHandlerAsync()
    {
        var handler = new DpiHandler();
        var messageSubscription = new TrackedImage(Zero);
        handler.Dispose();
        handler.Dispose();

        handler.MessageHandler = messageSubscription;

        await Assert.That(messageSubscription.DisposeCount).IsEqualTo(One);
        await Assert.That(handler.MessageHandler).IsNull();
    }

    /// <summary>Verifies the destruction of a context menu ends its message subscription.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ContextMenuDestroy_DisposesHandlerAsync()
    {
        var api = new RecordingDpiApi();
        using var installed = api.Install();
        using var handler = new DpiHandler(needsListenerWorkaround: true);
        var messageSubscription = new TrackedImage(Zero);
        handler.MessageHandler = messageSubscription;
        var observer = new CoreInteropCoverageTests.RecordingObserver<DpiChangeInfo>();
        using var subscription = handler.ObserveDpiChanges().Subscribe(observer);

        _ = handler.HandleContextMenuMessages(WindowMessageInfo.Create(One, (int)WindowsMessages.WM_DESTROY, 0L, 0L));

        await Assert.That(observer.Completed).IsTrue();
        await Assert.That(messageSubscription.IsDisposed).IsTrue();
        await Assert.That(handler.MessageHandler).IsNull();
        await Assert.That(api.OpenedScopes).IsEqualTo(Zero);
    }

    /// <summary>Verifies metrics structures start with their size and other structures start empty.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SystemParametersInfo_WritesStructureSizeForMetricsAsync()
    {
        var api = new RecordingDpiApi();
        using var installed = api.Install();
        var metricsSize = Marshal.SizeOf<NativeSize>();

        _ = DpiApi.TryGetSystemParametersInfo<NativeSize>(SystemParametersInfoActions.SPI_GETNONCLIENTMETRICS, out _);
        await Assert.That(api.ParameterHeader).IsEqualTo(new(metricsSize, Zero));
        await Assert.That(api.ParameterSize).IsEqualTo(checked((uint)metricsSize));

        _ = DpiApi.TryGetSystemParametersInfo<NativeSize>(SystemParametersInfoActions.SPI_GETICONMETRICS, out _);
        await Assert.That(api.ParameterHeader).IsEqualTo(new(metricsSize, Zero));

        _ = DpiApi.TryGetSystemParametersInfo<NativeSize>(SystemParametersInfoActions.SPI_GETICONTITLELOGFONT, out _);
        await Assert.That(api.ParameterHeader).IsEqualTo(new(Zero, Zero));
    }

    /// <summary>Verifies a DPI that is known before registration is used at once.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task BitmapScaleHandler_KnownDpi_AppliesNewActionsAsync()
    {
        var api = new RecordingDpiApi();
        using var installed = api.Install();
        using var dpiHandler = new DpiHandler();
        var applied = new List<TrackedImage>();

        using var earlyHandler = CreateScaleHandler(dpiHandler);
        _ = earlyHandler.AddApplyAction(applied.Add, ImageKey);
        await Assert.That(applied).IsEmpty();

        _ = earlyHandler.AddApplyAction(applied.Add, ImageKey, execute: true);
        await Assert.That(applied[Zero].Dpi).IsEqualTo(DpiCalculator.DefaultScreenDpi);

        applied.Clear();
        api.Report(dpiHandler, OneHundredFiftySix);
        _ = earlyHandler.AddApplyAction(applied.Add, ImageKey);
        using var lateHandler = CreateScaleHandler(dpiHandler);
        _ = lateHandler.AddApplyAction(applied.Add, ImageKey);

        await Assert.That(applied.Count).IsEqualTo(Three);
        foreach (var image in applied)
        {
            await Assert.That(image.Dpi).IsEqualTo(OneHundredFiftySix);
        }
    }

    /// <summary>Verifies bitmaps for an ended DPI handler use its last DPI, or the default while no message had reported the DPI.</summary>
    /// <param name="isDpiKnown">A value indicating whether the DPI was reported before the handler ended.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task BitmapScaleHandler_EndedDpiHandler_KeepsItsDpiAsync(bool isDpiKnown)
    {
        var api = new RecordingDpiApi();
        using var installed = api.Install();
        var dpiHandler = new DpiHandler();
        var applied = new List<TrackedImage>();
        if (isDpiKnown)
        {
            api.Report(dpiHandler, OneHundredFiftySix);
        }

        dpiHandler.Dispose();
        using var scaleHandler = CreateScaleHandler(dpiHandler);
        _ = scaleHandler.AddApplyAction(applied.Add, ImageKey, execute: true);

        await Assert.That(applied.Count).IsEqualTo(One);
        await Assert.That(applied[Zero].Dpi).IsEqualTo(isDpiKnown ? OneHundredFiftySix : DpiCalculator.DefaultScreenDpi);
    }

    /// <summary>Verifies disposal is repeatable and disposes the cached images once.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task BitmapScaleHandler_DisposedTwice_DisposesImagesOnceAsync()
    {
        var api = new RecordingDpiApi();
        using var installed = api.Install();
        using var dpiHandler = new DpiHandler();
        TrackedImage applied = null;
        var scaleHandler = CreateScaleHandler(dpiHandler);
        _ = scaleHandler.AddApplyAction(image => applied = image, ImageKey, execute: true);

        scaleHandler.Dispose();
        scaleHandler.Dispose();

        await Assert.That(applied.DisposeCount).IsEqualTo(One);
    }

    /// <summary>Verifies actions can change the targets while a DPI change is applied.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task BitmapScaleHandler_ActionsCanChangeTargetsAsync()
    {
        var api = new RecordingDpiApi();
        using var installed = api.Install();
        using var dpiHandler = new DpiHandler();
        using var scaleHandler = CreateScaleHandler(dpiHandler);
        var applied = new List<TrackedImage>();
        Action<TrackedImage> addedAction = applied.Add;
        _ = scaleHandler.AddApplyAction(_ => scaleHandler.RemoveTarget(addedAction).AddApplyAction(addedAction, ImageKey), ImageKey);

        api.Report(dpiHandler, OneHundredFiftySix);

        await Assert.That(applied.Count).IsEqualTo(One);
        await Assert.That(applied[Zero].Dpi).IsEqualTo(OneHundredFiftySix);
    }

    /// <summary>Verifies a failing action does not leak the images of the previous DPI.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task BitmapScaleHandler_FailingAction_StillDisposesReplacedImagesAsync()
    {
        var api = new RecordingDpiApi();
        using var installed = api.Install();
        using var dpiHandler = new DpiHandler();
        using var scaleHandler = CreateScaleHandler(dpiHandler);
        TrackedImage replacedImage = null;
        _ = scaleHandler.AddApplyAction(
            image =>
            {
                if (image.Dpi != DpiCalculator.DefaultScreenDpi)
                {
                    throw new InvalidOperationException(ImageKey);
                }

                replacedImage = image;
            },
            ImageKey,
            execute: true);

        await Assert.That(() => api.Report(dpiHandler, OneHundredFiftySix)).Throws<InvalidOperationException>();
        await Assert.That(replacedImage.IsDisposed).IsTrue();
    }

    /// <summary>Verifies the image of the provider is disposed as soon as the scaler replaced it, and the scaled image with the handler.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task BitmapScaleHandler_ReplacedProviderImage_IsDisposedAfterScalingAsync()
    {
        var api = new RecordingDpiApi();
        using var installed = api.Install();
        using var dpiHandler = new DpiHandler();
        var provided = new List<TrackedImage>();
        TrackedImage applied = null;
        var scaleHandler = CreateScaleHandler(dpiHandler, provided, static (_, dpi) => new(dpi));

        _ = scaleHandler.AddApplyAction(image => applied = image, ImageKey, execute: true);

        await Assert.That(provided[Zero].DisposeCount).IsEqualTo(One);
        await Assert.That(applied.IsDisposed).IsFalse();

        scaleHandler.Dispose();

        await Assert.That(provided[Zero].DisposeCount).IsEqualTo(One);
        await Assert.That(applied.DisposeCount).IsEqualTo(One);
    }

    /// <summary>Verifies the image of the provider stays usable when the scaler returns the same image.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task BitmapScaleHandler_UnscaledProviderImage_IsDisposedWithHandlerAsync()
    {
        var api = new RecordingDpiApi();
        using var installed = api.Install();
        using var dpiHandler = new DpiHandler();
        var provided = new List<TrackedImage>();
        TrackedImage applied = null;
        var scaleHandler = CreateScaleHandler(dpiHandler, provided, static (image, _) => image);

        _ = scaleHandler.AddApplyAction(image => applied = image, ImageKey, execute: true);

        await Assert.That(applied).IsSameReferenceAs(provided[Zero]);
        await Assert.That(applied.IsDisposed).IsFalse();

        scaleHandler.Dispose();

        await Assert.That(applied.DisposeCount).IsEqualTo(One);
    }

    /// <summary>Verifies the image of the provider is disposed when the scaler returns no image or fails.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task BitmapScaleHandler_FailingScaler_DisposesProviderImageAsync()
    {
        var api = new RecordingDpiApi();
        using var installed = api.Install();
        using var dpiHandler = new DpiHandler();
        var provided = new List<TrackedImage>();
        using var emptyHandler = CreateScaleHandler(dpiHandler, provided, static (_, _) => null);
        using var failingHandler = CreateScaleHandler(dpiHandler, provided, static (_, _) => throw new InvalidOperationException(ImageKey));
        var applied = new List<TrackedImage>();

        _ = emptyHandler.AddApplyAction(applied.Add, ImageKey, execute: true);

        await Assert.That(() => _ = failingHandler.AddApplyAction(applied.Add, ImageKey, execute: true)).Throws<InvalidOperationException>();
        await Assert.That(applied.Count).IsEqualTo(One);
        await Assert.That(applied[Zero]).IsNull();
        await Assert.That(provided[Zero].DisposeCount).IsEqualTo(One);
        await Assert.That(provided[One].DisposeCount).IsEqualTo(One);
    }

    /// <summary>Verifies there is no image without a provider or after disposal.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task BitmapScaleHandler_WithoutImages_AppliesNothingAsync()
    {
        var api = new RecordingDpiApi();
        using var installed = api.Install();
        using var dpiHandler = new DpiHandler();
        using var emptyHandler = new BitmapScaleHandler<string, TrackedImage>();
        var scaleHandler = CreateScaleHandler(dpiHandler);
        var applied = new List<TrackedImage>();

        _ = emptyHandler.AddApplyAction(applied.Add, ImageKey, execute: true);
        _ = scaleHandler.AddApplyAction(_ => scaleHandler.Dispose(), ImageKey);
        _ = scaleHandler.AddApplyAction(applied.Add, ImageKey);
        api.Report(dpiHandler, OneHundredFiftySix);

        await Assert.That(applied.Count).IsEqualTo(Two);
        await Assert.That(applied[Zero]).IsNull();
        await Assert.That(applied[One]).IsNull();
    }

    /// <summary>Verifies the factories reject missing arguments.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task BitmapScaleHandlerFactories_RejectMissingArgumentsAsync()
    {
        var api = new RecordingDpiApi();
        using var installed = api.Install();
        using var dpiHandler = new DpiHandler();

        await Assert.That(static () => _ = CreateScaleHandler(null)).Throws<ArgumentNullException>();
        await Assert.That(() => _ = BitmapScaleHandler.Create<string, TrackedImage>(dpiHandler, null)).Throws<ArgumentNullException>();
        await Assert.That(() => _ = BitmapScaleHandler.WithComponentResourceManager<TrackedImage>(dpiHandler, null, null)).Throws<ArgumentNullException>();
    }

    /// <summary>Verifies indexed bitmaps are scaled to a bitmap that can be drawn on.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SimpleBitmapScaler_IndexedBitmap_KeepsPaletteColorsAsync()
    {
        using var bitmap = new Bitmap(Sixteen, Sixteen, PixelFormat.Format8bppIndexed);
        var palette = bitmap.Palette;
        palette.Entries[Zero] = Color.FromArgb(TwoHundredFiftyFive, Ten, Twenty, Thirty);
        bitmap.Palette = palette;

        using var scaled = BitmapScaleHandler.SimpleBitmapScaler(bitmap, OneHundredNinetyTwo);

        await Assert.That(scaled.Size).IsEqualTo(new(ThirtyTwo, ThirtyTwo));
        await Assert.That(scaled.PixelFormat).IsEqualTo(PixelFormat.Format32bppArgb);
        await Assert.That(scaled.GetPixel(Ten, Ten).ToArgb()).IsEqualTo(palette.Entries[Zero].ToArgb());
    }

    /// <summary>Verifies only pixel formats that can be drawn on are kept.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task GetDrawableFormat_KeepsOnlyDrawableFormatsAsync()
    {
        PixelFormat[] drawableFormats =
        [
            PixelFormat.Format16bppRgb555,
            PixelFormat.Format16bppRgb565,
            PixelFormat.Format24bppRgb,
            PixelFormat.Format32bppRgb,
            PixelFormat.Format32bppArgb,
            PixelFormat.Format32bppPArgb,
            PixelFormat.Format48bppRgb,
            PixelFormat.Format64bppArgb,
            PixelFormat.Format64bppPArgb,
        ];
        PixelFormat[] otherFormats =
        [
            PixelFormat.Undefined,
            PixelFormat.Format1bppIndexed,
            PixelFormat.Format4bppIndexed,
            PixelFormat.Format8bppIndexed,
            PixelFormat.Format16bppArgb1555,
            PixelFormat.Format16bppGrayScale,
        ];

        foreach (var format in drawableFormats)
        {
            await Assert.That(BitmapScaleHandler.GetDrawableFormat(format)).IsEqualTo(format);
        }

        foreach (var format in otherFormats)
        {
            await Assert.That(BitmapScaleHandler.GetDrawableFormat(format)).IsEqualTo(PixelFormat.Format32bppArgb);
        }
    }

    /// <summary>Verifies a source that cannot be drawn reports the failure.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SimpleBitmapScaler_LockedBitmap_ReportsFailureAsync()
    {
        using var bitmap = new Bitmap(Four, Four, PixelFormat.Format32bppArgb);
        var bitmapData = bitmap.LockBits(new(Zero, Zero, Four, Four), ImageLockMode.ReadWrite, PixelFormat.Format32bppArgb);
        try
        {
            await Assert.That(() => _ = BitmapScaleHandler.SimpleBitmapScaler(bitmap, OneHundredNinetyTwo)).ThrowsException();
        }
        finally
        {
            bitmap.UnlockBits(bitmapData);
        }
    }

    /// <summary>Ends a DPI handler.</summary>
    /// <param name="handler">The handler to end.</param>
    /// <param name="isDestroyed">A value indicating whether the window is destroyed. Otherwise the handler is disposed.</param>
    private static void End(DpiHandler handler, bool isDestroyed)
    {
        if (isDestroyed)
        {
            _ = handler.HandleWindowMessages(WindowMessageInfo.Create(One, (int)WindowsMessages.WM_DESTROY, 0L, 0L));
        }
        else
        {
            handler.Dispose();
        }
    }

    /// <summary>Creates a handler whose images record the DPI they were made for.</summary>
    /// <param name="dpiHandler">The DPI handler to follow.</param>
    /// <returns>The bitmap scale handler.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static BitmapScaleHandler<string, TrackedImage> CreateScaleHandler(DpiHandler dpiHandler) =>
        BitmapScaleHandler.Create<string, TrackedImage>(dpiHandler, static (_, dpi) => new(dpi));

    /// <summary>Creates a handler that records the images of its provider and scales them.</summary>
    /// <param name="dpiHandler">The DPI handler to follow.</param>
    /// <param name="provided">Receives each image of the provider.</param>
    /// <param name="scaler">The function that scales an image.</param>
    /// <returns>The bitmap scale handler.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static BitmapScaleHandler<string, TrackedImage> CreateScaleHandler(
        DpiHandler dpiHandler,
        List<TrackedImage> provided,
        Func<TrackedImage, int, TrackedImage> scaler) =>
        BitmapScaleHandler.Create(
            dpiHandler,
            (string _, int dpi) =>
            {
                TrackedImage image = new(dpi);
                provided.Add(image);
                return image;
            },
            scaler);

    /// <summary>Records the DPI of an image and its disposal.</summary>
    /// <param name="dpi">The DPI the image was made for.</param>
    private sealed class TrackedImage(int dpi) : IDisposable
    {
        /// <summary>Gets the DPI the image was made for.</summary>
        internal int Dpi { get; } = dpi;

        /// <summary>Gets the number of disposals.</summary>
        internal int DisposeCount { get; private set; }

        /// <summary>Gets a value indicating whether the image has been disposed.</summary>
        internal bool IsDisposed => DisposeCount > 0;

        /// <inheritdoc />
        public void Dispose() => DisposeCount++;
    }
}
