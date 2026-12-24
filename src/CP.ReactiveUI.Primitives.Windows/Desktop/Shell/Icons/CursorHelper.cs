// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Drawing.Drawing2D;
using CP.ReactiveUI.Primitives.Windows.Native.Gdi.Enums;
using CP.ReactiveUI.Primitives.Windows.Native.Gdi.Structs;
using CP.ReactiveUI.Primitives.Windows.Native.Structs.PixelFormats;
using CP.ReactiveUI.Primitives.Windows.Native.UserInterface.SafeHandles;
using Microsoft.Win32;

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Icons;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.Shell.Icons;
#endif
/// <summary>Helper methods for using cursor information.</summary>
public static class CursorHelper
{
    /// <summary>The default cursor size in pixels.</summary>
    private const int DefaultCursorSize = 32;

    /// <summary>The base DPI used for scaling calculations.</summary>
    private const int DpiScaleBase = 96;

    /// <summary>The divisor for monochrome mask bitmap height.</summary>
    private const int MonochromeMaskHeightDivisor = 2;

    /// <summary>The divisor that gives the half of a divisor, which is added before a division to round its result.</summary>
    private const int RoundingDivisor = 2;

    /// <summary>The bit count in a 32-bit pixel.</summary>
    private const int ThirtyTwoBitPixel = 32;

    /// <summary>Reads the configured cursor base size.</summary>
    private static Func<int?> _cursorBaseSizeProvider = ReadConfiguredCursorBaseSize;

    /// <summary>Retrieves the current cursor information.</summary>
    private static CursorInfoProvider _cursorInfoProvider = User32Api.GetCursorInfo;

    /// <summary>Retrieves extended cursor icon information.</summary>
    private static CursorIconInfoProvider _cursorIconInfoProvider = NativeIconMethods.GetIconInfoEx;

    /// <summary>Captures the current cursor layers.</summary>
    private static CursorCaptureOperation _cursorCaptureOperation = CaptureCurrentCursor;

    /// <summary>Renders native cursor handles into bitmaps.</summary>
    private static CursorBitmapRenderer _cursorBitmapRenderer = BitmapFromHIcon;

    /// <summary>Creates mask layers for alpha-less cursor color bitmaps.</summary>
    private static CursorMaskLayerProvider _cursorMaskLayerProvider = CreateCursorMaskLayer;

    /// <summary>Gets the base size of the mouse cursor, in pixels, as configured by the user in the system settings.</summary>
    /// <returns>The size of the mouse cursor in pixels. Returns 32 if the value cannot be retrieved from the system settings.</returns>
    /// <remarks>This method reads the 'CursorBaseSize' value from the Windows Registry under 'Control
    /// Panel\Cursors'. If the value is not found or an error occurs while accessing the registry, a default size of 32
    /// pixels is returned.</remarks>
    public static int GetCursorBaseSize()
    {
        try
        {
            var num = _cursorBaseSizeProvider();
            if (num.HasValue)
            {
                return num.GetValueOrDefault();
            }
        }
        catch (SystemException)
        {
        }

        return DefaultCursorSize;
    }

    /// <summary>Attempts to retrieve information about the current cursor and capture its visual and positional properties.</summary>
    /// <param name="result">When this method returns, contains a CapturedCursor instance populated with details about the current cursor,
    /// including its size, hotspot, and image layers. This parameter is passed uninitialized.</param>
    /// <returns>true if the current cursor information was successfully retrieved and captured; otherwise, false.</returns>
    /// <remarks>This method captures both system and custom cursors, ensuring the cursor is visible before
    /// extracting its details. For system cursors, it attempts to load a high-DPI version to improve image quality. The
    /// captured information includes the cursor's size, hotspot, and image layers, which can be used for further
    /// processing or display.</remarks>
    public static bool TryGetCurrentCursor(out CapturedCursor result)
    {
        result = new();
        if (!TryGetVisibleCursor(out var cursorHandle))
        {
            return false;
        }

        var iconInfo = IconInfoEx.Create();
        if (!_cursorIconInfoProvider(cursorHandle, ref iconInfo))
        {
            return false;
        }

        try
        {
            _cursorCaptureOperation(result, cursorHandle, in iconInfo);
        }
        finally
        {
            iconInfo.Dispose();
        }

        return true;
    }

    /// <summary>Extracts a 32-bit color bitmap from a native handle and determines whether the bitmap contains an alpha channel.</summary>
    /// <param name="colorBitmapHandle">A handle to the native color bitmap to extract. Must not be zero.</param>
    /// <param name="width">The width, in pixels, of the bitmap to extract. Must be greater than zero.</param>
    /// <param name="height">The height, in pixels, of the bitmap to extract. Must be greater than zero.</param>
    /// <param name="hasAlpha">When the method returns, contains a value indicating whether the extracted bitmap includes an alpha channel.</param>
    /// <returns>A 32-bit color bitmap representing the extracted image, or null if extraction fails or the parameters are
    /// invalid.</returns>
    /// <remarks>The returned bitmap has a premultiplied alpha channel. Its colors are multiplied by the alpha of the
    /// source bitmap, which Windows stores with straight alpha. If the source bitmap does not contain an alpha channel,
    /// the method forces all pixels to be fully opaque.</remarks>
    public static Bitmap ExtractRawColorBitmap(SafeHBitmapHandle colorBitmapHandle, int width, int height, out bool hasAlpha)
    {
        hasAlpha = false;
        if (colorBitmapHandle.IsInvalid || width <= 0 || height <= 0)
        {
            return null;
        }

        Bitmap bmp = new(width, height, PixelFormat.Format32bppPArgb);
        var data = bmp.LockBits(new(0, 0, width, height), ImageLockMode.ReadWrite, PixelFormat.Format32bppPArgb);
        checked
        {
            var bitmapInfoHeader = BitmapInfoHeader.Create(width, -height, ThirtyTwoBitPixel);
            bitmapInfoHeader.SizeImage = 0U;
            using var deviceContextHandle = SafeWindowDcHandle.FromWindowClientArea(IntPtr.Zero);
            var copiedScanLines = Gdi32Api.GetDIBits(deviceContextHandle, colorBitmapHandle, 0U, (uint)height, data.Scan0, ref bitmapInfoHeader, DibColors.RgbColors);
            return CreateRawColorBitmap(copiedScanLines, bmp, data, width, height, out hasAlpha);
        }
    }

    /// <summary>Creates a bitmap image from the specified Windows icon handle at the given size.</summary>
    /// <param name="iconHandle">A handle to the icon to convert. This parameter must not be zero or invalid.</param>
    /// <param name="width">The width, in pixels, of the resulting bitmap. Must be a positive integer.</param>
    /// <param name="height">The height, in pixels, of the resulting bitmap. Must be a positive integer.</param>
    /// <returns>A bitmap object that represents the icon handle rendered at the specified size.</returns>
    /// <remarks>The resulting bitmap is initialized with a transparent background before the icon is drawn.
    /// Ensure that the provided icon handle is valid and that the size parameter is appropriate for the intended
    /// use.</remarks>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Bitmap BitmapFromHIcon(IntPtr iconHandle, int width, int height) => BitmapFromHIcon(iconHandle, width, height, DrawIconExFlags.DI_NORMAL, PixelFormat.Undefined);

    /// <summary>Creates a bitmap image from the specified Windows icon handle at the given size.</summary>
    /// <param name="iconHandle">A handle to the icon to convert. This parameter must not be zero or invalid.</param>
    /// <param name="width">The width, in pixels, of the resulting bitmap. Must be a positive integer.</param>
    /// <param name="height">The height, in pixels, of the resulting bitmap. Must be a positive integer.</param>
    /// <param name="flags">The draw flags.</param>
    /// <returns>A bitmap object that represents the icon handle rendered at the specified size.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Bitmap BitmapFromHIcon(IntPtr iconHandle, int width, int height, DrawIconExFlags flags) => BitmapFromHIcon(iconHandle, width, height, flags, PixelFormat.Undefined);

    /// <summary>Creates a bitmap image from the specified Windows icon handle at the given size.</summary>
    /// <param name="iconHandle">A handle to the icon to convert. This parameter must not be zero or invalid.</param>
    /// <param name="width">The width, in pixels, of the resulting bitmap. Must be a positive integer.</param>
    /// <param name="height">The height, in pixels, of the resulting bitmap. Must be a positive integer.</param>
    /// <param name="flags">The draw flags.</param>
    /// <param name="pixelFormat">The target pixel format.</param>
    /// <returns>A bitmap object that represents the icon handle rendered at the specified size.</returns>
    public static Bitmap BitmapFromHIcon(IntPtr iconHandle, int width, int height, DrawIconExFlags flags, PixelFormat pixelFormat)
    {
        var format = GetIconBitmapPixelFormat(flags, pixelFormat);
        Bitmap bmp = new(width, height, format);
        using var g = Graphics.FromImage(bmp);
        if (format == PixelFormat.Format24bppRgb)
        {
            if (flags == DrawIconExFlags.DI_MASK)
            {
                g.Clear(Color.White);
            }
            else
            {
                g.Clear(Color.Black);
            }
        }
        else
        {
            g.Clear(Color.Transparent);
        }

        _ = NativeIconMethods.DrawIconEx(new(
            g.GetHdc(),
            (Left: 0, Top: 0),
            iconHandle,
            (Width: width, Height: height),
            0,
            IntPtr.Zero,
            flags));
        g.ReleaseHdc();
        return bmp;
    }

    /// <summary>Determines whether the specified module name corresponds to a known system cursor provider.</summary>
    /// <param name="moduleName">The name of the module to check. This parameter cannot be null or empty.</param>
    /// <returns>true if the module name is associated with a standard Windows system cursor provider; otherwise, false.</returns>
    /// <remarks>This method checks for common Windows system cursor sources, such as 'user32.dll', the
    /// Windows cursors directory, and 'main.cpl' (mouse settings).</remarks>
    public static bool IsSystemCursor(string moduleName)
    {
        if (string.IsNullOrEmpty(moduleName))
        {
            return false;
        }

        var lower = moduleName.ToLowerInvariant();
        return lower.Contains("user32")
            || lower.Contains("\\windows\\cursors\\")
            || lower.Contains("main.cpl");
    }

    /// <summary>
    /// Draws the specified cursor image onto the provided graphics context at the given position, applying appropriate
    /// blending techniques based on the cursor type.
    /// </summary>
    /// <param name="targetGraphics">The graphics context where the cursor will be drawn. This must not be null.</param>
    /// <param name="cursor">The cursor to be drawn. Nothing is drawn when it is null or has no color layer.</param>
    /// <param name="position">The position of the upper left corner of the cursor. Subtract the hotspot of the cursor from the mouse
    /// position to draw the cursor where Windows shows it.</param>
    /// <exception cref="T:System.ArgumentNullException"><paramref name="targetGraphics" /> is <see langword="null" />.</exception>
    /// <remarks>This method supports both modern system cursors and legacy XOR/mask cursors, utilizing
    /// different drawing strategies based on the cursor's properties. It handles transparency and blending
    /// appropriately for each case.</remarks>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void DrawCursorOnGraphics(Graphics targetGraphics, CapturedCursor cursor, NativePoint position) => DrawCursorOnGraphics(targetGraphics, cursor, position, default(NativeSize));

    /// <summary>
    /// Draws the specified cursor image onto the provided graphics context at the given position, applying appropriate
    /// blending techniques based on the cursor type.
    /// </summary>
    /// <param name="targetGraphics">The graphics context where the cursor will be drawn. This must not be null.</param>
    /// <param name="cursor">The cursor to be drawn. Nothing is drawn when it is null or has no color layer.</param>
    /// <param name="position">The position of the upper left corner of the cursor. The hotspot of the cursor is not subtracted.</param>
    /// <param name="destinationSize">The destination size. If empty, uses the cursor's natural size.</param>
    /// <exception cref="T:System.ArgumentNullException"><paramref name="targetGraphics" /> is <see langword="null" />.</exception>
    public static void DrawCursorOnGraphics(Graphics targetGraphics, CapturedCursor cursor, NativePoint position, NativeSize destinationSize)
    {
        Throw.IfNull(targetGraphics);
        if (cursor is null || cursor.ColorLayer is null)
        {
            return;
        }

        var (x, y) = position;
        var sourceWidth = cursor.Size.Width;
        var sourceHeight = cursor.Size.Height;
        if (destinationSize.IsEmpty)
        {
            destinationSize = new(sourceWidth, sourceHeight);
        }

        if (cursor.MaskLayer is null)
        {
            var state = targetGraphics.Save();
            targetGraphics.SmoothingMode = SmoothingMode.HighQuality;
            targetGraphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
            targetGraphics.CompositingQuality = CompositingQuality.HighQuality;
            targetGraphics.PixelOffsetMode = PixelOffsetMode.Half;
            using ImageAttributes wrapMode = new();
            wrapMode.SetWrapMode(WrapMode.TileFlipXY);
            targetGraphics.DrawImage(
                image: cursor.ColorLayer,
                destRect: new(x, y, destinationSize.Width, destinationSize.Height),
                srcX: 0,
                srcY: 0,
                srcWidth: sourceWidth,
                srcHeight: sourceHeight,
                srcUnit: GraphicsUnit.Pixel,
                imageAttr: wrapMode);

            targetGraphics.Restore(state);
            return;
        }

        Point[] corners = [new(x, y), new(x + destinationSize.Width, y + destinationSize.Height)];
        targetGraphics.TransformPoints(CoordinateSpace.Device, CoordinateSpace.World, corners);
        Rectangle deviceBounds = new(corners[0], new(corners[1].X - corners[0].X, corners[1].Y - corners[0].Y));
        using var hdcDest = SafeGraphicsDcHandle.FromGraphics(targetGraphics);
        using var hdcSrc = Gdi32Api.CreateCompatibleDC(hdcDest);
        using SafeHBitmapHandle hbmMask = new(cursor.MaskLayer.GetHbitmap());
        var hbmOld = Gdi32Api.SelectObject(hdcSrc, hbmMask);
        ThrowIfObjectSelectionFailed(hbmOld.IsInvalid, Marshal.GetLastWin32Error());

        ThrowIfRasterOperationFailed(
            Gdi32Api.StretchBlt(hdcDest, deviceBounds, hdcSrc, new(0, 0, sourceWidth, sourceHeight), RasterOperations.SourceAnd),
            Marshal.GetLastWin32Error());

        using SafeHBitmapHandle hbmColor = new(cursor.ColorLayer.GetHbitmap());
        _ = Gdi32Api.SelectObject(hdcSrc, hbmColor);
        ThrowIfRasterOperationFailed(
            Gdi32Api.StretchBlt(hdcDest, deviceBounds, hdcSrc, new(0, 0, sourceWidth, sourceHeight), RasterOperations.SourceInvert),
            Marshal.GetLastWin32Error());

        _ = Gdi32Api.SelectObject(hdcSrc, hbmOld);
    }

    /// <summary>
    /// Draws a captured cursor onto a bitmap at the specified position using pixel-level bitmap operations.
    /// This method is more reliable than DrawCursorOnGraphics when working directly with Bitmap objects.
    /// </summary>
    /// <param name="targetBitmap">The bitmap to draw the cursor onto.</param>
    /// <param name="cursor">The captured cursor data to draw. Nothing is drawn when it is null or has no color layer.</param>
    /// <param name="position">The position of the upper left corner of the cursor. Subtract the hotspot of the cursor from the mouse
    /// position to draw the cursor where Windows shows it.</param>
    /// <exception cref="T:System.ArgumentNullException"><paramref name="targetBitmap" /> is <see langword="null" />.</exception>
    /// <exception cref="T:System.NotSupportedException">Thrown when the target bitmap's pixel format is not supported.</exception>
    /// <remarks>
    /// This method uses typed Span-based pixel access (Bgra32/Bgr24) for efficient and readable bitmap manipulation.
    /// It supports both modern alpha-blended cursors and legacy XOR/mask cursors. For legacy cursors, it properly
    /// applies the AND mask followed by the XOR operation to achieve the correct visual effect.
    /// <example>
    /// Basic usage:
    /// <code>
    /// // Capture the current cursor
    /// if (CursorHelper.TryGetCurrentCursor(out var cursor))
    /// {
    ///     // Create or use an existing bitmap
    ///     var bitmap = new Bitmap(800, 600, PixelFormat.Format32bppArgb);
    ///     // Draw the cursor at position (100, 100)
    ///     CursorHelper.DrawCursorOnBitmap(bitmap, cursor, new NativePoint(100, 100));
    ///     // Optionally scale the cursor
    ///     CursorHelper.DrawCursorOnBitmap(bitmap, cursor, new NativePoint(200, 200), new NativeSize(64, 64));
    ///     cursor.Dispose();
    /// }
    /// </code>
    /// </example>
    /// </remarks>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static void DrawCursorOnBitmap(Bitmap targetBitmap, CapturedCursor cursor, NativePoint position) => DrawCursorOnBitmap(targetBitmap, cursor, position, default(NativeSize));

    /// <summary>
    /// Draws a captured cursor onto a bitmap at the specified position using pixel-level bitmap operations.
    /// This method is more reliable than DrawCursorOnGraphics when working directly with Bitmap objects.
    /// </summary>
    /// <param name="targetBitmap">The bitmap to draw the cursor onto.</param>
    /// <param name="cursor">The captured cursor data to draw. Nothing is drawn when it is null or has no color layer.</param>
    /// <param name="position">The position of the upper left corner of the cursor. The hotspot of the cursor is not subtracted.</param>
    /// <param name="destinationSize">The destination size. If empty, uses the cursor's natural size.</param>
    /// <exception cref="T:System.ArgumentNullException"><paramref name="targetBitmap" /> is <see langword="null" />.</exception>
    /// <exception cref="T:System.NotSupportedException">Thrown when the target bitmap's pixel format is not supported.</exception>
    public static void DrawCursorOnBitmap(Bitmap targetBitmap, CapturedCursor cursor, NativePoint position, NativeSize destinationSize)
    {
        Throw.IfNull(targetBitmap);
        if (cursor is null || cursor.ColorLayer is null)
        {
            return;
        }

        var (x, y) = position;
        var sourceWidth = cursor.Size.Width;
        var sourceHeight = cursor.Size.Height;
        if (destinationSize.IsEmpty)
        {
            destinationSize = new(sourceWidth, sourceHeight);
        }

        var needsScaling = destinationSize.Width != sourceWidth || destinationSize.Height != sourceHeight;
        if (cursor.MaskLayer is null)
        {
            DrawScaledAlphaCursorOnBitmap(targetBitmap, cursor.ColorLayer, destinationSize, x, y, needsScaling);
        }
        else
        {
            DrawScaledMaskedCursorOnBitmap(targetBitmap, cursor, destinationSize, x, y, needsScaling);
        }
    }

    /// <summary>Replaces the cursor base size provider for deterministic tests.</summary>
    /// <param name="provider">The replacement provider.</param>
    /// <returns>The previous provider.</returns>
    internal static Func<int?> SetCursorBaseSizeProviderForTesting(Func<int?> provider)
    {
        Throw.IfNull(provider);
        var cursorBaseSizeProvider = _cursorBaseSizeProvider;
        _cursorBaseSizeProvider = provider;
        return cursorBaseSizeProvider;
    }

    /// <summary>Replaces the cursor information provider for deterministic tests.</summary>
    /// <param name="provider">The replacement provider.</param>
    /// <returns>The previous provider.</returns>
    internal static CursorInfoProvider SetCursorInfoProviderForTesting(CursorInfoProvider provider)
    {
        Throw.IfNull(provider);
        var cursorInfoProvider = _cursorInfoProvider;
        _cursorInfoProvider = provider;
        return cursorInfoProvider;
    }

    /// <summary>Replaces the cursor icon information provider for deterministic tests.</summary>
    /// <param name="provider">The replacement provider.</param>
    /// <returns>The previous provider.</returns>
    internal static CursorIconInfoProvider SetCursorIconInfoProviderForTesting(CursorIconInfoProvider provider)
    {
        Throw.IfNull(provider);
        var cursorIconInfoProvider = _cursorIconInfoProvider;
        _cursorIconInfoProvider = provider;
        return cursorIconInfoProvider;
    }

    /// <summary>Replaces the cursor layer capture operation for deterministic tests.</summary>
    /// <param name="operation">The replacement operation.</param>
    /// <returns>The previous operation.</returns>
    internal static CursorCaptureOperation SetCursorCaptureOperationForTesting(CursorCaptureOperation operation)
    {
        Throw.IfNull(operation);
        var cursorCaptureOperation = _cursorCaptureOperation;
        _cursorCaptureOperation = operation;
        return cursorCaptureOperation;
    }

    /// <summary>Replaces the cursor bitmap renderer for deterministic tests.</summary>
    /// <param name="renderer">The replacement renderer.</param>
    /// <returns>The previous renderer.</returns>
    internal static CursorBitmapRenderer SetCursorBitmapRendererForTesting(CursorBitmapRenderer renderer)
    {
        Throw.IfNull(renderer);
        var cursorBitmapRenderer = _cursorBitmapRenderer;
        _cursorBitmapRenderer = renderer;
        return cursorBitmapRenderer;
    }

    /// <summary>Replaces the cursor mask-layer provider for deterministic tests.</summary>
    /// <param name="provider">The replacement provider.</param>
    /// <returns>The previous provider.</returns>
    internal static CursorMaskLayerProvider SetCursorMaskLayerProviderForTesting(CursorMaskLayerProvider provider)
    {
        Throw.IfNull(provider);
        var cursorMaskLayerProvider = _cursorMaskLayerProvider;
        _cursorMaskLayerProvider = provider;
        return cursorMaskLayerProvider;
    }

    /// <summary>Throws when selecting a source bitmap into a graphics context failed.</summary>
    /// <param name="selectionFailed">A value indicating whether the native selection failed.</param>
    /// <param name="errorCode">The native error code to include in the exception.</param>
    /// <exception cref="Win32Exception">Thrown when <c>selectionFailed</c>.</exception>
    internal static void ThrowIfObjectSelectionFailed(bool selectionFailed, int errorCode)
    {
        if (selectionFailed)
        {
            throw new Win32Exception(errorCode);
        }
    }

    /// <summary>Throws when a cursor raster operation failed.</summary>
    /// <param name="operationSucceeded">A value indicating whether the native raster operation succeeded.</param>
    /// <param name="errorCode">The native error code to include in the exception.</param>
    /// <exception cref="Win32Exception">Thrown when <c>!operationSucceeded</c>.</exception>
    internal static void ThrowIfRasterOperationFailed(bool operationSucceeded, int errorCode)
    {
        if (!operationSucceeded)
        {
            throw new Win32Exception(errorCode);
        }
    }

    /// <summary>Captures cursor layers from already-retrieved native cursor information.</summary>
    /// <param name="result">The captured cursor to populate.</param>
    /// <param name="cursorHandle">The cursor handle.</param>
    /// <param name="iconInfo">The icon information.</param>
    internal static void CaptureCurrentCursor(CapturedCursor result, IntPtr cursorHandle, in IconInfoEx iconInfo)
    {
        Throw.IfNull(result);
        var baseSize = GetCursorBaseSize();
        var dpi = NativeDpiMethods.GetDpiForSystem();
        var targetWidth = checked((int)((float)baseSize * ((float)dpi / DpiScaleBase)));
        NativeSize targetSize = new(targetWidth, targetWidth);
        var isCursorEnlarged = baseSize > DefaultCursorSize;
        var loadedCursorHandle = LoadSystemCursor(in iconInfo, targetSize);
        if (loadedCursorHandle == IntPtr.Zero)
        {
            CaptureSelectedCursor(result, cursorHandle, in iconInfo, targetSize, isCursorEnlarged);
            return;
        }

        var loadedIconInfo = IconInfoEx.Create();
        try
        {
            if (_cursorIconInfoProvider(loadedCursorHandle, ref loadedIconInfo))
            {
                CaptureSelectedCursor(result, loadedCursorHandle, in loadedIconInfo, targetSize, isCursorEnlarged);
            }
            else
            {
                CaptureSelectedCursor(result, cursorHandle, in iconInfo, targetSize, isCursorEnlarged);
            }
        }
        finally
        {
            loadedIconInfo.Dispose();
            _ = User32Api.DestroyCursor(loadedCursorHandle);
        }
    }

    /// <summary>Converts a configured registry value to a cursor base size.</summary>
    /// <param name="value">The registry value.</param>
    /// <returns>The configured size, or <see langword="null" /> when the value is not an integer.</returns>
    internal static int? GetConfiguredCursorBaseSize(object value) => value is int size ? size : null;

    /// <summary>
    /// Finalizes a raw cursor bitmap after its native pixels have been copied. The copied colors have straight alpha and are
    /// multiplied by it, and a bitmap without any alpha becomes opaque.
    /// </summary>
    /// <param name="copiedScanLines">The number of scan lines copied by the native operation.</param>
    /// <param name="bitmap">The locked destination bitmap with a premultiplied pixel format.</param>
    /// <param name="bitmapData">The bitmap lock data.</param>
    /// <param name="width">The bitmap width.</param>
    /// <param name="height">The bitmap height.</param>
    /// <param name="hasAlpha">Receives whether any copied pixel has alpha.</param>
    /// <returns>The finalized bitmap, or <see langword="null" /> when no scan lines were copied.</returns>
    internal static unsafe Bitmap CreateRawColorBitmap(
        int copiedScanLines,
        Bitmap bitmap,
        BitmapData bitmapData,
        int width,
        int height,
        out bool hasAlpha)
    {
        hasAlpha = false;
        if (copiedScanLines == 0)
        {
            bitmap.UnlockBits(bitmapData);
            bitmap.Dispose();
            return null;
        }

        Span<Bgra32> pixels = new((void*)bitmapData.Scan0, checked(width * height));
        foreach (ref readonly var pixel in pixels)
        {
            if (pixel.A == 0)
            {
                continue;
            }

            hasAlpha = true;
            break;
        }

        foreach (ref var pixel in pixels)
        {
            pixel = hasAlpha ? Premultiply(pixel) : new(pixel.R, pixel.G, pixel.B);
        }

        bitmap.UnlockBits(bitmapData);
        return bitmap;
    }

    /// <summary>Creates the optional mask layer for a captured cursor.</summary>
    /// <param name="hasAlpha">A value indicating whether the cursor color layer has alpha.</param>
    /// <param name="cursorHandle">The native cursor handle.</param>
    /// <param name="targetSize">The requested mask-layer size.</param>
    /// <returns>The mask layer, or <see langword="null" /> when alpha makes it unnecessary.</returns>
    internal static Bitmap CreateMaskLayer(bool hasAlpha, IntPtr cursorHandle, NativeSize targetSize) =>
        hasAlpha ? null : _cursorMaskLayerProvider(cursorHandle, targetSize.Width, targetSize.Height);

    /// <summary>Gets a cursor bitmap width from a native bitmap-information result.</summary>
    /// <param name="copiedBytes">The byte count returned by the native operation.</param>
    /// <param name="bitmapWidth">The width from the native bitmap information.</param>
    /// <returns>The bitmap width, or the default cursor size when no information was copied.</returns>
    internal static int GetBitmapWidth(int copiedBytes, int bitmapWidth) =>
        copiedBytes <= 0 ? DefaultCursorSize : bitmapWidth;

    /// <summary>Reads the cursor base size configured by Windows.</summary>
    /// <returns>The configured cursor base size, or <see langword="null" /> when unavailable.</returns>
    private static int? ReadConfiguredCursorBaseSize()
    {
        using var key = Registry.CurrentUser.OpenSubKey("Control Panel\\Cursors");
        return GetConfiguredCursorBaseSize(RegistryValueReader.GetValue(key, "CursorBaseSize"));
    }

    /// <summary>Draws a scaled alpha cursor on a bitmap.</summary>
    /// <param name="targetBitmap">The target bitmap.</param>
    /// <param name="cursorBitmap">The cursor bitmap.</param>
    /// <param name="destinationSize">The destination size.</param>
    /// <param name="x">The destination x-coordinate.</param>
    /// <param name="y">The destination y-coordinate.</param>
    /// <param name="needsScaling">A value indicating whether scaling is required.</param>
    private static void DrawScaledAlphaCursorOnBitmap(Bitmap targetBitmap, Bitmap cursorBitmap, NativeSize destinationSize, int x, int y, bool needsScaling)
    {
        var cursorToUse = cursorBitmap;
        if (needsScaling)
        {
            cursorToUse = new(cursorBitmap, destinationSize.Width, destinationSize.Height);
        }

        try
        {
            DrawAlphaCursorOnBitmap(targetBitmap, cursorToUse, x, y);
        }
        finally
        {
            if (needsScaling && cursorToUse != cursorBitmap)
            {
                cursorToUse.Dispose();
            }
        }
    }

    /// <summary>Draws a scaled masked cursor on a bitmap.</summary>
    /// <param name="targetBitmap">The target bitmap.</param>
    /// <param name="cursor">The captured cursor.</param>
    /// <param name="destinationSize">The destination size.</param>
    /// <param name="x">The destination x-coordinate.</param>
    /// <param name="y">The destination y-coordinate.</param>
    /// <param name="needsScaling">A value indicating whether scaling is required.</param>
    private static void DrawScaledMaskedCursorOnBitmap(Bitmap targetBitmap, CapturedCursor cursor, NativeSize destinationSize, int x, int y, bool needsScaling)
    {
        var scaledColor = cursor.ColorLayer;
        var scaledMask = cursor.MaskLayer;
        if (needsScaling)
        {
            scaledColor = new(cursor.ColorLayer, destinationSize.Width, destinationSize.Height);
            scaledMask = new(cursor.MaskLayer, destinationSize.Width, destinationSize.Height);
        }

        try
        {
            DrawMaskedCursorOnBitmap(targetBitmap, scaledColor, scaledMask, x, y);
        }
        finally
        {
            if (needsScaling)
            {
                if (scaledColor != cursor.ColorLayer)
                {
                    scaledColor.Dispose();
                }

                if (scaledMask != cursor.MaskLayer)
                {
                    scaledMask.Dispose();
                }
            }
        }
    }

    /// <summary>Captures the size, the hotspot and the layers of the selected cursor.</summary>
    /// <param name="result">The captured cursor to update.</param>
    /// <param name="cursorHandle">The handle of the selected cursor.</param>
    /// <param name="iconInfo">The native icon information of the selected cursor.</param>
    /// <param name="targetSize">The target size.</param>
    /// <param name="isCursorEnlarged">A value indicating whether the cursor is enlarged.</param>
    private static void CaptureSelectedCursor(CapturedCursor result, IntPtr cursorHandle, in IconInfoEx iconInfo, NativeSize targetSize, bool isCursorEnlarged)
    {
        var nativeSize = GetNativeCursorSize(in iconInfo, targetSize);
        var isCustomCursor = nativeSize.Width != DefaultCursorSize || nativeSize.Height != DefaultCursorSize;
        ApplyCursorSize(result, in iconInfo, targetSize.Width, targetSize.Height, nativeSize, isCursorEnlarged, isCustomCursor);
        CaptureCursorLayers(result, in iconInfo, cursorHandle, isCustomCursor);
    }

    /// <summary>Applies the captured cursor size and hotspot.</summary>
    /// <param name="result">The captured cursor to update.</param>
    /// <param name="iconInfo">The native icon information.</param>
    /// <param name="targetWidth">The target width.</param>
    /// <param name="targetHeight">The target height.</param>
    /// <param name="nativeSize">The native cursor size.</param>
    /// <param name="isCursorEnlarged">A value indicating whether the cursor is enlarged.</param>
    /// <param name="isCustomCursor">A value indicating whether the cursor is custom-sized.</param>
    private static void ApplyCursorSize(CapturedCursor result, in IconInfoEx iconInfo, int targetWidth, int targetHeight, NativeSize nativeSize, bool isCursorEnlarged, bool isCustomCursor)
    {
        if (!isCursorEnlarged || isCustomCursor)
        {
            result.HotSpot = iconInfo.Hotspot;
            result.Size = nativeSize;
            return;
        }

        var handleWidth = GetMaskWidth(in iconInfo);
        var scale = (float)targetWidth / (float)handleWidth;
        result.HotSpot = checked(new NativePoint((int)((float)iconInfo.Hotspot.X * scale), (int)((float)iconInfo.Hotspot.Y * scale)));
        result.Size = new(targetWidth, targetHeight);
    }

    /// <summary>Captures cursor color and mask layers at the size of the captured cursor.</summary>
    /// <param name="result">The captured cursor to update.</param>
    /// <param name="iconInfo">The native icon information.</param>
    /// <param name="cursorHandle">The cursor handle.</param>
    /// <param name="isCustomCursor">A value indicating whether the cursor is custom-sized.</param>
    private static void CaptureCursorLayers(CapturedCursor result, in IconInfoEx iconInfo, IntPtr cursorHandle, bool isCustomCursor)
    {
        var size = result.Size;
        using var colorBitmapHandle = iconInfo.ColorBitmapHandle;
        if (colorBitmapHandle.IsInvalid)
        {
            result.ColorLayer = BitmapFromHIcon(cursorHandle, size.Width, size.Height, DrawIconExFlags.DI_IMAGE, PixelFormat.Format24bppRgb);
            result.MaskLayer = BitmapFromHIcon(cursorHandle, size.Width, size.Height, DrawIconExFlags.DI_MASK, PixelFormat.Format24bppRgb);
            return;
        }

        if (!isCustomCursor)
        {
            result.ColorLayer = BitmapFromHIcon(cursorHandle, size.Width, size.Height);
            return;
        }

        result.ColorLayer = ExtractRawColorBitmap(colorBitmapHandle, size.Width, size.Height, out var hasAlpha);
        result.MaskLayer = CreateMaskLayer(hasAlpha, cursorHandle, size);
    }

    /// <summary>Creates a cursor mask bitmap through the native icon renderer.</summary>
    /// <param name="cursorHandle">The native cursor handle.</param>
    /// <param name="width">The requested mask width.</param>
    /// <param name="height">The requested mask height.</param>
    /// <returns>The rendered mask bitmap.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static Bitmap CreateCursorMaskLayer(IntPtr cursorHandle, int width, int height) =>
        _cursorBitmapRenderer(cursorHandle, width, height, DrawIconExFlags.DI_MASK);

    /// <summary>Gets the mask bitmap width.</summary>
    /// <param name="iconInfo">The native icon information.</param>
    /// <returns>The mask width.</returns>
    private static int GetMaskWidth(in IconInfoEx iconInfo)
    {
        using var maskBitmapHandle = iconInfo.BitmaskBitmapHandle;
        GdiBitmap maskInfo = default;
        var copiedBytes = Gdi32Api.GetObject(maskBitmapHandle, Marshal.SizeOf<GdiBitmap>(), ref maskInfo);
        return GetBitmapWidth(copiedBytes, maskInfo.Width);
    }

    /// <summary>Gets the size of a cursor from its bitmaps.</summary>
    /// <param name="iconInfo">The native icon information.</param>
    /// <param name="targetSize">The target size.</param>
    /// <returns>The cursor size, or the target size when Windows does not describe the bitmap.</returns>
    private static NativeSize GetNativeCursorSize(in IconInfoEx iconInfo, NativeSize targetSize)
    {
        using var colorBitmapHandle = iconInfo.ColorBitmapHandle;
        using var maskBitmapHandle = iconInfo.BitmaskBitmapHandle;
        var isMonochrome = colorBitmapHandle.IsInvalid;
        GdiBitmap bitmapInfo = default;
        if (Gdi32Api.GetObject(isMonochrome ? maskBitmapHandle : colorBitmapHandle, Marshal.SizeOf<GdiBitmap>(), ref bitmapInfo) <= 0)
        {
            return targetSize;
        }

        var height = isMonochrome
            ? bitmapInfo.Height / MonochromeMaskHeightDivisor
            : bitmapInfo.Height;
        return new(bitmapInfo.Width, height);
    }

    /// <summary>Loads a system cursor at the target size when possible.</summary>
    /// <param name="iconInfo">The native icon information.</param>
    /// <param name="targetSize">The target size.</param>
    /// <returns>The loaded cursor handle, which the caller must destroy, or zero.</returns>
    private static IntPtr LoadSystemCursor(in IconInfoEx iconInfo, NativeSize targetSize)
    {
        if (!IsSystemCursor(iconInfo.ModuleName) || string.IsNullOrEmpty(iconInfo.ModuleName))
        {
            return IntPtr.Zero;
        }

        return iconInfo.ResourceId == 0
            ? NativeCursorMethods.LoadImage(
                IntPtr.Zero,
                iconInfo.ModuleName,
                ImageType.IMAGE_CURSOR,
                targetSize.Width,
                targetSize.Height,
                LoadImageFlags.LR_LOADFROMFILE)
            : NativeCursorMethods.LoadImage(
                Kernel32Api.GetModuleHandle(iconInfo.ModuleName),
                (IntPtr)iconInfo.ResourceId,
                ImageType.IMAGE_CURSOR,
                targetSize.Width,
                targetSize.Height,
                LoadImageFlags.None);
    }

    /// <summary>Gets visible cursor information.</summary>
    /// <param name="cursorHandle">The cursor handle.</param>
    /// <returns><see langword="true" /> when the cursor is visible.</returns>
    private static bool TryGetVisibleCursor(out IntPtr cursorHandle)
    {
        cursorHandle = IntPtr.Zero;
        var cursorInfo = CursorInfo.Create();
        if (!_cursorInfoProvider(ref cursorInfo) || !cursorInfo.IsShowing)
        {
            return false;
        }

        cursorHandle = GetCursorHandle(cursorInfo.CursorHandle);
        return true;
    }

    /// <summary>Gets the raw cursor handle from a non-owned cursor reference.</summary>
    /// <param name="cursorHandle">The cursor reference handle.</param>
    /// <returns>The raw cursor handle.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static IntPtr GetCursorHandle(SafeCursorReferenceHandle cursorHandle) =>
        cursorHandle.UseNativeHandle(static nativeCursorHandle => nativeCursorHandle);

    /// <summary>Gets the bitmap pixel format for an icon draw operation.</summary>
    /// <param name="flags">The draw flags.</param>
    /// <param name="pixelFormat">The requested pixel format.</param>
    /// <returns>The resolved pixel format.</returns>
    private static PixelFormat GetIconBitmapPixelFormat(DrawIconExFlags flags, PixelFormat pixelFormat)
    {
        if (pixelFormat != PixelFormat.Undefined)
        {
            return pixelFormat;
        }

        return flags - 1 > DrawIconExFlags.DI_MASK
            ? PixelFormat.Format32bppArgb
            : PixelFormat.Format24bppRgb;
    }

    /// <summary>Gets a value indicating whether the pixel format is 32-bit.</summary>
    /// <param name="format">The pixel format.</param>
    /// <returns><see langword="true" /> when the format is 32-bit.</returns>
    private static bool Is32BitFormat(PixelFormat format) =>
        format is PixelFormat.Format32bppRgb or PixelFormat.Format32bppArgb or PixelFormat.Format32bppPArgb;

    /// <summary>Draws a modern alpha-blended cursor onto a bitmap.</summary>
    /// <param name="targetBitmap">The target bitmap.</param>
    /// <param name="cursorBitmap">The cursor bitmap.</param>
    /// <param name="x">The destination x-coordinate.</param>
    /// <param name="y">The destination y-coordinate.</param>
    /// <exception cref="NotSupportedException">The target bitmap pixel format is not supported.</exception>
    private static void DrawAlphaCursorOnBitmap(Bitmap targetBitmap, Bitmap cursorBitmap, int x, int y)
    {
        Bitmap convertedBitmap = null;
        try
        {
            if (cursorBitmap.PixelFormat != PixelFormat.Format32bppArgb && cursorBitmap.PixelFormat != PixelFormat.Format32bppPArgb)
            {
                convertedBitmap = new(cursorBitmap.Width, cursorBitmap.Height, PixelFormat.Format32bppArgb);
                using (Graphics g = Graphics.FromImage(convertedBitmap))
                {
                    g.DrawImage(cursorBitmap, 0, 0, cursorBitmap.Width, cursorBitmap.Height);
                }

                cursorBitmap = convertedBitmap;
            }

            if (Is32BitFormat(targetBitmap.PixelFormat))
            {
                DrawAlphaCursor<Bgra32>(targetBitmap, cursorBitmap, x, y);
                return;
            }

            if (targetBitmap.PixelFormat == PixelFormat.Format24bppRgb)
            {
                DrawAlphaCursor<Bgr24>(targetBitmap, cursorBitmap, x, y);
                return;
            }

            throw new NotSupportedException($"Target bitmap format {targetBitmap.PixelFormat} is not supported.");
        }
        finally
        {
            convertedBitmap?.Dispose();
        }
    }

    /// <summary>Generic implementation for alpha-blended cursor drawing.</summary>
    /// <typeparam name="TTarget">The target pixel type.</typeparam>
    /// <param name="targetBitmap">The target bitmap.</param>
    /// <param name="cursorBitmap">The cursor bitmap.</param>
    /// <param name="x">The destination x-coordinate.</param>
    /// <param name="y">The destination y-coordinate.</param>
    private static void DrawAlphaCursor<TTarget>(Bitmap targetBitmap, Bitmap cursorBitmap, int x, int y)
        where TTarget : struct
    {
        checked
        {
            using BitmapAccessor<TTarget> targetAccessor = new(targetBitmap, readOnly: false);
            using BitmapAccessor<Bgra32> cursorAccessor = new(cursorBitmap, readOnly: true);
            var targetFormat = targetBitmap.PixelFormat;
            var cursorFormat = cursorBitmap.PixelFormat;
            for (var cy = 0; cy < cursorBitmap.Height; cy++)
            {
                var ty = y + cy;
                if (ty < 0 || ty >= targetAccessor.Height)
                {
                    continue;
                }

                var targetRow = targetAccessor.GetRowSpan(ty);
                var cursorRow = cursorAccessor.GetRowSpan(cy);
                for (var cx = 0; cx < cursorBitmap.Width; cx++)
                {
                    var tx = x + cx;
                    if (tx < 0 || tx >= targetAccessor.Width)
                    {
                        continue;
                    }

                    var cursorPixel = cursorRow[cx];
                    if (cursorPixel.A != 0)
                    {
                        BlendAlphaPixel(targetRow, tx, GetStraightPixel(cursorPixel, cursorFormat), targetFormat);
                    }
                }
            }
        }
    }

    /// <summary>Blends one alpha pixel into the target row.</summary>
    /// <typeparam name="TTarget">The target pixel type.</typeparam>
    /// <param name="targetRow">The target row.</param>
    /// <param name="targetIndex">The target pixel index.</param>
    /// <param name="cursorPixel">The cursor pixel with straight alpha.</param>
    /// <param name="targetFormat">The pixel format of the target, which tells how a 32-bit target stores its alpha.</param>
    private static void BlendAlphaPixel<TTarget>(Span<TTarget> targetRow, int targetIndex, Bgra32 cursorPixel, PixelFormat targetFormat)
        where TTarget : struct
    {
        if (typeof(TTarget) != typeof(Bgra32))
        {
            Bgr24.AlphaBlend(ref Unsafe.As<TTarget, Bgr24>(ref targetRow[targetIndex]), cursorPixel);
            return;
        }

        ref var target = ref Unsafe.As<TTarget, Bgra32>(ref targetRow[targetIndex]);
        switch (targetFormat)
        {
            case PixelFormat.Format32bppArgb:
            {
                Bgra32.AlphaBlend(ref target, cursorPixel);
                break;
            }

            case PixelFormat.Format32bppPArgb:
            {
                target = BlendPremultiplied(target, cursorPixel);
                break;
            }

            default:
            {
                Bgra32.AlphaBlendOpaque(ref target, cursorPixel);
                break;
            }
        }
    }

    /// <summary>Blends a pixel with straight alpha over a pixel with premultiplied alpha.</summary>
    /// <param name="target">The target pixel with premultiplied alpha.</param>
    /// <param name="source">The source pixel with straight alpha.</param>
    /// <returns>The blended pixel with premultiplied alpha.</returns>
    private static Bgra32 BlendPremultiplied(Bgra32 target, Bgra32 source)
    {
        var targetWeight = byte.MaxValue - source.A;
        return new(
            DivideByMaximum((source.R * source.A) + (target.R * targetWeight)),
            DivideByMaximum((source.G * source.A) + (target.G * targetWeight)),
            DivideByMaximum((source.B * source.A) + (target.B * targetWeight)),
            DivideByMaximum((source.A * byte.MaxValue) + (target.A * targetWeight)));
    }

    /// <summary>Multiplies the colors of a pixel by its alpha.</summary>
    /// <param name="pixel">The pixel with straight alpha.</param>
    /// <returns>The pixel with premultiplied alpha.</returns>
    private static Bgra32 Premultiply(Bgra32 pixel) => new(
        DivideByMaximum(pixel.R * pixel.A),
        DivideByMaximum(pixel.G * pixel.A),
        DivideByMaximum(pixel.B * pixel.A),
        pixel.A);

    /// <summary>Gets a pixel with straight alpha. The colors of a pixel with premultiplied alpha are divided by its alpha.</summary>
    /// <param name="pixel">The pixel.</param>
    /// <param name="format">The pixel format of its bitmap.</param>
    /// <returns>The pixel with straight alpha. The colors of a transparent pixel stay as they are.</returns>
    private static Bgra32 GetStraightPixel(Bgra32 pixel, PixelFormat format) =>
        format != PixelFormat.Format32bppPArgb || pixel.A == 0
            ? pixel
            : new(DivideByAlpha(pixel.R, pixel.A), DivideByAlpha(pixel.G, pixel.A), DivideByAlpha(pixel.B, pixel.A), pixel.A);

    /// <summary>Divides the product of two channel values by the largest channel value and rounds the result.</summary>
    /// <param name="product">The product, or a weighted sum with a total weight of the largest channel value.</param>
    /// <returns>The channel value.</returns>
    private static byte DivideByMaximum(int product) => (byte)((product + (byte.MaxValue / RoundingDivisor)) / byte.MaxValue);

    /// <summary>Divides a premultiplied color by its alpha and rounds the result.</summary>
    /// <param name="color">The premultiplied color.</param>
    /// <param name="alpha">The alpha, which is not zero.</param>
    /// <returns>The straight color.</returns>
    private static byte DivideByAlpha(byte color, byte alpha) =>
        (byte)Math.Min(byte.MaxValue, ((color * byte.MaxValue) + (alpha / RoundingDivisor)) / alpha);

    /// <summary>Draws a legacy cursor with mask using AND/XOR operations.</summary>
    /// <param name="targetBitmap">The target bitmap.</param>
    /// <param name="colorBitmap">The cursor color bitmap.</param>
    /// <param name="maskBitmap">The cursor mask bitmap.</param>
    /// <param name="x">The destination x-coordinate.</param>
    /// <param name="y">The destination y-coordinate.</param>
    /// <exception cref="NotSupportedException">The target bitmap pixel format is not supported.</exception>
    private static void DrawMaskedCursorOnBitmap(Bitmap targetBitmap, Bitmap colorBitmap, Bitmap maskBitmap, int x, int y)
    {
        if (Is32BitFormat(targetBitmap.PixelFormat))
        {
            DrawMaskedCursor<Bgra32>(targetBitmap, colorBitmap, maskBitmap, x, y);
            return;
        }

        if (targetBitmap.PixelFormat == PixelFormat.Format24bppRgb)
        {
            DrawMaskedCursor<Bgr24>(targetBitmap, colorBitmap, maskBitmap, x, y);
            return;
        }

        throw new NotSupportedException($"Target bitmap format {targetBitmap.PixelFormat} is not supported.");
    }

    /// <summary>Generic implementation for masked cursor drawing with AND/XOR operations.</summary>
    /// <typeparam name="TTarget">The target pixel type.</typeparam>
    /// <param name="targetBitmap">The target bitmap.</param>
    /// <param name="colorBitmap">The cursor color bitmap.</param>
    /// <param name="maskBitmap">The cursor mask bitmap.</param>
    /// <param name="x">The destination x-coordinate.</param>
    /// <param name="y">The destination y-coordinate.</param>
    private static void DrawMaskedCursor<TTarget>(Bitmap targetBitmap, Bitmap colorBitmap, Bitmap maskBitmap, int x, int y)
        where TTarget : struct
    {
        using BitmapAccessor<TTarget> targetAccessor = new(targetBitmap, readOnly: false);
        if (Is32BitFormat(colorBitmap.PixelFormat))
        {
            using BitmapAccessor<Bgra32> colorAccessor = new(colorBitmap, readOnly: true);
            ApplyMask(targetAccessor, colorAccessor, maskBitmap, x, y);
            return;
        }

        using BitmapAccessor<Bgr24> colorAccessor2 = new(colorBitmap, readOnly: true);
        ApplyMask(targetAccessor, colorAccessor2, maskBitmap, x, y);
    }

    /// <summary>Applies a mask bitmap through an accessor that matches its own pixel format.</summary>
    /// <typeparam name="TTarget">The target pixel type.</typeparam>
    /// <typeparam name="TColor">The color pixel type.</typeparam>
    /// <param name="targetAccessor">The target bitmap accessor.</param>
    /// <param name="colorAccessor">The color bitmap accessor.</param>
    /// <param name="maskBitmap">The cursor mask bitmap.</param>
    /// <param name="x">The destination x-coordinate.</param>
    /// <param name="y">The destination y-coordinate.</param>
    private static void ApplyMask<TTarget, TColor>(BitmapAccessor<TTarget> targetAccessor, BitmapAccessor<TColor> colorAccessor, Bitmap maskBitmap, int x, int y)
        where TTarget : struct
        where TColor : struct
    {
        if (Is32BitFormat(maskBitmap.PixelFormat))
        {
            using BitmapAccessor<Bgra32> maskAccessor = new(maskBitmap, readOnly: true);
            ApplyMask(targetAccessor, colorAccessor, maskAccessor, x, y);
            return;
        }

        using BitmapAccessor<Bgr24> maskAccessor2 = new(maskBitmap, readOnly: true);
        ApplyMask(targetAccessor, colorAccessor, maskAccessor2, x, y);
    }

    /// <summary>Applies mask using AND/XOR operations.</summary>
    /// <typeparam name="TTarget">The target pixel type.</typeparam>
    /// <typeparam name="TColor">The color pixel type.</typeparam>
    /// <typeparam name="TMask">The mask pixel type.</typeparam>
    /// <param name="targetAccessor">The target bitmap accessor.</param>
    /// <param name="colorAccessor">The color bitmap accessor.</param>
    /// <param name="maskAccessor">The mask bitmap accessor.</param>
    /// <param name="x">The destination x-coordinate.</param>
    /// <param name="y">The destination y-coordinate.</param>
    private static void ApplyMask<TTarget, TColor, TMask>(BitmapAccessor<TTarget> targetAccessor, BitmapAccessor<TColor> colorAccessor, BitmapAccessor<TMask> maskAccessor, int x, int y)
        where TTarget : struct
        where TColor : struct
        where TMask : struct
    {
        checked
        {
            for (var cy = 0; cy < colorAccessor.Height; cy++)
            {
                var ty = y + cy;
                if (ty < 0 || ty >= targetAccessor.Height)
                {
                    continue;
                }

                var targetRow = targetAccessor.GetRowSpan(ty);
                var colorRow = colorAccessor.GetRowSpan(cy);
                var maskRow = maskAccessor.GetRowSpan(cy);
                for (var cx = 0; cx < colorAccessor.Width; cx++)
                {
                    var tx = x + cx;
                    if (tx < 0 || tx >= targetAccessor.Width)
                    {
                        continue;
                    }

                    var sourcePixel = GetMaskColor(colorRow, maskRow, cx);
                    ApplyMaskToTarget(targetRow, tx, sourcePixel, targetAccessor.PixelFormat);
                }
            }
        }
    }

    /// <summary>Applies a mask/color pixel to the target row, and leaves the target as it is when the source pixel is transparent.</summary>
    /// <typeparam name="TTarget">The target pixel type.</typeparam>
    /// <param name="targetRow">The target row.</param>
    /// <param name="targetIndex">The target index.</param>
    /// <param name="sourcePixel">The source mask/color pixel.</param>
    /// <param name="targetFormat">The pixel format of the target.</param>
    private static void ApplyMaskToTarget<TTarget>(Span<TTarget> targetRow, int targetIndex, MaskColor sourcePixel, PixelFormat targetFormat)
        where TTarget : struct
    {
        if (sourcePixel.IsTransparent)
        {
            return;
        }

        checked
        {
            if (typeof(TTarget) == typeof(Bgra32))
            {
                ref var target = ref Unsafe.As<TTarget, Bgra32>(ref targetRow[targetIndex]);
                var straightTarget = GetStraightPixel(target, targetFormat);
                target = new(
                    (byte)((straightTarget.R & sourcePixel.Mask) ^ sourcePixel.Red),
                    (byte)((straightTarget.G & sourcePixel.Mask) ^ sourcePixel.Green),
                    (byte)((straightTarget.B & sourcePixel.Mask) ^ sourcePixel.Blue));
            }
            else
            {
                ref var bgrTarget = ref Unsafe.As<TTarget, Bgr24>(ref targetRow[targetIndex]);
                bgrTarget = new(
                    (byte)((bgrTarget.R & sourcePixel.Mask) ^ sourcePixel.Red),
                    (byte)((bgrTarget.G & sourcePixel.Mask) ^ sourcePixel.Green),
                    (byte)((bgrTarget.B & sourcePixel.Mask) ^ sourcePixel.Blue));
            }
        }
    }

    /// <summary>Gets a mask/color pixel from source rows.</summary>
    /// <typeparam name="TColor">The color pixel type.</typeparam>
    /// <typeparam name="TMask">The mask pixel type.</typeparam>
    /// <param name="colorRow">The color row.</param>
    /// <param name="maskRow">The mask row.</param>
    /// <param name="sourceIndex">The source index.</param>
    /// <returns>The mask/color pixel.</returns>
    private static MaskColor GetMaskColor<TColor, TMask>(ReadOnlySpan<TColor> colorRow, ReadOnlySpan<TMask> maskRow, int sourceIndex)
        where TColor : struct
        where TMask : struct
    {
        var mask = typeof(TMask) == typeof(Bgra32)
            ? Unsafe.As<TMask, Bgra32>(ref Unsafe.AsRef(in maskRow[sourceIndex])).B
            : Unsafe.As<TMask, Bgr24>(ref Unsafe.AsRef(in maskRow[sourceIndex])).B;
        if (typeof(TColor) == typeof(Bgra32))
        {
            ref var color = ref Unsafe.As<TColor, Bgra32>(ref Unsafe.AsRef(in colorRow[sourceIndex]));
            return new(mask, color.R, color.G, color.B);
        }

        ref var bgrColor = ref Unsafe.As<TColor, Bgr24>(ref Unsafe.AsRef(in colorRow[sourceIndex]));
        return new(mask, bgrColor.R, bgrColor.G, bgrColor.B);
    }

    /// <summary>Stores a source mask/color pixel.</summary>
    /// <param name="Mask">The mask value.</param>
    /// <param name="Red">The red component.</param>
    /// <param name="Green">The green component.</param>
    /// <param name="Blue">The blue component.</param>
    private readonly record struct MaskColor(byte Mask, byte Red, byte Green, byte Blue)
    {
        /// <summary>Gets a value indicating whether the pixel keeps the target unchanged.</summary>
        internal bool IsTransparent => Mask == byte.MaxValue && (Red | Green | Blue) == 0;
    }
}
