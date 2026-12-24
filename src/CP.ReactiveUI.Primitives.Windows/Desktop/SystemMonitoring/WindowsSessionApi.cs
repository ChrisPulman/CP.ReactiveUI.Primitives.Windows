// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable enable
using CP.ReactiveUI.Primitives.Windows.Native;
using CP.ReactiveUI.Primitives.Windows.Native.Kernel;
using CP.ReactiveUI.Primitives.Windows.Native.UserInterface;
using CP.ReactiveUI.Primitives.Windows.Native.UserInterface.Enums;
using CP.ReactiveUI.Primitives.Windows.PolyFills;

#if REACTIVE_SHIM
namespace CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.SystemMonitoring;
#else
namespace CP.ReactiveUI.Primitives.Windows.Desktop.SystemMonitoring;
#endif

/// <summary>Calls the session functions of Windows.</summary>
internal sealed class WindowsSessionApi : ISessionApi
{
    /// <summary>The information level of the session list. Windows has only this one.</summary>
    private const uint ListLevel = 1;

    /// <summary>The major version of Windows 8, which corrected the lock flags.</summary>
    private const int CorrectedMajor = 6;

    /// <summary>The minor version of Windows 8.</summary>
    private const int CorrectedMinor = 2;

    /// <inheritdoc />
    public int CurrentSessionId => unchecked((int)SessionNative.GetProcessSession((uint)Kernel32Api.GetCurrentProcessId()));

    /// <inheritdoc />
    public uint ConsoleSessionId => SessionNative.GetConsoleSession();

    /// <inheritdoc />
    public bool HasReversedLockFlags => !WindowsRuntimeVersion.IsAtLeast(CorrectedMajor, CorrectedMinor, 0, 0);

    /// <inheritdoc />
    public bool HasRemoteMetric => User32Api.GetSystemMetrics(SystemMetric.SM_REMOTESESSION) != 0;

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int Enumerate(out SessionListEntry[] sessions) => SessionNative.Enumerate(ListLevel, out sessions);

    /// <inheritdoc />
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public byte[]? Query(int sessionId, int informationClass) => SessionNative.Query(unchecked((uint)sessionId), informationClass);
}
