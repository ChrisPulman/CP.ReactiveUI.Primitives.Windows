// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using CP.ReactiveUI.Primitives.Windows.Native.Enums;

namespace CP.ReactiveUI.Primitives.Windows.Tests;

/// <summary>Replaces the native DPI operations and records how they are used.</summary>
internal sealed class RecordingDpiApi : INativeDpiApi
{
    /// <summary>Gets or sets the DPI reported for every window.</summary>
    internal int WindowDpi { get; set; } = DpiCalculator.DefaultScreenDpi;

    /// <summary>Gets the number of opened thread scopes.</summary>
    internal int OpenedScopes { get; private set; }

    /// <summary>Gets the number of closed thread scopes.</summary>
    internal int ClosedScopes { get; private set; }

    /// <summary>Gets the first two values found in a system parameter buffer.</summary>
    internal NativeSize ParameterHeader { get; private set; }

    /// <summary>Gets the requested size of the last system parameter buffer.</summary>
    internal uint ParameterSize { get; private set; }

    /// <inheritdoc />
    public IDisposable DefaultScopedThreadDpiAwarenessContext()
    {
        OpenedScopes++;
        return global::ReactiveUI.Primitives.Disposables.Scope.Create(this, static api => api.ClosedScopes++);
    }

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public HResult EnableNonClientDpiScaling(IntPtr windowHandle) => HResult.Ok;

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int GetDpi(IntPtr windowHandle) => WindowDpi;

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int GetDpi(NativePoint location) => WindowDpi;

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public uint GetDpiForSystem() => checked((uint)WindowDpi);

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int GetSystemMetricsForDpi(SystemMetric index, uint dpi) => WindowDpi;

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool AdjustWindowRectExForDpi(
        ref NativeRect rect,
        WindowStyleFlags style,
        bool hasMenu,
        ExtendedWindowStyleFlags extendedStyle,
        uint dpi) => true;

    /// <inheritdoc />
    public bool SystemParametersInfoForDpi(
        SystemParametersInfoActions action,
        uint uiParameter,
        IntPtr parameter,
        SystemParametersInfoBehaviors updateProfileFlags,
        uint dpi)
    {
        ParameterSize = uiParameter;
        ParameterHeader = Marshal.PtrToStructure<NativeSize>(parameter);
        return true;
    }

    /// <summary>Installs this instance as the native DPI operations.</summary>
    /// <returns>A scope that restores the previous operations.</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal IDisposable Install() =>
        global::ReactiveUI.Primitives.Disposables.Scope.Create(
            NativeDpiMethods.ExchangeApi(this),
            static previousApi => _ = NativeDpiMethods.ExchangeApi(previousApi));

    /// <summary>Reports a DPI to a handler through a window message.</summary>
    /// <param name="handler">The handler that receives the message.</param>
    /// <param name="dpi">The DPI to report.</param>
    internal void Report(DpiHandler handler, int dpi)
    {
        WindowDpi = dpi;
        _ = handler.HandleWindowMessages(WindowMessageInfo.Create(CoverageTestValues.One, (int)WindowsMessages.WM_CREATE, 0L, 0L));
    }
}
